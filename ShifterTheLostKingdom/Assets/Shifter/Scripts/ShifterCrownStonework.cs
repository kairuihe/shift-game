using UnityEngine;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        void BuildCrownStonework()
        {
            masonry = new ShifterMasonry();
            Platform("Letter landing",-5.8f,5.8f,-15.5f,-7.5f,0);
            Platform("Southern plaza",-8,8,-7.5f,18,0);
            Platform("Chain watch",-8,8,25.5f,43,0);
            Platform("Royal gate forecourt",-8,8,43,62,0);

            // The pavement's copper lines physically connect the two south-gate instruments.
            foreach (int side in new[]{-1,1})
            {
                float x=side*4;
                masonry.Box(brass,x,.017f,8.6f,.09f,.027f,6.6f);
                masonry.Box(brass,x*.5f,.017f,11.8f,4,.027f,.09f);
                for(int i=0;i<6;i++)
                {
                    float z=-5+i*4.1f;
                    Parapet(side*7.84f,z,.4f,2.2f,.70f);
                }
                for(int i=0;i<8;i++)
                {
                    float z=26.9f+i*4.7f;
                    Parapet(side*7.84f,z,.4f,2.9f,.72f);
                }
                Pier(side*7.25f,11.9f,3.4f);
                Pennant(side*7.25f,11.9f,1.8f,banner);
                Pier(side*7.25f,33.85f,2.8f);
                Pennant(side*7.25f,33.85f,1.2f,oxide);
                Pier(side*6.2f,43.8f,2.35f);
                Pennant(side*6.2f,43.8f,1.05f,banner);
                Beacon(side*5.9f,55.6f,.82f);
            }

            masonry.Ring(brass,new Vector3(0,.025f,2),2.48f,.11f,32);
            masonry.Ring(cut,new Vector3(0,.025f,2),2.22f,.10f,32);
            CrownCompass(new Vector3(0,.036f,2),1.70f);
            for(int i=0;i<3;i++) Chevron(0,.04f,-5.3f+i*.52f,.84f,brass);
            // An anchored winch and an iron wheel, each with its own matching deck inlay.
            for(int j=-1;j<=1;j+=2)
                masonry.Box(brass,CrownWeight.x+j*.77f,.032f,CrownWeight.z+.9f,.14f,.052f,4.5f);
            masonry.Ring(gold,new Vector3(CrownChart.x,.036f,CrownChart.z),1.21f,.075f,24);
            masonry.Column(cut,new Vector3(CrownChart.x,0,CrownChart.z),.82f,.72f,.32f,8);
            masonry.Column(ink,new Vector3(CrownWheel.x,0,CrownWheel.z+.23f),.53f,.4f,1.04f,8);
            masonry.Box(oxide,CrownWheel.x,1.12f,CrownWheel.z+.32f,1.04f,.34f,.61f);
            masonry.Ring(leafLight,CrownRoot+Vector3.up*.035f,.9f,.10f,16);
            for (int i=0;i<3;i++)
            {
                float x=CrownRoot.x+.54f*(i-1);
                var basePoint=new Vector3(x,.04f,17.65f);
                masonry.Column(leaf,basePoint,.15f,.09f,.42f+(i%2)*.13f,6);
                masonry.Column(leafLight,basePoint+Vector3.up*.36f,.14f,.01f,.25f,5);
            }
            for (int i=0;i<4;i++)
            {
                float x=-6.15f+i*4.1f;
                masonry.Box(brass,x,.018f,17.72f,.58f,.035f,.16f);
                masonry.Box(brass,x,.018f,25.75f,.58f,.035f,.16f);
            }
            masonry.Column(ink,CrownLetter,.50f,.41f,.53f,6);
            masonry.Box(ivory,CrownLetter+new Vector3(0,.57f,0),new Vector3(.63f,.055f,.41f),Quaternion.Euler(0,-16,0));
            masonry.Box(banner,CrownLetter+new Vector3(.08f,.61f,-.05f),new Vector3(.12f,.048f,.11f),Quaternion.Euler(0,-16,0));

            for (int k=0;k<3;k++)
            {
                float rr=3.0f+k*.63f;
                masonry.Ring(k==0?brass:cut,new Vector3(0,.025f,51),rr,k==0?.075f:.13f,32);
            }
            CrownCompass(new Vector3(0,.04f,51),1.32f);
            masonry.Ring(gold,CrownLever+Vector3.up*.032f,.96f,.08f,16);
            masonry.Ring(brass,CrownOutlet+Vector3.up*.034f,1.43f,.14f,24);
            for(int i=0;i<3;i++) Chevron(0,.03f,55.5f+i*.58f,1.05f,gold);
            AddCrownDistrictDetails();
            masonry.Bake(Node("Inlaid terraces and plinths",shell),owned);
            masonry=null;
        }

        void CrownCompass(Vector3 c,float length)
        {
            for (int i=0;i<4;i++)
            {
                var turn=Quaternion.Euler(0,i*90,0);
                var tip=c+turn*(Vector3.forward*length);
                var right=c+turn*(Vector3.right*.27f);
                var left=c+turn*(Vector3.left*.27f);
                masonry.Triangle(brass,c,left,tip);
                masonry.Triangle(ivory,c,tip,right);
            }
        }

        void BuildCrownInstruments()
        {
            courtDoor=Grate("The south chain lock",new Vector3(0,0,11.95f),17.6f,false);
            crownGrille=Grate("North bank shadow portcullis",new Vector3(0,0,33.85f),17.6f,true)
                .GetComponentInChildren<BoxCollider>();
            plateWeight=Model("Keystone",actions,CrownWeight,Vector3.zero,.83f).transform;
            AddCollider(plateWeight,"Counterweight body",Vector3.up*.46f,new Vector3(1.8f,.92f,1.6f));
            Model("Relief",actions,CrownChart,new Vector3(0,180,0),.84f);
            tideWheel=Model("CanalWheel",actions,CrownWheel,new Vector3(0,180,0),.86f).transform;

            var glints=new ShifterMasonry();
            sunLines=Node("Daylight in the river map",actions);
            sunLines.localPosition=CrownChart+new Vector3(0,-.86f,-1.45f);
            glints.Ring(ember,Vector3.zero,.69f,.12f,16);
            for(int i=0;i<8;i++)
            {
                var v=Quaternion.Euler(0,45*i,0)*Vector3.forward;
                glints.Beam(gold,v*.78f,v*1.02f,.09f,.055f);
            }
            glints.Bake(sunLines,owned);
            frozenRim=Node("Frost on the stopped drive",actions);
            frozenRim.localPosition=CrownWheel+new Vector3(0,0,-.22f);
            for (int i=0;i<9;i++)
            {
                var r=Quaternion.Euler(0,0,i*40)*Vector3.up;
                glints.Beam(foam,r*.65f,r*(i%2==0?1.05f:.91f),.08f,.11f);
            }
            glints.Bake(frozenRim,owned);

            rootSpan=Node("Living timber trestle",actions);
            rootSpan.localPosition=new Vector3(-2.5f,0,17.85f);
            const float length=7.82f;
            var bridge=new ShifterMasonry();
            const int ties=23;
            for (int i=0;i<ties;i++)
            {
                float z=(i+.5f)*length/ties;
                bridge.Box(i%4==0?leaf:copper,new Vector3(0,-.115f,z),
                    new Vector3(2.84f,.23f,length/ties-.022f),Quaternion.Euler(0,Mathf.Sin(i*1.2f)*1.8f,0));
                for(int side=-1;side<=1;side+=2)
                {
                    Vector3 a=new Vector3(side*(1.27f+.07f*Mathf.Sin(i*.7f)),.09f,z);
                    Vector3 b=new Vector3(side*(1.27f+.07f*Mathf.Sin((i+1)*.7f)),.09f,z+length/ties);
                    bridge.Beam(leaf,a,b,.16f,.16f);
                    if(i%5==0)
                    {
                        bridge.Beam(leaf,a,a+new Vector3(side*.22f,.43f,.28f),.095f,.11f);
                        bridge.Column(leafLight,a+new Vector3(side*.21f,.37f,.24f),.14f,.01f,.21f,5);
                    }
                }
            }
            bridge.Bake(rootSpan,owned);
            rootDeck=AddCollider(rootSpan,"Living span deck",new Vector3(0,-.15f,length*.5f),new Vector3(2.85f,.30f,length));
            chainHandle=CrownControl("Shadow gate capstan",CrownLever,.73f);
            outletHandle=CrownControl("Royal emergency handwheel",CrownOutlet,1.05f);
        }

        Transform CrownControl(string title,Vector3 position,float radius)
        {
            var stand=Node(title,actions);
            stand.localPosition=position;
            var m=new ShifterMasonry();
            m.Column(foundation,Vector3.zero,radius*.85f,radius*.62f,.36f,8);
            m.Column(brass,Vector3.up*.36f,radius*.42f,radius*.3f,.65f,8);
            m.Bake(stand,owned);
            AddCollider(stand,"Capstan footing",Vector3.up*.4f,new Vector3(radius,.8f,radius));
            var handle=Node("Pivot",stand);
            handle.localPosition=Vector3.up*1.03f;
            const int n=12;
            for (int i=0;i<n;i++)
            {
                float a=i*2*Mathf.PI/n,b=(i+1)*2*Mathf.PI/n;
                Vector3 u=new Vector3(Mathf.Sin(a),.72f*Mathf.Cos(a),.69f*Mathf.Cos(a))*radius;
                Vector3 v=new Vector3(Mathf.Sin(b),.72f*Mathf.Cos(b),.69f*Mathf.Cos(b))*radius;
                m.Beam(gold,u,v,.11f,.13f);
                if(i%3==0)m.Beam(copper,Vector3.zero,u,.11f,.14f);
            }
            m.Bake(handle,owned);
            return handle;
        }
    }
}
