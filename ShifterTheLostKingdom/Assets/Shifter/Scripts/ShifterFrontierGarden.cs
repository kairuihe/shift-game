using UnityEngine;

namespace ShifterGame
{
    internal sealed partial class ShifterFrontierArtist
    {
        void Garden()
        {
            Batch("Terraced bog and cedars",()=>{
                Box(far,0,-2.42f,37,164,.4f,150);
                foreach(int s in new[]{-1,1})for(int i=0;i<20;i++){
                    float x=s*(14.3f+i%3*2.05f), z=-17+i*5.12f;
                    Post(i%3==1?mid:leaf,V(x,-1.46f,z),2.5f,1.95f,1.55f+(i%4)*.42f,7);
                    if(i%2==0){
                        Post(dark,V(x,.5f,z),.42f,.26f,3.17f);
                        Post(mid,V(x,1.40f,z),2.4f,.58f,3.36f,7);
                        Post(leaf,V(x,3.05f,z),1.85f,.12f,2.8f,7);
                    }
                }
            });
            for(int i=0;i<4;i++){
                int index=i; Batch("Propagation court "+(i+1),()=>{
                    float z=-4+index*22;
                    foreach(int side in new[]{-1,1}){
                        float x=side*(8.99f+(index%2)*.12f);
                        Bed(x,z-.8f,2.2f,6.3f);
                        for(int j=0;j<3;j++) Fern(V(x+(j%2-.5f)*.6f,.58f,z-2.72f+j*1.92f),.78f+(index+j)%3*.17f,index*5+j);
                        var tree=V(side*9.95f,0,z+5.8f);
                        VineTree(tree,.83f+index%2*.12f,side);
                        if(side*(index%2==0?1:-1)>0) {
                            Glasshouse(side*12.8f,z+6.3f,3.0f,2.7f,1.9f,3.2f,index);
                        }
                    }
                });
            }
            Batch("Orangery • broken stained-glass dome and graft",()=>{
                Glasshouse(0,80.7f,6.24f,4.48f,2.65f,6.02f,8);
                VineTree(V(-3.45f,0,77.62f),1.14f,1);
                VineTree(V(3.62f,0,78.52f),1.02f,-1);
                for(int s=-1;s<=1;s+=2){
                    Glasshouse(s*9,79.9f,3.25f,3.04f,1.95f,3.22f,2+s);
                    Bed(s*5.82f,77.09f,2.27f,3.15f);Fern(V(s*5.82f,.55f,77.20f),1.11f,2);
                }
                var heart=V(.1f,0,78.75f);
                for(int i=0;i<7;i++){
                    float a=i*2.39996f;
                    var to=heart+V(Mathf.Cos(a)*(1.42f+i%3*.34f),2.18f+i%3*.5f,Mathf.Sin(a)*1.24f);
                    Beam(mid,heart,to,.17f,.16f);
                    Petal(to,(to-heart).normalized,Vector3.Cross(Vector3.up,(to-heart).normalized),.58f,1.27f,leaf);
                }
                Bloom(heart+V(0,2.79f,0),1.1f);
            });
        }
        void Bed(float x,float z,float w,float d)
        {
            Box(brick,x,.22f,z,w,.44f,d);Box(dark,x,.449f,z,w-.24f,.08f,d-.24f);
            foreach(int s in new[]{-1,1}){
                Box(trim,x+s*(w*.5f-.10f),.48f,z,.20f,.18f,d);
                Box(trim,x,.49f,z+s*(d*.5f-.1f),w,.18f,.2f);
            }
            Solid("Raised botanical bed",V(x,.26f,z),V(w,.52f,d));
        }
        void Petal(Vector3 p,Vector3 axis,Vector3 transverse,float w,float length,Material pigment)
        {
            axis.Normalize(); transverse.Normalize();
            var a=p+axis*(length*.46f)+transverse*w*.52f;
            var b=p+axis*(length*.55f)-transverse*w*.52f;
            var tip=p+axis*length+Vector3.up*(length*.12f);
            var rib=p+axis*(length*.55f)+Vector3.up*(length*.18f);
            Face(pigment,p,a,rib);Face(pigment,rib,a,tip);
            Face(pigment==book?accent:mid,p,rib,b);Face(pigment==book?accent:mid,b,rib,tip);
        }
        void Fern(Vector3 p,float scale,int seed)
        {
            for(int k=0;k<7;k++){
                float a=seed*.6f+k*2.39996f;var d=Polar(a);
                var start=p+V(d.x*.1f,0,d.z*.1f);var outward=(d+Vector3.up*(.55f+k%3*.18f)).normalized;
                Petal(start,outward,Vector3.Cross(Vector3.up,d),(.66f+k%2*.14f)*scale,(1.22f+k%3*.15f)*scale,k%3==1?detail:leaf);
            }
            if(seed%3==0)Bloom(p+Vector3.up*1.02f*scale,.35f*scale);
        }
        void Bloom(Vector3 p,float s)
        {
            for(int i=0;i<7;i++){
                var d=Polar(i*2*Mathf.PI/7);Petal(p,(d+Vector3.up*.42f).normalized,Vector3.Cross(Vector3.up,d),1.05f*s,1.18f*s,book);
            }
            Post(glow,p+Vector3.up*.055f,.34f*s,.19f*s,.39f*s);
        }
        void VineTree(Vector3 root,float s,int sign)
        {
            Vector3 At(float x,float y,float z)=>root+V(x*s*sign,y*s,z*s);
            var v=new[]{At(0,0,0),At(-.62f,.86f,.21f),At(-.83f,2.33f,0),At(-.38f,3.45f,-.08f),At(.92f,4.53f,.16f)};
            for(int i=0;i<v.Length-1;i++)Beam(i%2==0?mid:metal,v[i],v[i+1],(.75f-i*.12f)*s,(.7f-i*.11f)*s);
            for(int k=0;k<5;k++){
                float a=k*1.256f+.3f;var d=Polar(a);
                var p=root+V(d.x*1.47f*s,.17f,d.z*1.23f*s);
                Beam(mid,root+Vector3.up*.65f*s,p,.38f*s,.34f*s);
                Beam(metal,p,p+d*.91f*s+Vector3.down*.12f,.23f*s,.22f*s);
                var n=v[2+k%2];var tip=n+V(d.x*1.64f,.63f+k%2*.28f,d.z*1.17f)*s;
                Beam(mid,n,tip,.18f*s,.18f*s);Fern(tip,.55f*s,k+1);
            }
            Fern(v[4],.74f*s,4);
        }
        void Glasshouse(float x,float z,float rx,float rz,float spring,float rise,int seed)
        {
            const int n=12,bands=4;
            Vector3 G(int i,int band){
                float az=-Mathf.PI/2+i*2*Mathf.PI/n, el=band*Mathf.PI/(bands*2);
                return V(x+rx*Mathf.Cos(el)*Mathf.Cos(az),spring+rise*Mathf.Sin(el),z+rz*Mathf.Cos(el)*Mathf.Sin(az));
            }
            for(int i=0;i<n;i++){
                var a=G(i,0);var b=G(i+1,0);
                bool atEntrance=(i==0||i==n-1);
                var lowA=V(a.x,.12f,a.z);var lowB=V(b.x,.12f,b.z);
                Beam(metal,lowA,a,.15f,.15f);Beam(trim,a,b,.16f,.15f);
                if(!atEntrance){
                    Beam(mid,lowA,lowB,.45f,.40f);
                    if((i+seed)%4!=0)Pane((i+seed)%2==0?accent:detail,lowA+Vector3.up*.39f,lowB+Vector3.up*.39f,b,a);
                    Beam(metal,lowA+Vector3.up*.83f,lowB+Vector3.up*.83f,.076f,.078f);
                    Beam(metal,lowA+Vector3.up*.44f,b,.067f,.069f);
                }
                for(int k=0;k<bands;k++){
                    var c=G(i,k);var d=G(i+1,k);var e=G(i+1,k+1);var f=G(i,k+1);
                    bool broken=(i<3||i>9) && ((i+k+seed)%3!=0 || k>1);
                    Beam(metal,c,f,.115f,.12f);
                    if(k>0 && !broken)Beam(trim,c,d,.105f,.103f);
                    if(broken){
                        if((i+k+seed)%4==1)Face(detail,c,Vector3.Lerp(c,d,.8f),Vector3.Lerp(c,f,.51f));
                        continue;
                    }
                    if(k==bands-1)Face(i%2==0?accent:detail,c,d,e);
                    else Pane(i%2==0?accent:detail,c,d,e,f);
                    if(k<bands-1 && (i+k)%4==0){
                        var t=Vector3.Lerp(c,d,.28f);var u=Vector3.Lerp(f,e,.56f);
                        var outwards=(c-V(x,spring,z)).normalized*.025f;
                        Beam(light,t+outwards,u+outwards,.037f,.038f);
                    }
                }
            }
            Post(trim,V(x,spring+rise-.05f,z),.22f,.06f,.49f,8);
        }
    }
}
