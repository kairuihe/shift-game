using UnityEngine;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        Material plank, timber, rust, cream, navy, jade, sky, ivoryMetal, nightPaving;
        const string SequelShell="Campaign precinct";
        static readonly Rect SailmakersPier = Rect.MinMaxRect(-7.7f, 24f, 7.8f, 40f);

        void CoastalPalette()
        {
            Palette();
            if(plank)return;
            plank=Colour("Oak · wet decking","A37A57");
            var oakGrain=Resources.Load<Texture2D>("Shifter/Print/HarborOak");
            if(oakGrain)
            {
                plank.SetTexture("_BaseMap",oakGrain);
                plank.SetTextureScale("_BaseMap",new Vector2(.14f,.27f));
            }
            timber=Colour("Oak · tarred beam","433A47");
            rust=Colour("Copper · oxblood","A44C43");
            cream=Colour("Canvas · sailcloth","EEDBB1");
            navy=Colour("Observatory · midnight basalt","31304D");
            jade=Colour("Enamel · deep tide","338F95");
            sky=Colour("Aether · polar blue","85C7D9",.22f);
            nightPaving=Colour("Observatory · carved amethyst slate","66677C");
            var cutStone=Resources.Load<Texture2D>("Shifter/Print/CutLimestone");
            if(cutStone && nightPaving.HasProperty("_BaseMap"))
            {nightPaving.SetTexture("_BaseMap",cutStone);nightPaving.SetTextureScale("_BaseMap",new Vector2(.16f,.16f));}
            ivoryMetal=Colour("Silver · celestial dial","D5CCD7",.08f);
        }

        public void PrepareSequelArchitecture()
        {
            CoastalPalette();
            shell=transform.Find(SequelShell);
            if(shell){PrepareCoastalLandmark();return;}
            shell=Node(SequelShell,transform);
            collision=Node("Walkable and solid architecture",shell);
            masonry=new ShifterMasonry();
            if(Port)HarborLandscape();else ObservatoryLandscape();
            masonry.Bake(Node(Port?"Quay, hulls and watchtower":"Astronomical terraces and planetarium",shell),owned);
            masonry=null;
            PrepareCoastalLandmark();
        }

        static Vector3 P(float x,float y,float z) => new Vector3(x,y,z);
        static Vector3 OrbitPoint(Vector3 center, Quaternion pose,float radius,float angle)
        {
            float a=angle*Mathf.Deg2Rad;
            return center+pose*new Vector3(Mathf.Sin(a)*radius,0,Mathf.Cos(a)*radius);
        }
        static void OrbitalHoop(ShifterMasonry m,Material metal,Vector3 center,Quaternion pose,float radius,float width,int sides)
        {
            for(int i=0;i<sides;i++)
                m.Beam(metal,OrbitPoint(center,pose,radius,i*360f/sides),
                    OrbitPoint(center,pose,radius,(i+1)*360f/sides),width,width);
        }

        void Wharf(string label,float left,float right,float front,float back)
        {
            float w=right-left,mid=(left+right)/2;
            AddCollider(collision,label,P(mid,-.38f,(front+back)/2),P(w,.76f,back-front));
            masonry.Box(timber,mid,-.31f,(front+back)/2,w,.55f,back-front);
            int count=Mathf.CeilToInt((back-front)/.70f);
            float dz=(back-front)/count;
            for(int i=0;i<count;i++)
            {
                float z=front+(i+.5f)*dz;
                float seam=Mathf.Lerp(left+1.6f,right-1.6f,((i*7+3)%13)/12f);
                masonry.Box(i%9==1?copper:plank,(left+seam)/2,-.055f,z,seam-left-.024f,.11f,dz-.018f);
                masonry.Box(i%7==2?copper:plank,(right+seam)/2,-.055f,z,right-seam-.024f,.11f,dz-.018f);
                if(i%3!=0)continue;
                for(int side=0;side<2;side++)
                {
                    float x=side==0?left+.2f:right-.2f;
                    masonry.Column(ink,P(x,.006f,z),.052f,.052f,.018f,5);
                }
            }
            for(int i=0;i<2;i++)
            {
                float x=i==0?left+.22f:right-.22f;
                masonry.Box(brass,x,-.105f,(front+back)/2,.25f,.18f,back-front);
                for(float z=front+.7f;z<back;z+=4.4f)
                {
                    masonry.Column(timber,P(x,-2.85f,z),.27f,.32f,3.23f,8);
                    masonry.Column(oxide,P(x,.23f,z),.34f,.34f,.12f,8);
                    masonry.Column(brass,P(x,.38f,z),.33f,.27f,.07f,8);
                }
            }
        }

        void HarborLandscape()
        {
            masonry.Box(water,0,-1.82f,29,144,.22f,137);
            for(int i=0;i<82;i++)
            {
                float x=(i%2==0?-1:1)*(10.3f+(i*23%33));
                float z=-19+i*19%100;
                masonry.Box(i%4==0?foam:deep,x,-1.695f,z,.34f+(i%4)*.56f,.025f,.05f+(i%3)*.018f);
            }
            Wharf("Pilots' pontoon",-8.2f,8.2f,-13.5f,11.2f);
            Wharf("Crane runway",-7.8f,6.5f,11.2f,17.5f);
            Wharf("Sailmakers' pier", SailmakersPier.xMin, SailmakersPier.xMax, SailmakersPier.yMin, SailmakersPier.yMax);
            Wharf("Harbor court",-8.5f,8.5f,40,60);
            for(int side=-1;side<=1;side+=2)
            {
                for(int i=0;i<4;i++)HarborCrate(masonry,P(side*(7.6f-i%2*.64f),0,-4+i*3.65f),.76f+i%2*.2f,i*13);
                HarborCrane(side*(side<0?8.2f:9.7f),side<0?15:30,side);
                HarborShip(side*(side<0?11.4f:14.3f),side<0?-1:9,side);
                HarborShip(side*(side<0?14.3f:12.5f),side<0?36:48,-side);
                MooringWarehouse(side*9.4f,side<0?31.8f:4.2f);
                HarborCrate(masonry,P(side*7.8f,0,45.3f),1.12f,side*12);
                HarborCrate(masonry,P(side*7.55f,0,53.4f),.88f,side*16);
                HarborCrate(masonry,P(side*7.93f,.94f,53.4f),.65f,side*8);
            }
            ClockTower(0,64.15f,1.1f);
            ClockTower(-13.6f,49,.62f);
            for(int i=0;i<3;i++)
            {
                Vector3 v=bells[i];
                masonry.Ring(brass,v+Vector3.up*.018f,1.24f,.065f,20);
                for(int j=0;j<=i;j++)masonry.Box(ivory,v.x+(j-i*.5f)*.26f,.024f,v.z-.98f,.09f,.04f,.32f);
            }
            ChartDesk(Inscription,false);
            for(int i=0;i<3;i++)for(int j=0;j<tollOrder[i]+1;j++)
                masonry.Box(brass,-1.13f+i*1.05f+j*.20f,.061f,-4.5f,.09f,.06f,.43f);
            masonry.Ring(brass,clockAt+Vector3.up*.026f,1.4f,.08f,24);
            masonry.Ring(brass,P(0,.025f,50),5.05f,.10f,40);
            for(int i=0;i<8;i++)masonry.Box(brass,P(Mathf.Sin(i*Mathf.PI/4)*4.91f,.04f,50+Mathf.Cos(i*Mathf.PI/4)*4.91f),P(.15f,.04f,.7f),Quaternion.Euler(0,i*45,0));
        }

        void HarborCrate(ShifterMasonry m,Vector3 p,float scale,float yaw)
        {
            var q=Quaternion.Euler(0,yaw,0);
            void Box(Material mat,Vector3 loc,Vector3 size) => m.Box(mat,p+q*(loc*scale),size*scale,q);
            Box(plank,P(0,.51f,0),P(1.13f,1.02f,1.12f));
            foreach(float side in new[]{-.40f,.40f})
            {
                Box(timber,P(side,.53f,0),P(.10f,1.08f,1.17f));
                Box(brass,P(side,.51f,-.586f),P(.084f,.15f,.02f));
            }
            m.Beam(copper,p+q*(P(-.54f,.1f,-.57f)*scale),p+q*(P(.54f,.90f,-.57f)*scale),.11f*scale,.07f*scale);
        }

        void HarborCrane(float x,float z,int side)
        {
            masonry.Column(ink,P(x,-2.2f,z),1.07f,.83f,2.55f);
            masonry.Column(brass,P(x,.24f,z),.91f,.91f,.20f,12);
            masonry.Box(timber,x,2.05f,z,.73f,3.78f,.65f);
            var tip=P(x-side*2.0f,4.2f,z+.4f);
            masonry.Beam(timber,P(x+side*.65f,3.9f,z),tip,.44f,.42f);
            masonry.Beam(copper,P(x,2.7f,z),tip,.19f,.17f);
            masonry.Beam(timber,tip,tip+Vector3.down*1.68f,.06f,.06f);
            OrbitalHoop(masonry,brass,tip+Vector3.down*1.82f,Quaternion.Euler(90,0,0),.23f,.07f,12);
            foreach(float y in new[]{1.0f,2.8f,3.8f})masonry.Box(oxide,x,y,z,.80f,.14f,.74f);
        }

        void HarborShip(float x,float z,int sign)
        {
            Vector3 V(float dx,float dy,float dz)=>P(x+dx,dy,z+dz*sign);
            var bow=V(0,-.26f,3.8f);var stern=V(0,-.12f,-3.1f);
            masonry.Box(timber,x,-.69f,z,2.46f,1.12f,4.5f);
            for(int side=-1;side<=1;side+=2)
            {
                var a=V(side*1.23f,-.16f,2.2f);var b=V(side*1.23f,-.16f,-2.2f);
                masonry.Beam(plank,b,a,.23f,.28f);masonry.Beam(plank,a,bow,.26f,.28f);masonry.Beam(plank,b,stern,.25f,.28f);
                masonry.Triangle(timber,a,bow,V(0,-1.58f,2.3f));masonry.Triangle(timber,bow,a,V(0,-1.58f,2.3f));
                masonry.Beam(brass,V(0,4.15f,.25f),a,.04f,.05f);
            }
            masonry.Column(plank,V(0,-.2f,.25f),.15f,.084f,5.0f);
            var mast=V(0,4.5f,.2f);var corner=V(.16f,.9f,2.7f);var heel=V(.38f,.62f,.22f);
            masonry.Triangle(cream,mast,heel,corner);masonry.Triangle(cream,mast,corner,heel);
            var mf=V(0,4.08f,.15f);var edge1=V(-.25f,1.05f,-2.25f);var edge2=V(.05f,.92f,-.2f);
            masonry.Triangle(rust,mf,edge1,edge2);masonry.Triangle(rust,mf,edge2,edge1);
            masonry.Beam(timber,corner,heel,.09f,.08f);
            masonry.Quad(jade,V(0,4.71f,.25f),V(0,4.36f,.25f),V(.86f,4.42f,-.75f),V(.93f,4.56f,-.71f));
        }

        void MooringWarehouse(float x,float z)
        {
            masonry.Box(foundation,x,.90f,z,3.15f,2.45f,3.5f);
            masonry.Box(cream,x,2.19f,z,3.24f,.22f,3.58f);
            foreach(int side in new[]{-1,1})
            {
                masonry.Box(rust,P(x+side*.83f,2.7f,z),P(1.92f,.22f,4f),Quaternion.Euler(0,0,-side*24));
                masonry.Box(timber,x+side*1.21f,1.18f,z-1.8f,.19f,1.91f,.16f);
                masonry.Box(ink,x+side*.72f,1.28f,z-1.77f,.69f,.78f,.12f);
                masonry.Box(gold,x+side*.72f,1.28f,z-1.85f,.10f,.76f,.06f);
            }
            masonry.Box(jade,P(x,1.92f,z-2.13f),P(3.35f,.15f,.91f),Quaternion.Euler(-14,0,0));
        }

        void ClockTower(float x,float z,float size)
        {
            Vector3 V(float a,float b,float c)=>P(x+a*size,b*size,z+c*size);
            void Box(Material mat,float y,float w,float h,float d)=>masonry.Box(mat,V(0,y,0),P(w,h,d)*size,Quaternion.identity);
            Box(foundation,2,3.7f,7.2f,3.3f);Box(plank,5.9f,3.18f,2.9f,2.88f);
            foreach(float h in new[]{.2f,2.5f,4.7f,7.3f})Box(brass,h,3.86f,.19f,3.52f);
            masonry.Column(jade,V(0,7.35f,0),2.57f,.16f,2.21f*size,4);
            var dialCenter=V(0,6.02f,-1.49f);var q=Quaternion.Euler(90,0,0);
            masonry.Box(ink,V(0,6.02f,-1.48f),P(2.56f,2.46f,.09f)*size,Quaternion.identity);
            OrbitalHoop(masonry,gold,dialCenter+Vector3.back*.056f,q,.99f*size,.117f*size,24);
            for(int i=0;i<12;i++)masonry.Beam(cream,OrbitPoint(dialCenter,q,.80f*size,i*30),OrbitPoint(dialCenter,q,.91f*size,i*30),.059f*size,.067f*size);
            masonry.Beam(cream,dialCenter,V(-.51f,6.55f,-1.58f),.11f*size,.08f*size);
            masonry.Beam(cream,dialCenter,V(.60f,6.27f,-1.58f),.1f*size,.08f*size);
        }

        void ChartDesk(Vector3 at,bool astronomical)
        {
            masonry.Column(astronomical?navy:timber,at,.82f,.64f,.48f,6);
            masonry.Box(brass,at+P(0,.52f,0),P(1.55f,.15f,.91f),Quaternion.Euler(-12,0,0));
            masonry.Box(cream,at+P(0,.606f,0),P(1.26f,.04f,.72f),Quaternion.Euler(-12,0,0));
        }

        void ObservatoryLandscape()
        {
            masonry.Box(navy,0,-3.0f,23,127,1.8f,150);
            void Floor(string n,float x0,float x1,float z0,float z1)
            {
                float x=(x1+x0)/2,z=(z1+z0)/2,w=x1-x0,d=z1-z0;
                AddCollider(collision,n,P(x,-.42f,z),P(w,.84f,d));
                masonry.Box(nightPaving,x,-.48f,z,w,1.0f,d);
                masonry.Box(copper,x,-.40f,z,w+.09f,.12f,d+.08f);
                for(int a=0;a<2;a++)masonry.Box(brass,a==0?x0+.12f:x1-.12f,.027f,z,.089f,.043f,d);
                for(float j=z0+2.3f;j<z1;j+=3.65f)
                    masonry.Box(foundation,x,.024f,j,w,.014f,.034f);
            }
            Floor("Equatorial bench",-9.1f,9.1f,-13.6f,11.3f);
            Floor("Broken meridian",-8.4f,8.4f,11.3f,17.5f);
            Floor("Apse of eclipses",-8.5f,8.5f,24,40.2f);
            Floor("The Crown dais",-9.5f,9.5f,40.2f,60);
            for(int side=-1;side<=1;side+=2)
            {
                for(int bay=0;bay<6;bay++)
                {
                    float z=-7+bay*11.1f;
                    StarPillar(side*8.65f,z,2.8f+bay%2*.48f);
                    if(bay<5)ObservatoryRib(side*10.5f,z,9.9f,3.35f);
                }
                for(int i=0;i<4;i++)StarPillar(side*(12+i%2*2),-9+i*17,5.5f+(i%3)*.8f);
                Orrery(P(side*8.3f,2.1f,45),1.23f);
            }
            // Brass points and silver joins form constellations in the narrow outer aisle.
            for(int side=-1;side<=1;side+=2)for(int i=0;i<5;i++)
            {
                float z=-8+i*13.5f;
                if(z>17 && z<25)continue;
                Vector3 a=P(side*6.17f,.055f,z),b=P(side*7.16f,.055f,z+.83f),c=P(side*6.71f,.055f,z+1.77f);
                masonry.Beam(copper,a,b,.057f,.025f);masonry.Beam(copper,b,c,.057f,.025f);
                foreach(var center in new[]{a,b,c})masonry.Column(ivoryMetal,center,.13f,.065f,.031f,5);
            }
            ChartDesk(Inscription,true);ChartDesk(EclipseChart,true);
            foreach(var p in mirrors)masonry.Ring(brass,p+Vector3.up*.041f,1.21f,.063f,24);
            foreach(var p in new[]{starLamp,starBowl})masonry.Ring(sky,p+Vector3.up*.052f,1.18f,.09f,24);
            for(int i=0;i<2;i++)
            {
                var p=DialAt(i);
                masonry.Ring(brass,p+Vector3.up*.038f,1.84f,.10f,32);
                for(int k=0;k<4;k++)masonry.Box(cream,p+Quaternion.Euler(0,90*k,0)*P(0,.061f,1.65f),P(.17f,.05f,.36f),Quaternion.Euler(0,90*k,0));
                masonry.Beam(gold,EclipseChart+P(i==0?-.66f:.66f,.627f,0),EclipseChart+P(i==0?-.25f:.25f,.63f,0),.05f,.08f);
            }
            for(int i=0;i<4;i++)masonry.Ring(i%2==0?brass:ivoryMetal,P(0,.047f,50),3.1f+i*.78f,i%2==0?.08f:.035f,60);
            for(int i=0;i<12;i++)
            {
                var c=P(0,.08f,50);
                masonry.Beam(gold,OrbitPoint(c,Quaternion.identity,4.61f,i*30),OrbitPoint(c,Quaternion.identity,5.44f,i*30),.10f,.075f);
            }
            Orrery(P(0,4.75f,64.3f),3.28f);
            for(int side=-1;side<=1;side+=2)
            {
                StarPillar(side*5.4f,65,5.9f);
                masonry.Beam(brass,P(side*5.4f,5.36f,65),P(side*2.7f,4.82f,64.3f),.21f,.23f);
                Dome(side*14,55+side*2.6f,3.65f);
            }
            Dome(0,76,5.25f);
        }

        void StarPillar(float x,float z,float h)
        {
            var p=P(x,-2.4f,z);
            masonry.Column(navy,p,1.03f,.82f,h+2.4f,8);
            for(int i=0;i<3;i++)
            {
                float y=i==0?.12f:i==1?h-.48f:h-.06f;
                masonry.Column(i==1?ivoryMetal:brass,P(x,y,z),.91f,.87f,.14f,8);
            }
            masonry.Column(jade,P(x,h,z),.62f,.31f,.42f,8);
            masonry.Column(sky,P(x,h+.40f,z),.32f,0,.67f,6);
        }
        void ObservatoryRib(float x,float z,float span,float h)
        {
            for(int i=0;i<10;i++)
            {
                float a=i*Mathf.PI/10,b=(i+1)*Mathf.PI/10;
                Vector3 Arc(float t)=>P(x,h+Mathf.Sin(t)*2.8f,z+span*(1-Mathf.Cos(t))*.5f);
                masonry.Beam(i%3==1?brass:foundation,Arc(a),Arc(b),.56f,.47f);
            }
            masonry.Box(foundation,x,h*.38f,z,.89f,h*1.26f,.81f);
            masonry.Box(foundation,x,h*.38f,z+span,.89f,h*1.26f,.81f);
        }
        void Orrery(Vector3 c,float r)
        {
            masonry.Column(navy,P(c.x,-1.67f,c.z),r*.48f,r*.34f,c.y+1.6f,8);
            OrbitalHoop(masonry,brass,c,Quaternion.Euler(62,-20,8),r,.115f*r,32);
            OrbitalHoop(masonry,ivoryMetal,c,Quaternion.Euler(29,56,81),r*.85f,.067f*r,30);
            OrbitalHoop(masonry,jade,c,Quaternion.Euler(80,63,29),r*.65f,.064f*r,30);
            masonry.Column(sky,c-Vector3.up*(r*.28f),r*.31f,r*.29f,r*.52f,12);
            masonry.Column(gold,c+Vector3.up*(r*.23f),r*.28f,.02f,r*.18f,12);
        }
        void Dome(float x,float z,float r)
        {
            masonry.Column(foundation,P(x,-2,z),r,r,.97f*r+2,12);
            masonry.Column(brass,P(x,r,z),r*1.08f,r*1.08f,.24f,12);
            for(int i=0;i<6;i++)
            {
                float a=i*Mathf.PI/12,b=(i+1)*Mathf.PI/12;
                masonry.Column(i==4?brass:jade,P(x,r+.24f+r*Mathf.Sin(a),z),r*Mathf.Cos(a),r*Mathf.Cos(b),r*(Mathf.Sin(b)-Mathf.Sin(a)),12);
            }
            masonry.Column(gold,P(x,r*2+.22f,z),.20f,0,.95f,6);
        }

        void MakeSequelInstruments()
        {
            var m=new ShifterMasonry();
            for(int i=0;i<3;i++)
            {
                var p=Port?bells[i]:mirrors[i];
                var anchored=Node(Port?"Bell frame "+(i+1):"Optical pivot "+(i+1),actions);
                anchored.localPosition=p;
                m.Column(Port?timber:foundation,Vector3.zero,Port?.70f:.61f,.53f,.24f,8);
                if(Port)
                {
                    for(int k=-1;k<=1;k+=2)m.Box(timber,k*.58f,.99f,0,.16f,1.68f,.21f);
                    m.Box(copper,0,1.88f,0,1.53f,.21f,.31f);
                }
                else m.Column(copper,P(0,.24f,0),.32f,.22f,.58f,10);
                m.Bake(anchored,owned);
                var rotor=instruments[i]=Node(Port?"Swinging bell":"Silvered elliptical mirror",anchored);
                rotor.localPosition=Vector3.up*(Port?1.74f:1.02f);
                if(Port)
                {
                    BellMesh(m,.51f+i*.085f);
                    var lit=litKeys[i]=Node("Answering note "+(i+1),actions);
                    lit.localPosition=Inscription+P((i-1)*.51f,.71f,0);
                    m.Bake(rotor,owned);
                    m.Column(ember,Vector3.zero,.15f,0,.36f,6);m.Bake(lit,owned);
                }
                else
                {
                    m.Box(gold,0,0,0,1.3f,1.5f,.17f);
                    m.Box(sky,0,0,-.097f,1.05f,1.25f,.032f);
                    m.Box(sky,0,0,.097f,1.05f,1.25f,.032f);
                    m.Beam(cream,P(-.40f,-.37f,-.11f),P(.39f,.40f,-.11f),.046f,.026f);
                    m.Bake(rotor,owned);
                }
            }
            if(Port)
            {
                var baseClock=Node("Tidal escapement housing",actions);baseClock.localPosition=clockAt;
                m.Box(timber,0,1.04f,.25f,2.25f,2.04f,.57f);m.Box(jade,0,1.05f,-.065f,2.04f,1.80f,.07f);
                OrbitalHoop(m,gold,P(0,1.09f,-.143f),Quaternion.Euler(90,0,0),.79f,.09f,24);
                foreach(int i in new[]{-2,-1,0,1,2})
                {
                    var pos=P(Mathf.Sin(i*.55f)*.66f,1.09f+Mathf.Cos(i*.55f)*.66f,-.15f);
                    m.Box(i==0?sky:brass,pos,P(i==0?.17f:.09f,.19f,.09f),Quaternion.Euler(0,0,-i*31.5f));
                }
                m.Bake(baseClock,owned);
                escapement=Node("Escapement needle",baseClock);escapement.localPosition=P(0,1.09f,-.22f);
                m.Beam(cream,Vector3.zero,P(0,.70f,0),.105f,.10f);m.Bake(escapement,owned);
                var control=Node("Suspended crane counterweight",actions);control.localPosition=BridgeControl+Vector3.left*1.15f;
                m.Column(ink,Vector3.zero,.64f,.60f,.23f,8);
                m.Box(oxide,0,.85f,0,.82f,.94f,.83f);m.Box(brass,0,.90f,0,.89f,.13f,.90f);
                m.Beam(timber,P(0,1.34f,0),P(0,2.59f,0),.064f,.065f);
                m.Beam(timber,P(-.68f,2.55f,0),P(.97f,2.55f,0),.23f,.22f);
                m.Box(timber,.89f,1.24f,0,.21f,2.57f,.22f);m.Bake(control,owned);
            }
            else
            {
                var lamp=Node("Sun lens",actions);lamp.localPosition=starLamp;
                m.Column(brass,Vector3.zero,.52f,.34f,.87f);m.Column(ember,P(0,.82f,0),.39f,.03f,.67f,6);m.Bake(lamp,owned);
                var bowl=Node("Moon receiver",actions);bowl.localPosition=starBowl;
                m.Column(copper,Vector3.zero,.57f,.36f,.67f);m.Column(ivoryMetal,P(0,.67f,0),.34f,.58f,.4f);m.Bake(bowl,owned);
                prismBeamEnd=Node("Illuminated Moon",bowl);
                m.Column(sky,P(0,.97f,0),.35f,0,.62f,8);m.Bake(prismBeamEnd,owned);
                reflected=ShifterCombat.NewLine("Reflected sun ray",actions,.10f,new Color(1,.84f,.36f));
                for(int i=0;i<2;i++)
                {
                    var baseDial=Node(i==0?"Sunrise dial":"Sunset dial",actions);baseDial.localPosition=DialAt(i);
                    m.Column(foundation,Vector3.zero,1.33f,1.22f,.49f,16);
                    m.Column(brass,P(0,.49f,0),1.23f,1.17f,.10f,16);m.Bake(baseDial,owned);
                    eclipseHands[i]=Node("Equatorial pointer",baseDial);eclipseHands[i].localPosition=Vector3.up*.65f;
                    m.Beam(i==0?cream:sky,P(0,0,-.07f),P(0,0,.98f),.17f,.12f);
                    m.Triangle(i==0?cream:sky,P(-.24f,.08f,.81f),P(0,.08f,1.22f),P(.24f,.08f,.81f));m.Bake(eclipseHands[i],owned);
                }
                var roots=Node("Stranded sky-vine",actions);roots.localPosition=BridgeControl;
                for(int i=0;i<5;i++)m.Beam(leafLight,P((i-2)*.28f,0,.25f),P((i-2)*.36f,.6f+(i%2)*.22f,.55f),.12f,.12f);
                m.Bake(roots,owned);
            }
            crossing=Node(Port?"Hinged gangway":"Living meridian crossing",actions);
            crossing.localPosition=P(SpanX,-.015f,17.32f);
            float width=Port?3.8f:3.15f;
            for(int i=0;i<13;i++)m.Box(Port?(i%3==0?copper:plank):(i%3==0?leafLight:leaf),0,-.06f,(i+.5f)*.53f,width,.135f,.51f);
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*(width*.5f-.16f);
                m.Beam(Port?timber:leaf,P(x,-.13f,-.02f),P(x+.04f,-.12f,6.96f),.24f,.30f);
                for(int i=0;i<3;i++)
                {
                    float z=.83f+i*2.5f;
                    m.Beam(Port?brass:leafLight,P(x,0,z),P(x,.42f,z+.11f),.11f,.13f);
                }
            }
            m.Bake(crossing,owned);
            crossingFloor=AddCollider(crossing,"Crossing deck",P(0,-.13f,3.44f),P(width,.25f,6.95f));
            finalRelic=Node(Port?"Homecoming bell":"The Black Crown",actions);
            finalRelic.localPosition=ChapterExit+Vector3.up*2.25f;
            if(Port)BellMesh(m,1.09f);
            else
            {
                m.Column(gold,P(0,-.76f,0),.60f,.73f,.25f,10);
                for(int i=0;i<5;i++)
                {
                    var p=OrbitPoint(P(0,-.52f,0),Quaternion.identity,.60f,i*72);
                    m.Column(navy,p,.23f,.04f,.58f,4);m.Column(sky,p+Vector3.up*.54f,.10f,0,.18f,4);
                }
            }
            m.Bake(finalRelic,owned);
        }

        void BellMesh(ShifterMasonry m,float r)
        {
            m.Column(brass,P(0,-.98f*r,0),r*.69f,r*.45f,r*.36f,14);
            m.Column(gold,P(0,-1.05f*r,0),r*.72f,r*.69f,r*.09f,14);
            m.Column(brass,P(0,-.64f*r,0),r*.45f,r*.34f,r*.38f,14);
            m.Column(copper,P(0,-.27f*r,0),r*.35f,r*.12f,r*.22f,14);
            m.Column(timber,P(0,-1.26f*r,0),r*.15f,r*.11f,r*.25f,8);
            m.Column(gold,P(0,-.08f*r,0),r*.14f,r*.10f,r*.12f,8);
        }
    }
}
