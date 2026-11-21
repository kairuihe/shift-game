using UnityEngine;

namespace ShifterGame
{
    internal sealed partial class ShifterFrontierArtist
    {
        // Visible rear courts connect each monument to its district beyond the player's perimeter.
        void RearCourt()
        {
            if(chapter==4)Batch("Casting yard • forge trough and ore gallery",CastingYard);
            if(chapter==5)Batch("Flowering orangery • raised beds and tiled stoop",OrangeryCourt);
            if(chapter==6)Batch("Sunken reading rooms • tidal quay and vaults",ReadingRooms);
            if(chapter==7)Batch("Horizon of the free cities • sunrise and supporting terrace",DawnHorizon);
        }
        void FlagstoneBack(float x,float z,float w,float d,float h,Material top)
        {
            Box(dark,x,h-.88f,z,w,1.60f,d);
            Box(trim,x,h-.19f,z,w+.15f,.22f,d+.15f);
            Box(top,x,h-.071f,z,w,.14f,d);
        }
        void CastingYard()
        {
            FlagstoneBack(0,81.2f,19.25f,11.45f,-.13f,mid);
            foreach(int s in new[]{-1,1}){
                FlagstoneBack(s*11.49f,73.1f,6.1f,6.3f,-.14f,brick);
                for(int i=0;i<6;i++){
                    Box(brick,s*(2.4f+i*.96f),.06f,76.42f,.91f,.28f,.62f);
                    Box(metal,s*(2.4f+i*.96f),.225f,76.42f,.94f,.10f,.69f);
                }
                for(int j=0;j<3;j++){
                    float x=s*(5.32f+j*2.27f);
                    Box(brick,x,1.45f,83.8f,1.02f,3.04f,2.1f);
                    Box(trim,x,2.85f,83.7f,1.17f,.22f,2.35f);
                    Arch(V(x+s*1.1f,0,82.7f),Vector3.right,Vector3.forward,.72f,1.55f,.28f,.55f,brick);
                }
                Box(mid,s*7.62f,3.37f,83.50f,6.83f,.68f,2.68f);
                for(int j=0;j<7;j++){
                    float x=s*(4.5f+j*1.01f);
                    Box(metal,x,4.13f,82.22f,.104f,1.08f,.105f);
                }
                Box(trim,s*7.57f,4.61f,82.22f,6.24f,.106f,.11f);
                // Staggered brick chimneys have mortar courses, a firebox and an open throat.
                float cx=s*(s<0?6.12f:8.15f), cz=85.45f, high=s<0?8.18f:6.92f;
                Post(brick,V(cx,2.0f,cz),.79f,.53f,high-2,8);
                for(float y=2.50f;y<high-.16f;y+=1.12f)Post(mid,V(cx,y,cz),Mathf.Lerp(.79f,.55f,(y-2)/(high-2)),Mathf.Lerp(.79f,.55f,(y-2)/(high-2)),.096f,8);
                Post(trim,V(cx,high,cz),.68f,.67f,.22f,8);
                Post(dark,V(cx,high+.22f,cz),.48f,.47f,.032f,8);
            }
            for(int s=-1;s<=1;s+=2){
                Beam(dark,V(s*.3f,.24f,76.78f),V(s*.74f,.10f,74.96f),.24f,.27f);
                Beam(glow,V(s*.1f,.34f,76.74f),V(s*.43f,.12f,75.10f),.22f,.12f);
            }
            for(int j=0;j<3;j++)Box(light,0,.16f,75.17f+j*.28f,.56f-j*.10f,.026f,.064f);
        }
        void OrangeryCourt()
        {
            FlagstoneBack(0,81.2f,26f,12f,-.12f,mid);
            for(int j=0;j<4;j++){
                float w=9.6f-j*1.08f;
                Box(j%2==0?ground:trim,0,j*.11f+.045f,76.02f+j*.35f,w,.13f,.62f);
            }
            for(int s=-1;s<=1;s+=2){
                for(int i=0;i<3;i++){
                    float x=s*(3.2f+i*1.48f),z=76.11f+i*.68f;
                    Post(trim,V(x,.10f,z),.57f,.72f,.66f,10);
                    Post(accent,V(x,.72f,z),.74f,.74f,.13f,10);
                    Fern(V(x,.79f,z),.62f,3+i);
                    for(int j=0;j<3;j++){
                        var o=V(x+(j-1)*.31f,1.47f+(j%2)*.22f,z+((j+i)%2)*.15f);
                        StemBlossom(o,.34f+(j%2)*.07f,i+s);
                    }
                }
                // Cast-iron lancets frame the missing central roof panels without obscuring the flowers.
                Arch(V(s*2.42f,.28f,77.14f),Vector3.right,Vector3.forward,.70f,1.49f,.15f,.18f,metal);
                for(int j=0;j<3;j++){
                    float x=s*(8.85f+j*1.8f),z=84.9f;
                    Post(mid,V(x,-.04f,z),.43f,.19f,4.44f+j*.28f);
                    for(int k=0;k<5;k++){
                        float a=k*1.256f+j;var t=V(x,3f+j*.25f,z)+Polar(a)*1.22f;
                        Post(k%3==0?leaf:accent,t,1.43f,.36f,1.82f,7);
                    }
                }
            }
            for(int i=0;i<4;i++)StemBlossom(V((i-1.5f)*.50f,2.87f+(i%2)*.48f,77.93f),.47f+i%2*.09f,i);
        }
        void StemBlossom(Vector3 p,float size,int o)
        {
            Beam(mid,p+Vector3.down*.63f,p,.075f,.09f);
            for(int i=0;i<6;i++){
                float a=i*Mathf.PI/3+.28f*o;var d=V(Mathf.Cos(a),Mathf.Sin(a),0);
                var n=V(-d.y,d.x,0);var l=p+d*size*.69f-n*size*.30f;
                var r=p+d*size*.69f+n*size*.30f;var tip=p+d*size;
                Face(book,p,l,tip);Face(book,p,tip,r);
            }
            Post(glow,p+Vector3.back*.09f,.15f*size,.13f*size,.20f*size,8);
        }
        void ReadingRooms()
        {
            FlagstoneBack(0,81.6f,29.9f,12.2f,-.04f,mid);
            for(int i=0;i<4;i++){
                float w=10.4f-i*.93f;
                Box(ground,0,.025f+i*.088f,75.98f+i*.39f,w,.19f,.71f);
                Box(detail,0,.058f+i*.088f,75.63f+i*.39f,w,.049f,.045f);
            }
            for(int s=-1;s<=1;s+=2){
                for(int i=0;i<4;i++){
                    float x=s*(7.56f+i*2.52f);
                    Box(ground,x,1.49f,83.1f,2.62f,3.07f,1.62f);
                    Box(dark,x,1.42f,82.22f,1.97f,2.81f,.25f);
                    Arch(V(x,0,82.03f),Vector3.right,Vector3.forward,.86f,1.39f,.23f,.28f,trim);
                    Shelf(V(x,.13f,81.98f),Quaternion.identity,1.52f,1.34f,i+s+4);
                    Box(mid,x,3.07f,83.0f,2.62f,.24f,1.93f);
                    Box(trim,x,3.29f,82.97f,2.65f,.17f,2.02f);
                    if(i%2==0){Post(mid,V(x,3.38f,82.97f),.41f,.34f,.6f);Post(trim,V(x,3.99f,82.97f),.44f,.15f,.28f);}
                }
                for(int i=0;i<3;i++){
                    float x=s*(8.35f+i*1.59f);
                    Box(mid,x,-.3f,75.78f,1.61f,.65f,1.49f);
                    Box(leaf,x,-.12f,74.98f,1.61f,.085f,.14f);
                    Box(light,x,-.38f,74.98f,1.61f,.065f,.14f);
                }
            }
            for(int i=0;i<5;i++) {
                float x=-8.9f+i*4.42f;
                Box(brick,x,2.01f,90f,4.49f,4.2f,2.22f);
                var top=V(x,4.16f,88.81f);
                Arch(top,Vector3.right,Vector3.forward,1.63f,.41f,.29f,.72f,mid);
                Box(ground,x,4.14f,89.2f,4.53f,.16f,2.3f);
            }
        }
        void DawnHorizon()
        {
            FlagstoneBack(0,81.33f,28f,12.62f,-.06f,brick);
            for(int s=-1;s<=1;s+=2){
                for(int i=0;i<6;i++){
                    float x=s*(6.62f+i*1.42f);
                    Box(ground,x,.23f,81.84f,1.2f,.47f,1.45f);
                    Box(trim,x,.52f,81.86f,1.28f,.15f,1.56f);
                    Post(brick,V(x,.55f,81.88f),.3f,.26f,.65f,8);
                    Post(light,V(x,1.16f,81.88f),.32f,.19f,.18f,8);
                }
                Box(trim,s*10.23f,1.36f,81.88f,8.50f,.17f,.64f);
            }
            // Three bands of distant terrain sit under the sun; stepped roofs resolve the horizon.
            for(int row=0;row<3;row++){
                float z=91.36f-row*.41f;
                for(int j=0;j<14;j++){
                    float x=-25.4f+j*3.93f;
                    float H(int k)=>1.65f+row*.29f+Mathf.Abs(Mathf.Sin(k*.92f+row*2.0f))*(1.76f+.17f*row);
                    float h=H(j),h2=H(j+1);
                    Pane(row==0?detail:row==1?brick:mid,V(x,-1.43f,z),V(x+3.95f,-1.43f,z),V(x+3.95f,h2,z),V(x,h,z));
                    if(row!=2||j%3==0)continue;
                    float y=(h+h2)/2;
                    Box(mid,x+1.56f,y+.28f,z-.24f,1.34f,.89f,.52f);
                    Face(mid,V(x+.74f,y+.69f,z-.52f),V(x+2.38f,y+.69f,z-.52f),V(x+1.6f,y+1.2f,z-.52f));
                }
            }
        }
    }
}
