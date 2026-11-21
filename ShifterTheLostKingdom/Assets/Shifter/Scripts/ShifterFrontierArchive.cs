using UnityEngine;

namespace ShifterGame
{
    internal sealed partial class ShifterFrontierArtist
    {
        void Archive()
        {
            Batch("Tide basin, exposed piles and water marks",()=>{
                Box(accent,0,-1.8f,37,160,.32f,154);
                foreach(int s in new[]{-1,1}){
                    for(int i=0;i<26;i++){
                        float x=s*(11.1f+(i*17%8)*1.15f),z=-15+(i*19%96);
                        Box(detail,x,-1.622f,z,.38f+i%3*.88f,.02f,.054f);
                    }
                    for(int i=0;i<15;i++){
                        float z=-13+i*6.4f;Box(mid,s*9.93f,-.5f,z,1.08f,2.3f,1.05f);
                        Box(light,s*9.93f,.19f,z,1.15f,.17f,1.11f);
                        for(int j=0;j<2;j++)Box(detail,s*9.93f,-.82f+j*.33f,z,1.13f,.09f,1.09f);
                    }
                }
            });
            for(int i=0;i<4;i++){
                int idx=i;Batch("Arcaded stacks "+(i+1),()=>{
                    float z=-6+idx*21.2f;
                    for(int s=-1;s<=1;s+=2){
                        float x=s*8.91f;
                        var side=Vector3.forward*s;var back=Vector3.right*s;
                        for(int j=0;j<3;j++) {
                            var center=V(s*10.05f,0,z+j*3.56f);
                            Arch(center,side,back,1.36f,2.34f,.39f,.69f,ground);
                            Box(mid,s*10.7f,3.95f,z+j*3.56f,1.58f,.20f,3.61f);
                        }
                        var shelf=V(x,0,z+2.65f);
                        // Slight diagonal facing the camera makes the bindings visible down the aisle.
                        Shelf(shelf,Quaternion.Euler(0,-s*32,0),2.14f,2.35f,idx+s+4);
                        Solid("Catalog shelf",shelf+Vector3.up*1.15f,V(2.11f,2.3f,1.28f));
                        TideGauge(V(s*8.19f,0,z+8.95f),idx);
                    }
                });
            }
            Batch("Hall of soundings • reading apse and sea windows",()=>{
                Box(mid,0,2.73f,80.03f,11.5f,5.54f,2.04f);
                Box(dark,0,2.18f,78.85f,4.85f,4.54f,.36f);
                Arch(V(0,.04f,78.55f),Vector3.right,Vector3.forward,2.16f,2.15f,.58f,.9f,trim);
                Arch(V(0,.04f,78.30f),Vector3.right,Vector3.forward,1.79f,1.93f,.28f,.43f,ground);
                for(int j=-3;j<=3;j++)Box(metal,j*.47f,1.26f,78.13f,.08f,2.47f,.11f);
                Box(trim,0,2.05f,78.04f,3.42f,.14f,.16f);
                for(int s=-1;s<=1;s+=2){
                    Post(brick,V(s*4.48f,-.02f,79.8f),2.07f,2.07f,5.66f,12);
                    Post(trim,V(s*4.48f,5.5f,79.8f),2.29f,2.21f,.37f,12);
                    Post(mid,V(s*4.48f,5.82f,79.8f),2.18f,.51f,.84f,12);
                    Porthole(V(s*4.48f,3.84f,77.66f),1.13f);
                    Box(detail,s*4.48f,1.83f,77.82f,3.32f,.11f,.17f);
                    Shelf(V(s*6.65f,0,76.2f),Quaternion.Euler(0,-s*17,0),2.3f,2.5f,s+5);
                    Arch(V(s*8.4f,0,79.6f),Vector3.right,Vector3.forward,1.35f,2.04f,.44f,.92f,ground);
                }
                Box(mid,0,5.69f,80.21f,5.77f,.59f,2f);
                Box(trim,0,5.96f,80.2f,6.12f,.24f,2.12f);
                Porthole(V(0,5.63f,78.86f),.95f);
                foreach(int s in new[]{-1,1}){
                    Beam(ground,V(s*.51f,7.15f,79.82f),V(s*3.13f,5.9f,79.82f),.4f,.44f);
                    Beam(trim,V(s*.51f,7.32f,79.82f),V(s*3.18f,6.04f,79.82f),.19f,.60f);
                }
            });
        }
        void TideGauge(Vector3 p,int seed)
        {
            Box(dark,p.x,1.33f,p.z,.54f,2.65f,.39f);
            Box(light,p.x,1.33f,p.z-.223f,.35f,2.5f,.05f);
            for(int i=0;i<13;i++){
                float w=i%3==0?.29f:.13f;
                Box(i<(seed%3+4)?accent:dark,p.x+(.16f-w/2),.23f+i*.183f,p.z-.258f,w,.048f,.02f);
            }
            Box(trim,p.x,2.67f,p.z,.69f,.15f,.56f);
            Solid("Tide staff",p+Vector3.up*1.35f,V(.51f,2.70f,.44f));
        }
        void Shelf(Vector3 origin,Quaternion rotation,float w,float h,int seed)
        {
            Vector3 A(float x,float y,float z)=>origin+rotation*V(x,y,z);
            void Board(Material mat,float x,float y,float z,float width,float height,float depth)
                =>m.Box(mat,A(x,y,z),V(width,height,depth),rotation);
            Board(dark,0,h*.51f,.17f,w*.96f,h*.98f,.17f);
            foreach(int s in new[]{-1,1})Board(metal,s*(w*.5f-.07f),h/2,0,.14f,h,.72f);
            for(int row=0;row<=3;row++){
                float y=.16f+(h-.27f)*row/3;Board(trim,0,y,-.02f,w,.11f,.8f);
                if(row==3)continue;
                float x=-w*.43f;
                for(int i=0;x<w*.42f;i++){
                    float bw=.105f+((seed+17*i+row*3)%5)*.035f,bh=h*(.153f+((i+row+seed)%4)*.023f);
                    if(x+bw>w*.43f)break;
                    Material cover=(seed+i+row)%5==0?book:(seed+i)%3==0?leaf:(row+i)%3==0?trim:accent;
                    float midX=x+bw*.49f,depth=.32f+.018f*(i%4);
                    Board(cover,midX,y+.058f+bh*.5f,-.071f,bw-.011f,bh,depth);
                    if(i%2==0){
                        Board(light,midX,y+.102f+bh*.52f,-.077f-depth*.5f,bw*.76f,.026f,.014f);
                        Board(trim,midX,y+.095f,-.077f-depth*.5f,bw*.82f,.029f,.013f);
                    }
                    x+=bw+.014f;
                }
            }
            Board(light,0,h+.017f,-.02f,w*1.08f,.102f,.87f);
        }
        void Porthole(Vector3 origin,float r)
        {
            var right=Vector3.right;var up=Vector3.up;
            for(int i=0;i<20;i++){
                float a=2*Mathf.PI*i/20,b=2*Mathf.PI*(i+1)/20;
                Face(i<10?detail:accent,origin,origin+(right*Mathf.Cos(a)+up*Mathf.Sin(a))*r*.92f,origin+(right*Mathf.Cos(b)+up*Mathf.Sin(b))*r*.92f);
            }
            var o=origin+Vector3.back*.042f;
            Loop(dark,o,right,up,r*1.08f,.22f,20);Loop(trim,o+Vector3.back*.10f,right,up,r,.105f,24);
            for(int j=0;j<8;j++){
                float a=j*Mathf.PI/4;var at=o+(up*Mathf.Sin(a)+right*Mathf.Cos(a))*(r*1.105f);
                Box(light,at.x,at.y,at.z-.075f,.063f,.066f,.050f);
            }
            for(int k=0;k<3;k++){
                float y=(-.38f+k*.30f)*r;
                float x=(-.53f+(k%2)*.27f)*r;
                var p=o+V(x,y,-.02f);Beam(light,p,p+V(.28f*r,.046f*r,0),.041f*r,.045f*r);
            }
            Beam(metal,o+right*(-r*.87f),o+right*r*.87f,.075f*r,.083f*r);
            Beam(metal,o-up*r*.88f,o+up*r*.88f,.08f*r,.083f*r);
        }
    }
}
