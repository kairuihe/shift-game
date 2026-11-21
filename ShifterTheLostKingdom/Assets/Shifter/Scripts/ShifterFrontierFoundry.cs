using UnityEngine;

namespace ShifterGame
{
    internal sealed partial class ShifterFrontierArtist
    {
        void Mine()
        {
            Batch("Slag gorge and molten raceways",()=>{
                Box(far,0,-3.25f,37,163,.35f,156);
                foreach(int s in new[]{-1,1}){
                    Box(dark,s*11.98f,-1.22f,33,4.8f,.64f,98);
                    Box(accent,s*11.81f,-.86f,33,3.88f,.15f,98);
                    for(int i=0;i<64;i++){
                        float z=-15+i*1.55f, x=s*(10.42f+Mathf.Repeat(i*1.218f,2.36f));
                        Beam(i%3==0?light:glow,V(x,-.762f,z),V(x+s*.15f,-.762f,z+.68f+i%5*.15f),.072f+i%4*.06f,.025f);
                    }
                    for(int i=0;i<17;i++){
                        float z=-13+i*5.6f, x=s*(16.7f+i%3*1.2f);
                        Post(i%3==0?brick:mid,V(x,-3.15f,z),2.6f+i%3*.35f,1.8f,1.8f+(i*13%9)*.55f,5+i%3);
                    }
                }
            });
            for(int i=0;i<3;i++){
                int idx=i;Batch("Haulage station "+(i+1),()=>{
                    float z=-1+idx*24.4f;int side=idx%2==0?1:-1;
                    Headframe(side*10.15f,z+3.5f,idx==0?1f:.85f);
                    OreCart(-side*7.98f,z+.4f,idx);
                    foreach(int s in new[]{-1,1})
                        for(int j=0;j<4;j++){
                            float x=s*9.85f,az=z-10.5f+j*5.3f;
                            Post(dark,V(x,-.1f,az),.18f,.17f,1.12f);
                            Box(trim,x,.81f,az,.45f,.14f,.46f);
                            Beam(metal,V(x,.84f,az),V(x,.84f,az+5.26f),.1f,.12f);
                        }
                });
            }
            Batch("Blast furnace, flues and casting mouth",()=>{
                Furnace(0,80.1f,1f,true);Furnace(-11.7f,72.1f,.53f,false);Furnace(11.2f,73.7f,.59f,false);
                for(int s=-1;s<=1;s+=2){
                    var a=V(s*3.1f,4.45f,80);var b=V(s*7.6f,4.45f,80);
                    Beam(metal,a,b,.64f,.64f);Beam(metal,b,b+V(0,-2.7f,0),.67f,.67f);
                    for(int j=0;j<4;j++)Box(trim,s*(3.65f+j*.87f),4.45f,80,.13f,.74f,.74f);
                }
            });
        }
        void Headframe(float x,float z,float scale)
        {
            Vector3 A(float a,float h,float d)=>V(x+a*scale,h*scale,z+d*scale);
            for(int s=-1;s<=1;s+=2){
                Beam(mid,A(s*1.55f,0,-1.25f),A(s*.77f,5.5f,0),.31f,.3f);
                Beam(trim,A(s*1.55f,0,1.65f),A(s*.77f,5.55f,0),.25f,.26f);
                Beam(metal,A(s*1.3f,1.2f,-.95f),A(-s*1.04f,4.2f,-.28f),.13f,.14f);
            }
            Beam(dark,A(-1,5.34f,0),A(1,5.34f,0),.44f,.34f);
            var hub=A(0,5.6f,-.24f);
            Loop(trim,hub,Vector3.right,Vector3.up,.72f*scale,.12f,18);
            for(int i=0;i<6;i++){float a=i*Mathf.PI/3;Beam(metal,hub,hub+V(Mathf.Cos(a),Mathf.Sin(a),0)*.70f*scale,.066f,.09f);}
            Beam(dark,A(-.64f,5.48f,-.2f),A(-1.9f,1.1f,-2.2f),.065f,.078f);
            Beam(dark,A(.7f,5.5f,-.22f),A(.70f,.7f,-.42f),.067f,.065f);
            Box(accent,x-.25f,.42f*scale,z-1.4f,1.85f*scale,.79f*scale,1.5f*scale);
        }
        void OreCart(float x,float z,int index)
        {
            Box(dark,x,.42f,z,1.20f,.28f,1.75f);
            Vector3 P(float sx,float h,float sz)=>V(x+sx,h,z+sz);
            foreach(int s in new[]{-1,1}){
                Pane(accent,P(s*.48f,.47f,-.7f),P(s*.48f,.47f,.7f),P(s*.77f,1.3f,1f),P(s*.77f,1.3f,-1f));
                Pane(brick,P(-.48f,.47f,s*.7f),P(.48f,.47f,s*.7f),P(.77f,1.3f,s*1f),P(-.77f,1.3f,s*1f));
                Beam(trim,P(s*.79f,1.31f,-1.06f),P(s*.79f,1.31f,1.06f),.1f,.1f);
                Beam(dark,P(-.79f,1.31f,s*1.02f),P(.79f,1.31f,s*1.02f),.12f,.12f);
                foreach(float d in new[]{-.6f,.60f})Loop(metal,P(s*.6f,.34f,d),Vector3.forward,Vector3.up,.27f,.115f,12);
            }
            for(int j=0;j<4;j++)Post(j%2==0?mid:metal,P((j%2-.5f)*.49f,1.13f,(j/2-.5f)*.86f),.53f,.14f,.47f+(index+j)%3*.11f,5);
            Solid("Rivet wagon",V(x,.66f,z),V(1.51f,1.32f,2.03f));
        }
        void Furnace(float x,float z,float s,bool main)
        {
            Vector3 F(float a,float b,float c)=>V(x+s*a,b*s,z+s*c);
            void Cylinder(Material mat,float y,float r,float r2,float h)=>Post(mat,F(0,y,0),r*s,r2*s,h*s,12);
            Cylinder(dark,-.05f,3.85f,3.80f,.5f);Cylinder(brick,.4f,3.55f,3.28f,3.6f);
            Cylinder(mid,3.94f,3.3f,2.2f,2.37f);Cylinder(metal,6.3f,2.24f,2.18f,.35f);
            Cylinder(brick,6.58f,2.12f,1.08f,1.42f);Cylinder(dark,7.94f,1.08f,1.04f,.6f);
            Cylinder(trim,8.45f,1.26f,1.1f,.29f);Cylinder(glow,8.73f,.83f,.8f,.045f);
            foreach(float y in new[]{.78f,2.1f,3.65f,4.08f,6.27f})Cylinder(metal,y,y<4?3.55f: y<5?3.28f:2.31f,y<4?3.55f:y<5?3.28f:2.31f,.16f);
            for(int j=0;j<12;j++){
                float a=j*Mathf.PI/6;var d=Polar(a);
                Beam(trim,F(d.x*3.48f,.79f,d.z*3.48f),F(d.x*3.28f,3.84f,d.z*3.28f),.11f*s,.13f*s);
                Beam(metal,F(d.x*3.26f,4.12f,d.z*3.26f),F(d.x*2.21f,6.27f,d.z*2.21f),.11f*s,.14f*s);
            }
            Box(accent,x,.98f*s,z-3.21f*s,2.89f*s,2.28f*s,.32f*s);
            Box(glow,x,.81f*s,z-3.42f*s,2.11f*s,1.49f*s,.12f*s);
            Arch(F(0,0,-3.58f),Vector3.right,Vector3.forward,1.12f*s,1.13f*s,.37f*s,.42f*s,trim);
            for(int j=-2;j<=2;j++)Box(dark,x+j*.37f*s,.79f*s,z-3.60f*s,.10f*s,1.51f*s,.1f*s);
            if(main){
                foreach(int sign in new[]{-1,1}){
                    Post(brick,F(sign*3.25f,0,1.32f),.71f*s,.46f*s,7.41f*s,8);
                    foreach(float y in new[]{3.3f,6.8f,7.42f})Post(trim,F(sign*3.25f,y,1.32f),.60f*s,.60f*s,.18f*s,8);
                }
            }
        }
    }
}
