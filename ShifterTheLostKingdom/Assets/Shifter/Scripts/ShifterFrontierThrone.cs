using UnityEngine;

namespace ShifterGame
{
    internal sealed partial class ShifterFrontierArtist
    {
        void Throne()
        {
            Batch("Eastern sky and ruined terraces",()=>{
                Box(far,0,-4.28f,33,170,.44f,161);
                foreach(int s in new[]{-1,1})for(int i=0;i<14;i++){
                    float x=s*(15.7f+i%4*1.13f),z=-17+i*7.1f;
                    Post(mid,V(x,-4.17f,z),3.10f,2.15f,1.85f+i%4*1.12f,6);
                    if(i%3==0){
                        Post(brick,V(x,-2.5f,z),1.18f,1.15f,4.82f+i%3,8);
                        Post(trim,V(x,2.32f+i%3,z),1.46f,1.36f,.28f,8);
                    }
                }
                // A celestial relief rises beyond the last terrace; the panels step toward the light.
                var center=V(0,2.5f,91.5f);
                for(int i=0;i<28;i++){
                    float a=i*Mathf.PI/28,b=(i+1)*Mathf.PI/28;
                    Vector3 D(float v)=>V(Mathf.Cos(v),Mathf.Sin(v),0);
                    Face(i%4==0?light:glow,center,center+D(a)*8.65f,center+D(b)*8.65f);
                    if(i%2==0){
                        float h=i%4==0?17.2f:14.5f;
                        Face(i%4==0?detail:trim,center+D(a+.027f)*9.1f,center+D((a+b)*.5f)*h,center+D(b-.026f)*9.1f);
                    }
                }
            });
            for(int i=0;i<4;i++){
                int idx=i;Batch("Processional gallery "+(i+1),()=>{
                    float z=-5.35f+idx*21.9f;
                    foreach(int s in new[]{-1,1}){
                        float x=s*9.23f;
                        SolarPillar(V(x,0,z),idx%3==1?3.8f:4.55f,s);
                        Banner(V(x-s*.15f,3.41f,z-.3f),s,idx);
                        var sun=V(s*8.35f,0,z+8.4f);
                        SunDial(sun,.89f,idx+s);
                        Solid("Sundial plinth",sun+Vector3.up*.53f,V(1.24f,1.06f,1.23f));
                        for(int j=0;j<4;j++){
                            float pz=z+1.7f+j*3.45f;
                            Box(ground,s*9.72f,.26f,pz,.66f,.5f,3.25f);
                            Box(trim,s*9.72f,.56f,pz,.75f,.12f,3.27f);
                        }
                    }
                });
            }
            Batch("Audience dais • throne and shattered circlet",()=>{
                for(int i=0;i<4;i++){
                    float front=74.55f+i*.58f,back=82.8f;
                    Box(i%2==0?ground:brick,0,i*.19f+.085f,(front+back)/2,10.5f-i*.58f,.18f,back-front);
                    Box(trim,0,i*.19f+.121f,front-.012f,10.6f-i*.58f,.072f,.13f);
                    Solid("Royal dais stair "+(i+1),V(0,(i+1)*.095f,(front+back)/2),V(10.52f-i*.58f,(i+1)*.19f,back-front));
                }
                float z=78.7f;
                Box(dark,0,1.09f,z,3.72f,.63f,2.73f);
                Box(trim,0,1.45f,z,3.83f,.18f,2.79f);
                Box(accent,0,1.68f,z-.13f,2.93f,.35f,2.3f);
                for(int s=-1;s<=1;s+=2){
                    Box(mid,s*1.45f,1.91f,z, .34f,.94f,2.41f);
                    Box(trim,s*1.46f,2.46f,z-.03f,.53f,.21f,2.6f);
                    Post(trim,V(s*1.45f,2.5f,z-1.24f),.24f,.12f,.43f,6);
                    Post(glow,V(s*1.45f,2.89f,z-1.24f),.15f,.02f,.26f,6);
                    Face(mid,V(s*1.69f,1.40f,z+.89f),V(s*1.61f,5.43f,z+.88f),V(s*.79f,4.48f,z+.89f));
                    Beam(trim,V(s*1.58f,2.42f,z+.84f),V(s*1.61f,5.42f,z+.84f),.19f,.23f);
                    SolarPillar(V(s*6.12f,.04f,79.95f),5.62f,s);
                    Banner(V(s*5.78f,4.58f,79.74f),s,2);
                }
                Pane(accent,V(-1.38f,1.65f,z+.87f),V(1.38f,1.65f,z+.87f),V(1.16f,4.45f,z+.87f),V(-1.16f,4.45f,z+.87f));
                Face(accent,V(-1.16f,4.43f,z+.87f),V(1.16f,4.43f,z+.87f),V(0,5.63f,z+.87f));
                for(int s=-1;s<=1;s+=2){
                    Beam(light,V(s*1.13f,4.46f,z+.76f),V(0,5.65f,z+.76f),.13f,.15f);
                    Beam(trim,V(s*.94f,2.29f,z+.76f),V(0,4.55f,z+.76f),.082f,.095f);
                }
                var ring=V(0,4.47f,80.52f);
                foreach(var arcs in new[]{V(-25,64,0),V(72,149,0),V(166,220,0),V(231,282,0),V(292,317,0)}){
                    var d=arcs.x==166?V(-.27f,.20f,-.14f):arcs.x==292?V(.18f,-.16f,0):Vector3.zero;
                    Loop(dark,ring+d,Vector3.right,Vector3.up,3.64f,.51f,15,arcs.x,arcs.y);
                    Loop(trim,ring+d+Vector3.back*.18f,Vector3.right,Vector3.up,3.67f,.25f,15,arcs.x,arcs.y);
                }
                for(int j=0;j<9;j++){
                    float a=(10+20*j)*Mathf.Deg2Rad;var axis=V(Mathf.Cos(a),Mathf.Sin(a),0);var sideways=V(-axis.y,axis.x,0);
                    var p=ring+axis*3.82f;
                    Face(j%2==0?light:trim,p-sideways*.20f,p+axis*(j%2==0?.72f:.47f),p+sideways*.20f);
                }
                foreach(int s in new[]{-1,1}){
                    SunDial(V(s*4.33f,.55f,76.83f),1.09f,s);
                    Arch(V(s*10.02f,0,83.6f),Vector3.right,Vector3.forward,2.48f,2.84f,.44f,1.18f,brick);
                }
            });
        }
        void SolarPillar(Vector3 p,float h,int side)
        {
            Post(mid,p,.82f,.82f,.25f,8);Post(trim,p+Vector3.up*.23f,.83f,.61f,.23f,8);
            Post(ground,p+Vector3.up*.45f,.57f,.43f,h-.85f,12);
            for(int i=0;i<8;i++){
                var d=Polar(i*Mathf.PI/4);Beam(brick,p+d*.52f+Vector3.up*.61f,p+d*.407f+Vector3.up*(h-.48f),.08f,.084f);
            }
            Post(trim,p+Vector3.up*(h-.42f),.59f,.76f,.27f,8);
            Post(light,p+Vector3.up*(h-.17f),.80f,.77f,.17f,8);
            Post(mid,p+Vector3.up*h,.40f,.20f,.48f,8);
            var cap=p+Vector3.up*(h+.76f)+Vector3.back*.02f;
            Loop(trim,cap,Vector3.right,Vector3.up,.36f,.073f,14);
            Beam(glow,cap+Vector3.down*.35f,cap+V(side*.13f,.46f,0),.08f,.09f);
        }
        void Banner(Vector3 p,int side,int pattern)
        {
            var bar=V(side*1.81f,0,0);
            Beam(trim,p,p+bar,.14f,.16f);
            var l=p+V(side*.19f,-.10f,-.04f);
            var r=p+V(side*1.64f,-.10f,-.04f);
            float drop=1.78f+.15f*(pattern%2);
            var lowL=l+V(0,-drop,.17f);var lowR=r+V(0,-drop+.13f,.09f);
            var ridge=(l+r)*.5f+V(0,-drop*.47f,-.12f);var tip=(lowL+lowR)*.5f+Vector3.down*.53f;
            Face(accent,l,r,ridge);Face(accent,l,ridge,lowL);Face(book,lowR,ridge,r);
            Face(accent,lowL,ridge,tip);Face(book,tip,ridge,lowR);
            var crest=(l+r)*.5f+V(0,-.63f,-.16f);
            Loop(light,crest,Vector3.right,Vector3.up,.24f,.049f,12);
            Beam(trim,crest+Vector3.down*.3f,crest+V(side*.07f,.36f,0),.062f,.075f);
        }
        void SunDial(Vector3 p,float scale,int marker)
        {
            Post(mid,p,.75f*scale,.64f*scale,.38f*scale,8);
            Post(brick,p+Vector3.up*.36f*scale,.39f*scale,.36f*scale,.48f*scale,8);
            var o=p+Vector3.up*.86f*scale;
            Post(trim,o,.72f*scale,.77f*scale,.14f*scale,12);
            m.Ring(light,o+Vector3.up*.146f*scale,.62f*scale,.07f*scale,20);
            for(int i=0;i<8;i++){
                var d=Polar(i*Mathf.PI/4);Beam(dark,o+d*.49f*scale+Vector3.up*.16f*scale,o+d*.67f*scale+Vector3.up*.16f*scale,.039f,.043f);
            }
            var axis=Polar(.7f+marker*.46f);
            Face(detail,o+Vector3.up*.17f*scale-axis*.34f*scale,o+axis*.28f*scale+Vector3.up*1.13f*scale,o+axis*.39f*scale+Vector3.up*.17f*scale);
        }
    }
}
