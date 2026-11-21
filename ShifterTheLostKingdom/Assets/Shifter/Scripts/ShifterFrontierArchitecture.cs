using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        public const string FrontierShell = "Kingdom districts";
        partial void BuildLaterArchitecture() => PrepareLegacyArchitecture();

        public void PrepareLegacyArchitecture()
        {
            if (LegacyChapter < 4 || LegacyChapter > 7 || transform.Find(FrontierShell)) return;
            var district = Node(FrontierShell,transform);
            var art = new ShifterFrontierArtist(district, owned, Colour, LegacyChapter);
            art.Build();
        }
    }

    // Coordinates are in gameplay metres. All four districts keep the mechanism corridor clear.
    internal sealed partial class ShifterFrontierArtist
    {
        readonly Transform root, solids;
        readonly List<Object> assets;
        readonly int chapter;
        readonly Material ground,trim,dark,light,accent,detail,metal,glow,mid,far,leaf,book,brick;
        ShifterMasonry m;
        static readonly string[][] Pigments = {
            new[]{"9B7D70","CD8853","343441","F2C08B","BC4A34","617180","9F805E","FFA750","694E53","604650","765A54","C0906F","804F46"},
            new[]{"D7CBB0","C4A16C","304E4B","F4E9B5","4D8572","8CD2C4","677C65","F4B969","687E68","73948E","85A657","DF8580","867E69"},
            new[]{"889597","BB985E","263C50","D9D8BA","387E83","84C2C2","5F7479","EDBA68","545565","536B79","638E89","A96C51","8E826D"},
            new[]{"DBBC9D","B97C46","4A425A","FCE6AD","A73F56","ED8E69","846777","FFE38E","83697F","CB8A89","6E7087","A56375","BB8D71"}
        };
        static readonly string[] Titles={"Ore haulage and blast furnace","Broken palm house","Tidal stacks","The crownless throne"};
        public ShifterFrontierArtist(Transform district,List<Object> owned,Func<string,string,float,float,Material> make,int id)
        {
            root=district;assets=owned;chapter=id;
            solids=Group("Walkable courts and solid embankments");
            var p=Pigments[id-4];
            Material Pig(int i,string name,float glow=0,float shine=0)
            {
                var mat=make(Titles[id-4]+" · "+name,p[i],glow,shine);
                if(mat.HasProperty("_PrintMarks"))mat.SetFloat("_PrintMarks",.8f);
                return mat;
            }
            ground=Pig(0,"cut paving");trim=Pig(1,"border stone");dark=Pig(2,"outline iron");
            light=Pig(3,"polished inlay");accent=Pig(4,"painted enamel");detail=Pig(5,"glazed accent");
            metal=Pig(6,"cast alloy",0,.22f);glow=Pig(7,"luminous glaze",.28f);
            mid=Pig(8,"worked structure");far=Pig(9,"outer district");leaf=Pig(10,"secondary pigment");
            book=Pig(11,"secondary ochre");brick=Pig(12,"aged masonry");
            var texture=Resources.Load<Texture2D>("Shifter/Print/CutLimestone");
            if(texture) {ground.SetTexture("_BaseMap",texture);ground.SetTextureScale("_BaseMap",new Vector2(.17f,.17f));}
        }
        Transform Group(string name)
        {
            var t=new GameObject(name).transform;t.SetParent(root,false);return t;
        }
        void Solid(string name,Vector3 pos,Vector3 size)
        {
            var block=new GameObject(name);block.transform.SetParent(solids,false);
            block.transform.localPosition=pos;block.AddComponent<BoxCollider>().size=size;
        }
        void Batch(string name,Action draw)
        {
            m=new ShifterMasonry();draw();m.Bake(Group(name),assets);
        }
        public void Build()
        {
            const float width=19.4f;
            for(int i=0;i<4;i++)
            {
                float front=i==0?-14:i==1?13:i==2?34:52;
                float back=i==0?13:i==1?34:i==2?52:76;
                Solid("Court "+(i+1)+" • load-bearing deck",V(0,-.61f,(front+back)/2),V(width,1.22f,back-front));
                Batch("Ground "+(i+1),()=>Floor(front,back));
            }
            foreach(int sign in new[]{-1,1})
                Solid("Outer coping",V(sign*9.87f,1.6f,31),V(.34f,4,92));
            Solid("Southern rail",V(0,1,-14.45f),V(20,3,.65f));
            Solid("Sanctum foundations",V(0,1,76.44f),V(20,3,.65f));
            if(chapter==4) Mine();
            if(chapter==5) Garden();
            if(chapter==6) Archive();
            if(chapter==7) Throne();
            RearCourt();
        }
        static Vector3 V(float x,float y,float z)=>new Vector3(x,y,z);
        void Box(Material mat,float x,float y,float z,float w,float h,float d)=>m.Box(mat,x,y,z,w,h,d);
        void Beam(Material mat,Vector3 a,Vector3 b,float w,float d)=>m.Beam(mat,a,b,w,d);
        void Post(Material mat,Vector3 a,float r,float top,float h,int n=10)=>m.Column(mat,a,r,top,h,n);
        void Face(Material mat,Vector3 a,Vector3 b,Vector3 c)
        {m.Triangle(mat,a,b,c);m.Triangle(mat,c,b,a);}
        void Pane(Material mat,Vector3 a,Vector3 b,Vector3 c,Vector3 d)
        {m.Quad(mat,a,b,c,d);m.Quad(mat,d,c,b,a);}
        void Loop(Material mat,Vector3 center,Vector3 u,Vector3 v,float r,float thickness,int count=24,float from=0,float to=360)
        {
            Vector3 At(float a)=>center+r*(u*Mathf.Cos(a*Mathf.Deg2Rad)+v*Mathf.Sin(a*Mathf.Deg2Rad));
            for(int i=0;i<count;i++)Beam(mat,At(Mathf.Lerp(from,to,(float)i/count)),At(Mathf.Lerp(from,to,(i+1f)/count)),thickness,thickness);
        }
        static Vector3 Polar(float angle)=>V(Mathf.Cos(angle),0,Mathf.Sin(angle));
        // Cut voussoirs leave a dark, readable open joint between every stone.
        void Arch(Vector3 basePoint,Vector3 right,Vector3 back,float r,float spring,float band,float depth,Material stone)
        {
            RightBlock(-r-band/2,spring/2,band,spring);RightBlock(r+band/2,spring/2,band,spring);
            foreach(float side in new[]{-1f,1f})RightBlock(side*(r+band/2),spring-.08f,band*1.45f,.2f);
            Vector3 At(float a,float radius,float thickness)=>basePoint+right*(Mathf.Cos(a)*radius)+Vector3.up*(spring+Mathf.Sin(a)*radius)+back*thickness;
            for(int i=0;i<11;i++)
            {
                float a=(i+.038f)*Mathf.PI/11,b=(i+.962f)*Mathf.PI/11;
                float outer=r+band+(i==5?.11f:0);
                var j=At(a,r,0);var k=At(b,r,0);var l=At(b,outer,0);var n=At(a,outer,0);
                Pane(i==5?light:stone,j,k,l,n);Pane(mid,j,j+back*depth,k+back*depth,k);
                Pane(stone,n,l,l+back*depth,n+back*depth);Pane(mid,j,n,n+back*depth,j+back*depth);
            }
            void RightBlock(float dx,float y,float w,float h)
            {
                m.Box(stone,basePoint+right*dx+Vector3.up*y+back*(depth*.5f),V(w,h,depth),Quaternion.LookRotation(back));
            }
        }
        void Floor(float front,float back)
        {
            float iz=(back+front)/2,d=back-front;
            Box(dark,0,-.40f,iz,19.8f,.69f,d);
            float lane=chapter==4?2.4f:chapter==5?3.1f:chapter==6?2.65f:3.5f;
            int rows=Mathf.RoundToInt(d/lane);
            for(int row=0;row<rows;row++)
            {
                float dz=d/rows,y=front+row*dz;
                float x=-9.67f;
                for(int j=0;x<9.64f;j++){
                    float w=Mathf.Min((j==0 && (row&1)==1)?2.12f:4.05f+(row+j)%3*.19f,9.67f-x);
                    Box(ground,x+w*.5f,-.034f,y+dz*.5f,w-.025f,.067f,dz-.033f);x+=w;
                }
            }
            for(int s=-1;s<=1;s+=2)
            {
                Box(trim,s*9.59f,.082f,iz,.37f,.19f,d);
                Box(chapter==5?leaf:metal,s*7.93f,.010f,iz,.11f,.014f,d);
            }
            if(chapter==4)
            {
                float x=-5.6f;
                foreach(float side in new[]{-.64f,.64f})Box(metal,x+side,.018f,iz,.115f,.046f,d);
                for(float z=front+.65f;z<back;z+=1.28f)Box(mid,x,.009f,z,1.78f,.030f,.20f);
            }
            if(chapter==6)for(float z=front+.8f;z<back-.3f;z+=3.2f)
                for(int side=-1;side<=1;side+=2)Box(detail,side*8.65f,.015f,z,.81f,.029f,.069f);
            if(chapter==7)
            {
                Box(accent,0,.012f,iz,3.15f,.030f,d-.008f);
                foreach(float x in new[]{-1.5f,-1.35f,1.35f,1.5f})Box(light,x,.032f,iz,.058f,.018f,d-.012f);
                for(float z=front+1;z<back-.6f;z+=3.7f){
                    Beam(trim,V(-1.25f,.034f,z-.17f),V(0,.034f,z+.38f),.046f,.032f);
                    Beam(trim,V(0,.034f,z+.38f),V(1.25f,.034f,z-.17f),.046f,.032f);
                }
            }
        }
    }
}
