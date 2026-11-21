using UnityEngine;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        Transform inkNeedleA,inkNeedleB;
        void BuildAnnexStreet()
        {
            annex=Node(AnnexArea,transform);annex.position=AnnexOrigin;
            var m=new ShifterMasonry();
            bool port=annexChapter==2,skyLab=annexChapter==3;
            Material floor=port?plank:skyLab?nightPaving:stoneB;
            if(!port&&!skyLab)
            {
                var limestone=Resources.Load<Texture2D>("Shifter/Print/CutLimestone");
                if(limestone){floor.SetTexture("_BaseMap",limestone);floor.SetTextureScale("_BaseMap",new Vector2(.19f,.19f));}
            }
            m.Box(port?water:foundation,0,-2.5f,25,90,.6f,100);
            for(int k=0;k<33;k++)
            {
                float z=-6+k*1.92f, seam=k%2==0?-2:2;
                m.Box(floor,(-8+seam)*.5f,-.22f,z,seam+7.98f,.45f,1.90f);
                m.Box(floor,(8+seam)*.5f,-.22f,z,7.98f-seam,.45f,1.90f);
                foreach(int side in new[]{-1,1})
                    m.Box(port?timber:edge,side*7.92f,-.08f,z,.32f,.42f,1.93f);
            }
            AddCollider(annex,"Usable promenade",new Vector3(0,-.33f,25),new Vector3(16,.66f,65));
            AddCollider(annex,"South boundary",new Vector3(0,.65f,-7.1f),new Vector3(16,1.8f,.45f));
            AddCollider(annex,"North boundary",new Vector3(0,.65f,56.2f),new Vector3(16,1.8f,.45f));
            foreach(int side in new[]{-1,1})
            {
                AddCollider(annex,"Parapet",new Vector3(side*8.02f,.82f,25),new Vector3(.32f,1.8f,65));
                for(int k=0;k<8;k++)
                {
                    float z=-1+7.4f*k;
                    if(port)
                    {
                        m.Column(timber,new Vector3(side*7.75f,-1.9f,z),.26f,.24f,3.2f,8);
                        m.Column(brass,new Vector3(side*7.75f,1.12f,z),.29f,.29f,.13f,8);
                        if(k<7)m.Beam(timber,new Vector3(side*7.8f,.85f,z),new Vector3(side*7.8f,.85f,z+7.4f),.11f,.11f);
                        if(k%3==0)AnnexSail(m,new Vector3(side*10f,-.48f,z+1),side);
                    }
                    else if(skyLab)
                    {
                        m.Column(navy,new Vector3(side*7.78f,0,z),.59f,.41f,3.8f,8);
                        m.Column(brass,new Vector3(side*7.78f,3.55f,z),.53f,.53f,.22f,8);
                        m.Column(sky,new Vector3(side*7.78f,3.77f,z),.45f,.06f,.72f,8);
                        m.Ring(brass,new Vector3(side*5.9f,.035f,z),.64f,.055f,14);
                        m.Beam(ivory,new Vector3(side*5.4f,.055f,z+.28f),new Vector3(side*6.4f,.055f,z+1.2f),.055f,.026f);
                    }
                    else if(k%2==0)
                    {
                        ShopFront(m,new Vector3(side*8.9f,0,z+2.4f),side,k);
                        GuildTree(m,new Vector3(side*6.72f,0,z-1.0f),.83f,side);
                    }
                    else ArcadeBay(m,new Vector3(side*8.35f,0,z),3.03f,2.6f);
                }
            }
            AnnexCivilian(annex,"Witness at the head of the lane",new Vector3(-2,0,2),port?rust:skyLab?navy:leaf,annexChapter==1?.81f:1);
            if(annexChapter==1)
            {
                convoy=Node("Clean-water cart",annex);var cart=new ShifterMasonry();
                cart.Box(copper,0,.64f,0,1.52f,.24f,2.2f);
                for(int i=-1;i<=1;i+=2)
                {
                    cart.Box(edge,i*.77f,.93f,0,.09f,.50f,2.18f);
                    foreach(float z in new[]{-.64f,.65f})
                    {
                        var center=new Vector3(i*.83f,.42f,z);
                        var q=Quaternion.Euler(0,0,90);
                        OrbitalHoop(cart,ink,center,q,.39f,.09f,16);
                        for(int n=0;n<8;n++)cart.Beam(brass,center,OrbitPoint(center,q,.37f,n*45),.04f,.045f);
                    }
                    cart.Column(quay,new Vector3(0,.79f,i*.50f),.49f,.45f,.83f,12);
                    cart.Column(copper,new Vector3(0,1.44f,i*.50f),.47f,.47f,.11f,12);
                    cart.Column(water,new Vector3(0,1.58f,i*.50f),.39f,.39f,.025f,12);
                }
                cart.Bake(convoy,owned);
                AnnexCivilian(convoy,"Carteur",new Vector3(.66f,0,1.66f),banner,1);
                roadblock=Node("Fallen awning",annex);roadblock.localPosition=new Vector3(0,0,24.6f);
                var timberFall=new ShifterMasonry();
                for(int n=0;n<4;n++)timberFall.Box(copper,new Vector3((n-1.5f)*.51f,.42f,n*.15f),new Vector3(2,.25f,.35f),Quaternion.Euler(4,19*n,11*n));
                timberFall.Bake(roadblock,owned);
                AddCollider(roadblock,"Fallen timber",Vector3.up*.42f,new Vector3(3.35f,.85f,1.5f));
                ShopFront(m,new Vector3(0,0,55.6f),0,3);
                m.Column(copper,new Vector3(1.7f,.03f,51),.69f,.63f,.71f,12);
                m.Column(ink,new Vector3(1.7f,.73f,51),.56f,.56f,.05f,12);
                wellStream=Node("Clean water in the first kettle",annex);
                var stream=new ShifterMasonry();stream.Column(water,new Vector3(1.7f,.79f,51),.54f,.54f,.03f,14);
                stream.Beam(foam,new Vector3(2.14f,1.73f,51),new Vector3(2.0f,.8f,51),.09f,.10f);stream.Bake(wellStream,owned);
                AnnexCivilian(annex,"Apothecary",new Vector3(3,0,51),leaf,.93f);
            }
            else if(port)
            {
                lensA=AnnexInstrument(-3.4f,18,false);lensB=AnnexInstrument(3.4f,18,false);
                cutter=Node("Fog rescue cutter",annex);var boat=new ShifterMasonry();AnnexSail(boat,Vector3.zero,1,true);boat.Bake(cutter,owned);
                witness=AnnexCivilian(annex,"Returning pilot",new Vector3(5.35f,0,34),jade,1);
                AnnexTable(m,new Vector3(1.7f,0,51),false);
            }
            else
            {
                lensA=AnnexInstrument(-3.4f,18,true);lensB=AnnexInstrument(3.4f,18,true);
                inkNeedleA=Press(m,-3.4f);inkNeedleB=Press(m,3.4f);
                archiveRay=Node("Projected underground railway",annex);
                var ray=new ShifterMasonry();
                for(int j=0;j<7;j++)
                {
                    float x=Mathf.Sin(j*.8f)*2,nextX=Mathf.Sin((j+1)*.8f)*2;
                    ray.Beam(sky,new Vector3(x,.09f,36+2*j),new Vector3(nextX,.09f,38+2*j),.13f,.035f);
                    ray.Ring(gold,new Vector3(x,.09f,36+2*j),.26f,.065f,12);
                }
                ray.Bake(archiveRay,owned);AnnexTable(m,new Vector3(1.7f,0,51),true);
                AnnexCivilian(annex,"Map printer",new Vector3(3.3f,0,51),navy,1);
            }
            m.Bake(Node("Walls, piers and surfaces",annex),owned);
        }
        Transform Press(ShifterMasonry m,float x)
        {
            var p=new Vector3(x,0,34);m.Column(navy,p,.98f,.78f,.55f,12);
            m.Ring(brass,p+Vector3.up*.56f,.77f,.085f,20);
            m.Box(ivory,p+new Vector3(0,.08f,1.4f),new Vector3(.16f,.08f,.47f),Quaternion.identity);
            var needle=Node("Rotary copper arrow",annex);needle.localPosition=p+Vector3.up*.62f;
            var a=new ShifterMasonry();
            a.Beam(gold,Vector3.back*.42f,Vector3.forward*.55f,.13f,.07f);
            a.Triangle(ivory,new Vector3(-.22f,.06f,.24f),new Vector3(0,.06f,.72f),new Vector3(.22f,.06f,.24f));
            a.Bake(needle,owned);return needle;
        }
        Transform AnnexInstrument(float x,float z,bool glassPlate)
        {
            var root=Node(glassPlate?"Sooted photographic plate":"Harbor shutter lamp",annex);
            root.localPosition=new Vector3(x,0,z);var device=new ShifterMasonry();
            device.Column(copper,Vector3.zero,.70f,.48f,.55f,8);
            device.Column(gold,Vector3.up*.55f,.33f,.24f,.72f,8);
            device.Box(ink,new Vector3(0,1.43f,0),new Vector3(1.04f,.73f,.38f),Quaternion.Euler(-12,0,0));
            device.Bake(root,owned);
            var lit=Node("Exposed",root);
            var lens=new ShifterMasonry();
            lens.Box(glassPlate?sky:ember,new Vector3(0,1.46f,-.22f),new Vector3(.82f,.50f,.07f),Quaternion.Euler(-12,0,0));
            if(glassPlate)
            {
                float sign=x<0?-1:1;
                lens.Beam(ink,new Vector3(-sign*.2f,1.44f,-.31f),new Vector3(sign*.27f,1.44f,-.31f),.055f,.055f);
                lens.Beam(ink,new Vector3(sign*.27f,1.44f,-.31f),new Vector3(sign*.08f,1.57f,-.31f),.05f,.05f);
                lens.Beam(ink,new Vector3(sign*.27f,1.44f,-.31f),new Vector3(sign*.08f,1.31f,-.31f),.05f,.05f);
            }
            lens.Bake(lit,owned);return root;
        }
        Transform AnnexCivilian(Transform parent,string label,Vector3 p,Material coat,float scale)
        {
            var root=Node(label,parent);root.localPosition=p;root.localScale=Vector3.one*scale;
            var m=new ShifterMasonry();
            m.Beam(ink,new Vector3(-.14f,.1f,-.07f),new Vector3(-.11f,.77f,0),.18f,.18f);
            m.Beam(ink,new Vector3(.17f,.1f,.08f),new Vector3(.11f,.78f,0),.19f,.18f);
            m.Column(coat,Vector3.up*.45f,.33f,.26f,.51f,8);
            m.Column(coat,Vector3.up*.94f,.25f,.32f,.49f,8);
            m.Beam(coat,new Vector3(-.29f,1.31f,0),new Vector3(-.36f,.92f,-.18f),.15f,.16f);
            m.Beam(coat,new Vector3(.28f,1.31f,0),new Vector3(.31f,1.07f,-.20f),.15f,.16f);
            m.Column(copper,new Vector3(0,1.39f,0),.15f,.20f,.14f,9);
            m.Column(edge,new Vector3(0,1.52f,-.016f),.18f,.20f,.24f,9);
            m.Column(ink,new Vector3(0,1.72f,.015f),.23f,.16f,.11f,10);
            m.Column(coat,new Vector3(0,1.80f,.02f),.22f,.075f,.19f,8);m.Bake(root,owned);return root;
        }
        void ShopFront(ShifterMasonry m,Vector3 p,int side,int variant)
        {
            var q=Quaternion.Euler(0,side*90,0);
            void Box(Material material,Vector3 at,Vector3 size)=>m.Box(material,p+q*at,size,q);
            Box(stoneA,new Vector3(0,1.64f,0),new Vector3(4.6f,3.28f,2.2f));
            Box(edge,new Vector3(0,2.74f,-1.12f),new Vector3(4.72f,.18f,.3f));
            Box(ink,new Vector3(0,.99f,-1.13f),new Vector3(1.06f,1.98f,.13f));
            for(int sign=-1;sign<=1;sign+=2)
            {
                Box(copper,new Vector3(sign*1.51f,1.65f,-1.15f),new Vector3(.81f,.9f,.15f));
                Box(gold,new Vector3(sign*1.51f,1.65f,-1.25f),new Vector3(.09f,.91f,.07f));
            }
            for(int n=0;n<7;n++)m.Box((n+variant)%2==0?banner:ivory,p+q*new Vector3((n-3)*.64f,2.65f,-1.74f),new Vector3(.63f,.14f,1.3f),q*Quaternion.Euler(-17,0,0));
            Box(copper,new Vector3(0,3.35f,0),new Vector3(4.83f,.22f,2.58f));
        }
        void AnnexTable(ShifterMasonry m,Vector3 p,bool stars)
        {
            m.Column(copper,p,.84f,.49f,.85f,6);
            m.Box(gold,p+Vector3.up*.93f,new Vector3(2.2f,.19f,1.43f),Quaternion.identity);
            m.Box(ivory,p+Vector3.up*1.04f,new Vector3(1.85f,.045f,1.14f),Quaternion.identity);
            for(int i=0;i<3;i++)m.Beam(stars?navy:jade,p+new Vector3(-.7f+i*.27f,1.07f,-.45f),p+new Vector3(-.1f+i*.36f,1.07f,.47f),.04f,.018f);
        }
        void AnnexSail(ShifterMasonry m,Vector3 p,int side,bool rescue=false)
        {
            var hull=portTimber();m.Box(hull,p+Vector3.up*.38f,new Vector3(1.5f,.74f,3.45f),Quaternion.identity);
            for(int n=-1;n<=1;n+=2)
                m.Beam(copper,p+new Vector3(.72f*n,.72f,1.56f),p+new Vector3(0,.94f,2.43f),.19f,.18f);
            m.Column(copper,p+Vector3.up*.61f,.11f,.07f,rescue?2.65f:3.4f,8);
            var a=p+new Vector3(0,rescue?3.23f:3.9f,0);var b=p+new Vector3(side*1.45f,1,1.2f);var c=p+new Vector3(.05f,.9f,0);
            m.Triangle(rescue?ivory:banner,a,b,c);m.Triangle(rescue?ivory:banner,a,c,b);
        }
        Material portTimber()=>timber?timber:copper;
    }
}
