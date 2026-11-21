using UnityEngine;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        const string GuildLayer="Royal guild masonry and gardens";
        void PrepareCrownDetail(Transform district)
        {
            if(!district.Find("Guild stonework footing"))
                GuildFooting(Node("Guild stonework footing",district));
            if(district.Find(GuildLayer))return;
            var g=Node(GuildLayer,district);
            var batch=new ShifterMasonry();
            // A processional pavement links the arrival bridge to the bronze distributors.
            Mosaic(g,new Vector3(0,.055f,-5.15f),new Vector2(7.7f,2.57f),90);
            for(int side=-1;side<=1;side+=2)
            {
                batch.Box(gold,side*4.05f,.054f,-5.15f,.10f,.045f,2.95f);
                batch.Box(copper,0,.054f,-5.15f+side*1.47f,8.20f,.045f,.10f);
                ArcadeBay(batch,new Vector3(side*7.35f,0,10.9f),3.55f,3.15f);
                ArcadeBay(batch,new Vector3(side*8.65f,0,42.6f),4.35f,3.7f);
                GuildTree(batch,new Vector3(side*6.65f,0,-9.0f),.96f,side);
                GuildTree(batch,new Vector3(side*7.7f,0,27.5f),1.14f,-side);
                GuildTree(batch,new Vector3(side*8.8f,0,58.3f),1.34f,side);
                // Scuppers, voussoirs and faded tidal lines break up the vertical face of the broken crossing.
                for(int j=0;j<5;j++){
                    float x=side*(.80f+j*1.55f);
                    batch.Box(foundation,x,-.68f,18.02f,1.50f,1.35f,.24f);
                    batch.Box(edge,x,-.04f,18.12f,1.56f,.16f,.39f);
                    batch.Box(quay,x,-.8f,25.40f,1.49f,1.52f,.25f);
                    batch.Box(cut,x,-.17f,25.30f,1.55f,.18f,.32f);
                    if(j%2==0)batch.Box(ink,x,-.47f,25.235f,.39f,.35f,.055f);
                }
                for(int k=0;k<5;k++)
                {
                    float z=-3.0f+k*3.40f;
                    batch.Box(cut,side*5.56f,.015f,z,.26f,.025f,3.34f);
                    batch.Box(gold,side*5.56f,.043f,z,.11f,.022f,.31f);
                }
                // Galleries frame the final fight; each side has a different banner drop.
                for(int k=0;k<3;k++) ArcadeBay(batch,new Vector3(side*10.45f,0,49f+k*4.05f),3.92f,3.45f+k*.12f);
            }
            ArcadeBay(batch,new Vector3(-3.2f,-.1f,65.6f),3.05f,3.45f);
            ArcadeBay(batch,new Vector3(3.2f,-.1f,65.6f),3.05f,3.45f);
            // A second copy belongs to the facade of the southern guildhouse, seen above the instruments.
            Vector3 basePos=new Vector3(-5.5f,0,6.95f);
            batch.Box(foundation,basePos+Vector3.up*.19f,new Vector3(3.62f,.38f,.69f),Quaternion.identity);
            batch.Box(cut,basePos+Vector3.up*1.04f,new Vector3(3.50f,1.63f,.44f),Quaternion.identity);
            batch.Box(gold,basePos+Vector3.up*1.82f,new Vector3(3.61f,.15f,.55f),Quaternion.identity);
            Mosaic(g,basePos+new Vector3(0,1.07f,-.232f),new Vector2(3.28f,1.09f),0);
            batch.Bake(g,owned);
        }
        static void GuildFooting(Transform group)
        {
            AddCollider(group,"Mosaic wall",new Vector3(-5.5f,.94f,6.95f),new Vector3(3.58f,1.88f,.57f));
            void Bay(float x,float z,float span,float height)
            {
                float step=span*.41f+.17f;
                for(int side=-1;side<=1;side+=2)
                    AddCollider(group,"Arcade pier",new Vector3(x+side*step,height*.50f,z),new Vector3(.72f,height,.85f));
            }
            void Planter(float x,float z,float scale)
            {
                AddCollider(group,"Cypress pot",new Vector3(x,.54f*scale,z),new Vector3(1.12f,1.08f,1.12f)*scale);
            }
            for(int side=-1;side<=1;side+=2)
            {
                Bay(side*7.35f,10.9f,3.55f,3.15f);
                Bay(side*8.65f,42.6f,4.35f,3.7f);
                for(int i=0;i<3;i++)Bay(side*10.45f,49+i*4.05f,3.92f,3.45f+i*.12f);
                Bay(side*3.2f,65.6f,3.05f,3.45f);
                Planter(side*6.65f,-9,.96f);
                Planter(side*7.7f,27.5f,1.14f);
                Planter(side*8.8f,58.3f,1.34f);
            }
        }
        void Mosaic(Transform parent,Vector3 p,Vector2 size,float pitch)
        {
            var panel=Node("Glazed river chronicle",parent);
            panel.localPosition=p; panel.localRotation=Quaternion.Euler(pitch,0,0);
            var mesh=new Mesh {name="Kiln-fired river frieze"};
            float x=size.x*.5f,y=size.y*.5f;
            mesh.vertices=new[]{new Vector3(-x,-y,0),new Vector3(-x,y,0),new Vector3(x,y,0),new Vector3(x,-y,0)};
            mesh.uv=new[]{Vector2.zero,Vector2.up,Vector2.one,Vector2.right};mesh.triangles=new[]{0,1,2,0,2,3};mesh.RecalculateNormals();mesh.RecalculateBounds();owned.Add(mesh);
            panel.gameObject.AddComponent<MeshFilter>().sharedMesh=mesh;
            panel.gameObject.AddComponent<MeshRenderer>().sharedMaterial=Resources.Load<Material>("Shifter/Print/RiverChronicle");
        }
        void ArcadeBay(ShifterMasonry m,Vector3 p,float span,float height)
        {
            float radius=span*.41f, crown=height+radius, thick=.40f;
            for(int k=-1;k<=1;k+=2)
            {
                Vector3 foot=p+Vector3.right*(k*(radius+.17f));
                m.Box(quay,foot+Vector3.up*.23f,new Vector3(.80f,.46f,1.03f),Quaternion.identity);
                m.Column(stoneB,foot+Vector3.up*.45f,.41f,.31f,height-.44f,8);
                m.Box(edge,foot+Vector3.up*height,new Vector3(.75f,.21f,.84f),Quaternion.identity);
            }
            for(int j=0;j<13;j++)
            {
                float a=j*Mathf.PI/13+.008f,b=(j+1)*Mathf.PI/13-.008f;
                Vector3 Point(float t,float r,float depth)=>p+new Vector3(Mathf.Cos(t)*r,height+Mathf.Sin(t)*r,depth);
                float rim=radius+(j==6?.49f:.35f);
                var a0=Point(a,radius,-thick);var a1=Point(a,rim,-thick);var b1=Point(b,rim,-thick);var b0=Point(b,radius,-thick);
                var off=Vector3.forward*(2*thick);var color=j==6?gold:(j%4==0?edge:stoneA);
                m.Quad(color,a0,b0,b1,a1);m.Quad(color,a1,b1,b1+off,a1+off);
                m.Quad(cut,b0,a0,a0+off,b0+off);m.Quad(color,a0+off,a1+off,b1+off,b0+off);
                m.Quad(edge,a0,a1,a1+off,a0+off);m.Quad(edge,b1,b0,b0+off,b1+off);
            }
            m.Box(copper,p+Vector3.up*(crown+.48f),new Vector3(span+.22f,.17f,.91f),Quaternion.identity);
            m.Box(edge,p+Vector3.up*(crown+.60f),new Vector3(span+.35f,.13f,1.02f),Quaternion.identity);
        }
        void GuildTree(ShifterMasonry m,Vector3 p,float scale,int side)
        {
            m.Column(quay,p,.72f*scale,.79f*scale,.28f*scale,10);
            m.Column(edge,p+Vector3.up*.26f*scale,.82f*scale,.79f*scale,.12f*scale,10);
            m.Column(copper,p+Vector3.up*.34f*scale,.13f*scale,.095f*scale,1.31f*scale,8);
            for(int i=0;i<3;i++)
            {
                Vector3 offset=new Vector3((i-1)*.25f*side,1.15f+i*.31f,(i%2)*.18f)*scale;
                m.Column(leaf,p+offset,.23f*scale,.56f*scale,.74f*scale,7);
                m.Column(i==2?leafLight:leaf,p+offset+Vector3.up*.73f*scale,.56f*scale,.055f*scale,(1.28f+i*.13f)*scale,7);
            }
        }
    }
}
