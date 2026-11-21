using UnityEngine;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        const string LandmarkDetail = "Landmark facade";

        void PrepareCoastalLandmark()
        {
            if(shell.Find(LandmarkDetail))return;
            var detail=Node(LandmarkDetail,shell);
            var m=new ShifterMasonry();
            if(Port)
            {
                HarborClockFront(m,0,64.15f,1.1f);
                m.Bake(Node("Portico, bell chamber and clock face",detail),owned);
                HarborClockFront(m,-13.6f,49,.62f);
                m.Bake(Node("Western tide tower",detail),owned);
            }
            else
            {
                MeridianRotunda(m,0,76,5.25f);
                for(int side=-1;side<=1;side+=2)MeridianRotunda(m,side*14,55+side*2.6f,3.65f);
                m.Bake(Node("Copper meridians and clerestory windows",detail),owned);
                MeridianStair(m);
                m.Bake(Node("Armillary steps and arcaded tribune",detail),owned);
            }
        }

        // Short wedge-shaped voussoirs have separate front and soffit faces. Local -Z faces the viewer.
        void Archivolt(ShifterMasonry m,Vector3 foot,Quaternion yaw,float radius,float spring,
            float rim,float depth,Material main,Material key,int stones)
        {
            Vector3 V(float x,float y,float z)=>foot+yaw*P(x,y,z);
            for(int i=0;i<stones;i++)
            {
                float a=(i+.018f)*Mathf.PI/stones,b=(i+.982f)*Mathf.PI/stones;
                bool keystone=i==stones/2;
                float outer=radius+rim*(keystone?1.26f:1);
                float front=-depth*(keystone?1.14f:1);
                Vector3 At(float theta,float r,float z)=>V(Mathf.Cos(theta)*r,spring+Mathf.Sin(theta)*r,z);
                var i0=At(a,radius,front);var i1=At(b,radius,front);
                var o0=At(a,outer,front);var o1=At(b,outer,front);
                var j0=At(a,radius,.02f);var j1=At(b,radius,.02f);
                var p0=At(a,outer,.02f);var p1=At(b,outer,.02f);
                var material=keystone?key:main;
                m.Quad(material,i0,i1,o1,o0);m.Quad(material,o0,o1,p1,p0);
                m.Quad(material,i1,i0,j0,j1);m.Quad(material,i0,o0,p0,j0);m.Quad(material,o1,i1,j1,p1);
            }
            for(int side=-1;side<=1;side+=2)
            {
                var x=side*(radius+rim*.5f);
                m.Box(main,V(x,spring*.5f,-depth*.48f),P(rim,spring,depth),yaw);
                m.Box(key,V(x,spring-.04f*radius,-depth*.53f),P(rim*1.43f,rim*.62f,depth*1.25f),yaw);
            }
        }

        void Lancet(ShifterMasonry m,Vector3 foot,Quaternion yaw,float r,float h,bool louvers)
        {
            Vector3 V(float x,float y,float z)=>foot+yaw*P(x,y,z);
            Material recess=louvers?timber:navy;
            float rim=r*.25f,depth=r*.42f;
            m.Box(recess,V(0,h*.5f,-.012f),P(r*2,h,.06f),yaw);
            var center=V(0,h,-.044f);
            for(int i=0;i<10;i++)
            {
                float a=i*Mathf.PI/10,b=(i+1)*Mathf.PI/10;
                m.Triangle(recess,center,V(Mathf.Cos(b)*r,h+Mathf.Sin(b)*r,-.044f),V(Mathf.Cos(a)*r,h+Mathf.Sin(a)*r,-.044f));
            }
            Archivolt(m,foot,yaw,r,h,rim,depth,louvers?cut:brass,louvers?edge:ivoryMetal,7);
            m.Box(louvers?cut:brass,V(0,.03f,-depth*.55f),P((r+rim)*2.26f,rim*.86f,depth*1.5f),yaw);
            if(louvers)
            {
                for(int j=0;j<5;j++)
                {
                    float y=(h+r*.73f)*(j+.7f)/5;
                    float dy=Mathf.Max(0,y-h);
                    float half=Mathf.Sqrt(Mathf.Max(0,r*r-dy*dy));
                    m.Box(plank,V(0,y,-depth*.42f),P(half*1.83f,r*.18f,depth*.76f),yaw*Quaternion.Euler(-24,0,0));
                }
            }
            else
            {
                m.Box(jade,V(0,h*.48f,-.055f),P(r*1.25f,h*.84f,.065f),yaw);
                m.Box(ivoryMetal,V(0,h*.54f,-depth*.44f),P(r*.11f,h*1.09f,depth*.28f),yaw);
                for(int side=-1;side<=1;side+=2)
                    m.Beam(brass,V(0,h*.81f,-depth*.4f),V(side*r*.55f,h+r*.5f,-depth*.4f),r*.10f,r*.12f);
            }
        }

        void HarborClockFront(ShifterMasonry m,float x,float z,float s)
        {
            Vector3 V(float a,float b,float c)=>P(x+s*a,s*b,z+s*c);
            void Box(Material mat,float a,float b,float c,float w,float h,float d)=>
                m.Box(mat,V(a,b,c),P(w,h,d)*s,Quaternion.identity);
            var id=Quaternion.identity;
            // Broad tidal footings taper into projecting corner buttresses.
            Box(quay,0,-.24f,0,4.72f,.91f,4.05f);
            Box(cut,0,.17f,0,4.64f,.17f,3.98f);
            for(int j=0;j<4;j++)Box(j==3?edge:quay,0,-.055f+j*.114f,-3.05f+j*.26f,
                2.65f-j*.09f,.22f+j*.18f,.48f);
            for(int side=-1;side<=1;side+=2)
            {
                float a=side;
                Box(quay,2.02f*a,1.03f,-1.30f,.70f,1.86f,1.26f);
                Box(cut,2.02f*a,1.94f,-1.30f,.81f,.18f,1.33f);
                m.Beam(foundation,V(2.02f*a,1.88f,-1.28f),V(1.65f*a,4.19f,-1.37f),.49f*s,.85f*s);
                Box(edge,1.67f*a,4.19f,-1.32f,.57f,.13f,.88f);
                for(int j=0;j<5;j++)Box(j%2==0?quay:cut,1.65f*a,.57f+j*.57f,-1.71f,
                    j%2==0?.42f:.29f,.21f,.23f);
                Lancet(m,V(.67f*a,2.80f,-1.69f),id,.39f*s,.84f*s,true);
                Box(timber,1.40f*a,6.05f,-1.47f,.19f,2.02f,.20f);
            }
            // Recessed double doors sit behind two distinct orders of arch stone.
            var entrance=V(0,.35f,-1.72f);float doorR=.70f*s,doorH=1.06f*s;
            Lancet(m,entrance,id,doorR,doorH,false);
            Archivolt(m,V(0,.35f,-1.86f),id,.90f*s,doorH,.29f*s,.33f*s,cut,edge,9);
            for(int side=-1;side<=1;side+=2)
            {
                Box(plank,side*.32f,.95f,-1.85f,.59f,1.15f,.10f);
                for(int j=0;j<2;j++)Box(oxide,side*.33f,.62f+j*.54f,-1.92f,.53f,.07f,.062f);
                Box(brass,side*.13f,.89f,-1.94f,.09f,.17f,.052f);
            }
            // The dial projects clear of the thicker masonry belt below it.
            var dialCenter=V(0,6.09f,-1.95f);
            Box(timber,0,6.09f,-1.77f,2.70f,2.29f,.34f);
            var q=Quaternion.Euler(90,0,0);
            OrbitalHoop(m,brass,dialCenter,q,1.04f*s,.16f*s,32);
            for(int j=0;j<12;j++)
                m.Beam(j%3==0?ivory:gold,OrbitPoint(dialCenter,q,(j%3==0?.73f:.82f)*s,j*30),
                    OrbitPoint(dialCenter,q,.92f*s,j*30),.070f*s,.068f*s);
            m.Beam(ivory,V(0,6.09f,-2.02f),V(-.56f,6.62f,-2.02f),.11f*s,.09f*s);
            m.Beam(gold,V(0,6.09f,-2.03f),V(.68f,6.31f,-2.03f),.12f*s,.09f*s);
            Box(gold,0,6.09f,-2.06f,.20f,.20f,.09f);
            Box(timber,0,7.28f,0,4.23f,.28f,3.65f);
            Box(brass,0,7.44f,0,4.38f,.11f,3.77f);
            for(int j=-2;j<=2;j++)m.Beam(cut,V(j*.72f,6.89f,-1.42f),V(j*.72f,7.23f,-1.84f),.17f*s,.22f*s);
            for(int side=-1;side<=1;side+=2)for(int end=-1;end<=1;end+=2)
            {
                var corner=V(2.01f*side,7.46f,1.66f*end);
                m.Column(copper,corner,.14f*s,.14f*s,.22f*s,6);
                m.Column(gold,corner+Vector3.up*.2f*s,.17f*s,.018f*s,.47f*s,6);
            }
            m.Column(brass,V(0,9.51f,0),.19f*s,.07f*s,.44f*s,8);
        }

        void MeridianRotunda(ShifterMasonry m,float x,float z,float r)
        {
            var c=P(x,0,z);
            int sides=12;
            float face=r*Mathf.Cos(Mathf.PI/sides);
            for(int i=0;i<sides;i++)
            {
                float a=i*360f/sides,ar=a*Mathf.Deg2Rad;
                var normal=P(Mathf.Sin(ar),0,Mathf.Cos(ar));
                var foot=c+normal*(face+.028f)+Vector3.up*(r*.12f);
                Lancet(m,foot,Quaternion.Euler(0,a+180,0),r*.128f,r*.37f,false);
                float edge=(a+15f)*Mathf.Deg2Rad;
                var radial=P(Mathf.Sin(edge),0,Mathf.Cos(edge));
                var pilaster=c+radial*(r+.026f);
                var tangent=Quaternion.Euler(0,a+15,0);
                m.Box(cut,pilaster+Vector3.up*(.42f*r),P(.043f*r,r*.89f,.071f*r),tangent);
                m.Box(brass,pilaster+Vector3.up*(.87f*r),P(.082f*r,.072f*r,.101f*r),tangent);
                Vector3 DomePoint(int n)
                {
                    float t=n*Mathf.PI/12;
                    return c+radial*((r+.047f)*Mathf.Cos(t))+Vector3.up*(r+.25f+(r+.047f)*Mathf.Sin(t));
                }
                for(int j=0;j<6;j++)m.Beam(i%3==0?brass:oxide,DomePoint(j),DomePoint(j+1),r*.038f,r*.046f);
            }
            m.Column(brass,c+Vector3.up*(r*.035f),r*1.03f,r*1.03f,.14f,12);
            m.Column(oxide,c+Vector3.up*(r*.9f),r*1.022f,r*1.035f,.18f,12);
        }

        void MeridianStair(ShifterMasonry m)
        {
            var c=P(0,0,64.3f);
            m.Column(navy,c+Vector3.down*1.05f,3.64f,3.38f,1.24f,8);
            m.Column(brass,c+Vector3.up*.18f,3.42f,3.40f,.14f,8);
            m.Column(nightPaving,c+Vector3.up*.30f,3.08f,2.95f,.31f,8);
            m.Column(oxide,c+Vector3.up*.61f,2.69f,2.63f,.20f,8);
            m.Column(navy,c+Vector3.up*.80f,2.15f,1.53f,1.20f,8);
            m.Column(brass,c+Vector3.up*1.96f,1.55f,1.43f,.17f,8);
            for(int j=0;j<5;j++)
            {
                float top=.045f+j*.145f;
                m.Box(nightPaving,0,(top-.28f)*.5f,60.25f+j*.34f,3.45f-j*.19f,top+.28f,.42f);
                m.Box(ivoryMetal,0,top+.018f,60.06f+j*.34f,3.43f-j*.19f,.045f,.055f);
            }
            for(int side=-1;side<=1;side+=2)
            {
                m.Box(foundation,side*4.91f,-1.30f,67.23f,4.93f,2.15f,1.24f);
                m.Box(oxide,side*4.91f,-.24f,67.21f,5.04f,.18f,1.38f);
                for(int i=0;i<2;i++)
                {
                    float x=side*(3.8f+i*2.20f);
                    var foot=P(x,-.61f,67.2f+.15f*i);
                    Archivolt(m,foot,Quaternion.identity,.89f,2.16f,.21f,.44f,quay,brass,9);
                    for(int end=-1;end<=1;end+=2)
                        m.Box(cut,x+end*1f,-.11f,foot.z-.20f,.31f,.95f,.53f);
                }
                m.Beam(ivoryMetal,P(side*1.33f,1.06f,63.63f),P(side*.97f,3.79f,63.60f),.14f,.16f);
            }
            // Zenith index on the pedestal echoes the dial etched into the combat court.
            var axis=P(0,1.48f,62.68f);
            OrbitalHoop(m,brass,axis,Quaternion.Euler(90,0,0),.38f,.082f,20);
            m.Beam(ivoryMetal,axis+P(-.29f,-.21f,-.04f),axis+P(.29f,.22f,-.04f),.08f,.075f);
        }
    }
}
