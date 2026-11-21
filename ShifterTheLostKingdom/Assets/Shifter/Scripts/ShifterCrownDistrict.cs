using UnityEngine;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        void AddCrownDistrictDetails()
        {
            // Houses straddle the outer retaining walls; the centre stays clear from the letter to the gates.
            WaterMerchant(-7.95f,-4.8f,3.55f,3.06f,true);
            WaterMerchant(8.22f,4.8f,3.12f,2.77f,false);
            WaterMerchant(-8.02f,15.9f,3.12f,2.61f,false);
            WaterMerchant(8.14f,30.55f,3.3f,2.95f,true);
            DryPulleyWell(5.77f,-4.0f);
            DistrictJug(-6.1f,-6.95f,.88f,copper);
            DistrictJug(-5.48f,-6.69f,.59f,oxide);
            DistrictJug(-5.98f,14.28f,.83f,oxide);
            DistrictJug(-5.44f,14.45f,.61f,copper);
            PressureHouse(-7.24f,38.65f);
            PressureHouse(7.04f,47.72f);
            CourtStandard(-6.5f,46.5f,oxide);
            CourtStandard(6.57f,54.05f,banner);
            CourtStandard(-6.45f,57.1f,banner);
        }

        // Angular gabled clay roofs, a deep shuttered niche and a four-segment canvas on timber brackets.
        void WaterMerchant(float x,float z,float w,float h,bool upperWindow)
        {
            const float d=2.32f;
            float front=z-d*.5f;
            masonry.Box(foundation,x,-.57f,z,w+.25f,1.31f,d+.2f);
            masonry.Box(stoneB,x,h*.5f,z,w,h,d);
            masonry.Box(cut,x,.19f,z,w+.13f,.36f,d+.13f);
            masonry.Box(edge,x,h-.06f,z,w+.17f,.16f,d+.14f);
            AddCollider(collision,"Aqueduct street house",new Vector3(x,h*.5f,z),new Vector3(w,h,d));
            // Front and back slopes have an overhang, a ridge cap and sparse divided courses.
            float r=w*.5f+.22f, eave=h+.04f, rise=.89f;
            Vector3 Roof(float dx,float dz,float y)=>new Vector3(x+dx,y,z+dz);
            float near=-d*.5f-.21f,far=d*.5f+.21f;
            float roofAngle=Mathf.Atan2(rise,far)*Mathf.Rad2Deg;
            float run=Mathf.Sqrt(far*far+rise*rise);
            masonry.Box(banner,Roof(0,near*.5f,eave+rise*.5f),new Vector3(r*2,.15f,run),Quaternion.Euler(-roofAngle,0,0));
            masonry.Box(copper,Roof(0,far*.5f,eave+rise*.5f),new Vector3(r*2,.15f,run),Quaternion.Euler(roofAngle,0,0));
            masonry.Beam(copper,Roof(-r-.04f,0,eave+rise+.09f),Roof(r+.04f,0,eave+rise+.09f),.16f,.17f);
            masonry.Beam(copper,Roof(-r,near,eave),Roof(r,near,eave),.15f,.16f);
            for(int k=-2;k<=2;k++)
            {
                float xx=k*w*.185f;
                masonry.Beam(copper,Roof(xx,near,eave+.082f),Roof(xx,0,eave+rise+.083f),.09f,.074f);
            }
            for(int side=-1;side<=1;side+=2)
            {
                Vector3 a=Roof(side*(r-.15f),near+.18f,eave), b=Roof(side*(r-.15f),0,eave+rise), c=Roof(side*(r-.15f),far-.18f,eave);
                masonry.Triangle(stoneA,a,b,c);masonry.Triangle(stoneA,c,b,a);
                masonry.Box(cut,x+side*(w*.5f-.15f),h*.5f,front-.035f,.15f,h,.095f);
            }
            float face=front-.035f, doorX=x-w*.195f;
            // The dark door opening is outlined by jambs and a lintel; a partly open shutter cuts across it.
            masonry.Box(ink,doorX,.88f,face,.85f,1.66f,.06f);
            masonry.Box(copper,doorX-.09f,.80f,face-.055f,.48f,1.47f,.075f);
            masonry.Box(brass,doorX+.08f,.83f,face-.105f,.11f,.07f,.034f);
            foreach(float side in new[]{-1f,1f})
                masonry.Box(edge,doorX+side*.49f,.91f,face,.15f,1.77f,.15f);
            masonry.Box(edge,doorX,1.83f,face,1.15f,.15f,.17f);
            float winX=x+w*.23f;
            masonry.Box(ink,winX,1.27f,face,.75f,.75f,.08f);
            masonry.Box(oxide,winX-.46f,1.27f,face-.03f,.18f,.83f,.07f);
            masonry.Box(oxide,winX+.46f,1.27f,face-.03f,.18f,.83f,.07f);
            masonry.Box(edge,winX,.86f,face-.13f,1.15f,.15f,.32f);
            if(upperWindow)
            {
                masonry.Box(foundation,x,2.57f,face,.61f,.48f,.08f);
                masonry.Box(gold,x,2.57f,face-.055f,.052f,.42f,.03f);
            }
            int strips=5;
            float awningW=w+.28f, depth=.94f, rearY=2.26f, lipY=1.96f;
            for(int k=0;k<strips;k++)
            {
                var cloth=k==1||k==3?oxide:quay;
                float x0=x-awningW*.5f+k*awningW/strips,x1=x0+awningW/strips;
                var a=new Vector3(x0,lipY,front-depth);
                var b=new Vector3(x0,rearY,front-.03f);
                var c=new Vector3(x1,rearY,front-.03f);
                var d0=new Vector3(x1,lipY,front-depth);
                masonry.Quad(cloth,a,b,c,d0);masonry.Quad(cloth,d0,c,b,a);
                var t=a+Vector3.down*(k%2==0?.21f:.15f);
                var u=d0+Vector3.down*(k%2==0?.21f:.15f);
                masonry.Quad(cloth,t,a,d0,u);
                masonry.Box(ivory,(a.x+d0.x)*.5f,t.y+.034f,t.z-.015f,(d0.x-a.x)*.94f,.044f,.029f);
            }
            masonry.Box(brass,x,lipY+.015f,front-depth,awningW+.12f,.076f,.076f);
            for(int side=-1;side<=1;side+=2)
                masonry.Beam(copper,new Vector3(x+side*(w*.5f-.05f),1.32f,front-.03f),new Vector3(x+side*(w*.5f-.05f),lipY-.04f,front-depth),.082f,.09f);
            masonry.Box(copper,winX,.65f,front-.62f,1.18f,.12f,.62f);
            for(int i=-1;i<=1;i+=2)
                masonry.Box(ink,winX+i*.42f,.32f,front-.70f,.075f,.65f,.09f);
            DistrictJug(winX-.14f,front-.64f,.40f,oxide,.72f);
        }

        void DistrictJug(float x,float z,float scale,Material clay,float baseY=0)
        {
            void Segment(float y,float r,float top,float height,Material m) =>
                masonry.Column(m,new Vector3(x,baseY+y*scale,z),r*scale,top*scale,height*scale,10);
            Segment(0,.23f,.35f,.15f,clay);Segment(.15f,.35f,.42f,.36f,clay);
            Segment(.51f,.42f,.23f,.23f,clay);Segment(.74f,.23f,.18f,.14f,clay);
            Segment(.87f,.215f,.215f,.07f,ivory);Segment(.942f,.15f,.15f,.009f,ink);
            for(int i=-1;i<=1;i+=2)
            {
                Vector3 P(float dx,float y)=>new Vector3(x+i*dx*scale,baseY+y*scale,z);
                masonry.Beam(clay,P(.20f,.78f),P(.43f,.68f),.077f*scale,.093f*scale);
                masonry.Beam(clay,P(.43f,.68f),P(.38f,.42f),.08f*scale,.093f*scale);
            }
        }

        void DryPulleyWell(float x,float z)
        {
            Vector3 p=new Vector3(x,0,z);
            masonry.Column(cut,p,.99f,.96f,.14f,12);
            masonry.Column(ink,p+Vector3.up*.14f,.74f,.73f,.12f,12);
            // Individual voussoirs form an open shaft; the interior stays down in shadow.
            for(int i=0;i<12;i++)
            {
                float a=2*Mathf.PI*i/12+.013f,b=2*Mathf.PI*(i+1)/12-.013f;
                Vector3 V(float r,float t,float y)=>p+new Vector3(r*Mathf.Sin(t),y,r*Mathf.Cos(t));
                var A=V(.91f,a,.14f);var B=V(.91f,b,.14f);var C=V(.96f,b,.78f);var D=V(.96f,a,.78f);
                var E=V(.70f,a,.78f);var F=V(.70f,b,.78f);
                masonry.Quad(i%3==0?stoneC:stoneA,A,B,C,D);masonry.Quad(edge,D,C,F,E);
                masonry.Quad(foundation,E,F,V(.70f,b,.14f),V(.70f,a,.14f));
            }
            for(int i=-1;i<=1;i+=2)
            {
                masonry.Box(copper,x+i*.96f,1.08f,z,.145f,2.16f,.18f);
                masonry.Box(brass,x+i*.96f,.69f,z,.17f,.12f,.20f);
            }
            masonry.Beam(copper,p+new Vector3(-1.12f,2.09f,0),p+new Vector3(1.12f,2.09f,0),.165f,.19f);
            masonry.Beam(brass,p+new Vector3(-.98f,1.79f,0),p+new Vector3(1.18f,1.79f,0),.095f,.11f);
            for(int k=0;k<5;k++)
                masonry.Box(k%2==0?ivory:brass,x-.17f+k*.077f,1.79f,z,.072f,.27f,.25f);
            masonry.Beam(ivory,p+new Vector3(.07f,1.77f,-.09f),p+new Vector3(.07f,.96f,-.10f),.038f,.038f);
            var bucket=p+new Vector3(.07f,.67f,-.10f);
            masonry.Column(copper,bucket,.17f,.22f,.31f,9);
            masonry.Column(ink,bucket+Vector3.up*.313f,.16f,.17f,.012f,9);
            masonry.Beam(brass,bucket+new Vector3(-.17f,.31f,0),bucket+new Vector3(0,.47f,0),.027f,.035f);
            masonry.Beam(brass,bucket+new Vector3(0,.47f,0),bucket+new Vector3(.17f,.31f,0),.027f,.035f);
            AddCollider(collision,"Dry drinking well",p+Vector3.up*.42f,new Vector3(1.93f,.84f,1.92f));
            DistrictJug(x-1.12f,z-.47f,.73f,copper);DistrictJug(x-.81f,z-1.02f,.54f,oxide);
        }

        void CourtStandard(float x,float z,Material cloth)
        {
            var p=new Vector3(x,0,z);
            masonry.Column(foundation,p,.48f,.42f,.18f,8);
            masonry.Column(cut,p+Vector3.up*.18f,.34f,.20f,.69f,8);
            masonry.Column(brass,p+Vector3.up*.77f,.09f,.055f,2.61f,8);
            masonry.Column(gold,p+Vector3.up*3.34f,.16f,0,.46f,6);
            masonry.Box(gold,x,3.14f,z,1.66f,.10f,.11f);
            float f=z-.092f;
            Vector3 P(float dx,float y,float d=0)=>new Vector3(x+dx,y,f-d);
            Vector3 a=P(-.69f,3.11f),b=P(.69f,3.11f),c=P(.64f,1.56f),d=P(.31f,1.73f),e=P(0,1.29f),g=P(-.29f,1.75f),h=P(-.61f,1.58f);
            masonry.Quad(cloth,a,b,c,h);masonry.Triangle(cloth,c,d,e);masonry.Triangle(cloth,h,e,g);
            masonry.Triangle(cloth,h,c,e);
            // Mirrored wing, breast, beak and the notched tail repeat the kingfisher on the city sluice.
            void Emblem(float ax,float ay,float bx,float by,float cx,float cy)
            {
                var u=P(ax,ay,.030f);var v=P(bx,by,.030f);var w=P(cx,cy,.030f);
                if(Vector3.Cross(v-u,w-u).z>0)masonry.Triangle(gold,u,w,v);
                else masonry.Triangle(gold,u,v,w);
            }
            Emblem(-.43f,2.83f,.05f,2.55f,-.10f,2.27f);
            Emblem(-.50f,2.58f,-.04f,2.52f,-.16f,2.29f);
            Emblem(-.12f,2.30f,.13f,2.64f,.24f,2.39f);
            Emblem(.11f,2.57f,.28f,2.57f,.43f,2.50f);
            Emblem(.03f,2.38f,-.28f,1.98f,-.15f,2.40f);
            masonry.Box(ivory,x,2.98f,f-.025f,1.30f,.045f,.017f);
            AddCollider(collision,"Standard plinth",p+Vector3.up*.38f,new Vector3(.72f,.76f,.72f));
        }

        void PressureHouse(float x,float z)
        {
            Vector3 p=new Vector3(x,0,z);
            masonry.Column(foundation,p,.88f,.90f,.26f,10);
            masonry.Column(copper,p+Vector3.up*.26f,.72f,.57f,.84f,10);
            masonry.Column(brass,p+Vector3.up*1.1f,.67f,.69f,.13f,12);
            masonry.Column(oxide,p+Vector3.up*1.23f,.54f,.36f,.35f,12);
            masonry.Column(gold,p+Vector3.up*1.58f,.28f,.24f,.11f,12);
            for(int k=0;k<8;k++)
            {
                float t=k*Mathf.PI/4f;
                masonry.Column(ink,p+new Vector3(Mathf.Sin(t)*.60f,1.23f,Mathf.Cos(t)*.60f),.047f,.047f,.05f,6);
            }
            for(int k=-1;k<=1;k+=2)
            {
                var s=p+new Vector3(k*.45f,.71f,.11f);
                var q=p+new Vector3(k*.94f,.71f,.11f);
                var t=p+new Vector3(k*1.08f,.48f,.11f);
                masonry.Beam(copper,s,q,.30f,.31f);masonry.Beam(copper,q,t,.29f,.29f);
                masonry.Column(copper,new Vector3(t.x,.015f,t.z),.158f,.158f,.50f);
                masonry.Column(brass,new Vector3(t.x,.04f,t.z),.21f,.21f,.077f,10);
            }
            // A cream dial with a dark pointer gives the silhouette an orientation from the game camera.
            masonry.Box(ink,x,1.50f,z-.39f,.54f,.49f,.12f);
            masonry.Box(ivory,x,1.50f,z-.47f,.44f,.39f,.058f);
            masonry.Beam(banner,p+new Vector3(-.14f,1.37f,-.51f),p+new Vector3(.1f,1.63f,-.51f),.043f,.035f);
            AddCollider(collision,"District relief valve",p+Vector3.up*.68f,new Vector3(1.76f,1.36f,1.72f));
        }
    }
}
