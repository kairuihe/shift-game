using UnityEngine;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        Material stoneA,stoneB,stoneC,foundation,cut,edge,brass,gold,ember,water,foam,deep,
            copper,leaf,leafLight,ink,oxide,banner,ivory,distant,window,eddy,quay;
        ShifterMasonry masonry;
        Transform shell, collision;
        Material Colour(string label,string html,float glow=0,float metal=0)
        {
            ColorUtility.TryParseHtmlString("#"+html,out Color tint);
            var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat=new Material(shader){name=label,color=tint};
            if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",tint);
            if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",metal);
            if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",metal>.05f?.42f:.16f);
            if(glow>0 && mat.HasProperty("_EmissionColor"))
            { mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",tint*glow); }
            WorkshopSurface.Apply(mat);
            owned.Add(mat);return mat;
        }
        void Palette()
        {
            if(stoneA)return;
            stoneA=Colour("Paving · blue shale","536366");stoneB=Colour("Paving · weathered limestone","647376");
            stoneC=Colour("Paving · ash","59686C");foundation=Colour("Masonry · cut basalt","293B41");
            cut=Colour("Edges · bluestone","758685");edge=Colour("Capstones · damp limestone","97A29A");
            brass=Colour("Brass · aged","A97839",0,.25f);gold=Colour("Brass · burnished","E8AF55",.15f,.28f);
            ember=Colour("Signal · amber","FFAC41",1.2f);water=Colour("Water · deep jade","205866",.13f,.16f);
            foam=Colour("Water · glint","68BFC0",.33f,.2f);deep=Colour("Water · current","397B80",.08f,.2f);
            copper=Colour("Iron · umber","695144",0,.2f);leaf=Colour("Vine · ivy","39705B");
            leafLight=Colour("Vine · unfurling","8FB55E",.16f);ink=Colour("Iron · midnight","28373B");
            oxide=Colour("Copper · verdigris","397977",0,.18f);banner=Colour("Cloth · madder","984F3E");
            ivory=Colour("Inlay · pale chalk","D6CBA4");distant=Colour("Silhouette · citadel","364B50");
            window=Colour("Window · sundown","E39954",.5f);
            eddy=Colour("Water · shaded eddies","286371",.1f,.16f);
            quay=Colour("Masonry · tidal stone","486368");
        }
        static Transform Node(string n,Transform parent)
        {
            var t=new GameObject(n).transform;t.SetParent(parent,false);return t;
        }
        static BoxCollider AddCollider(Transform parent,string n,Vector3 centre,Vector3 size)
        {
            var t=Node(n,parent);t.localPosition=centre;
            var box=t.gameObject.AddComponent<BoxCollider>();box.size=size;return box;
        }
        GameObject Model(string asset,Transform parent,Vector3 at,Vector3 euler,float scale,Vector3? stretch=null)
        {
            // Keep the FBX's Blender-to-Unity coordinate conversion on the imported root.
            // Only the anchor is positioned, animated or stretched in workshop coordinates.
            var anchor=Node(asset+" placement",parent);
            anchor.localPosition=at;
            anchor.localRotation=Quaternion.Euler(euler);
            anchor.localScale=(stretch ?? Vector3.one)*scale;
            ShifterAssets.Model(asset,anchor);
            return anchor.gameObject;
        }
        public void BuildArchitecture()
        {
            if(transform.Find("Workshop Architecture"))return;
            Palette();
            shell=Node("Workshop Architecture",transform);collision=Node("Walkable surfaces and masonry",shell);
            masonry=new ShifterMasonry();
            // Workshop islands run from the apprenticeship seal to the northern service gantry.
            Platform("Entry landing",-4.1f,4.1f,-16.8f,-10.35f,0);
            Platform("Repair floor",-8.2f,8.2f,-8.95f,4,0);
            Platform("North bank",-8.2f,8.2f,8,20.6f,0);
            Platform("Upper aqueduct",4.12f,7.3f,3.8f,13.45f,Deck);
            Stairs(); Canal(); HarbourBasin(); Foyer(); WatchGallery(); ServiceBay(); Gate(); BuildTrainingArchitecture(); Surroundings();
            masonry.Bake(Node("Stonework, metalwork and inlays",shell),owned);
            masonry=null;
        }
        void Platform(string name,float xmin,float xmax,float zmin,float zmax,float top)
        {
            float w=xmax-xmin,d=zmax-zmin,cx=(xmax+xmin)/2,cz=(zmax+zmin)/2;
            masonry.Box(foundation,cx,top-.61f,cz,w,1.05f,d);
            masonry.Box(cut,cx,top-.18f,cz,w+.05f,.14f,d+.045f);
            AddCollider(collision,name,new Vector3(cx,top-.55f,cz),new Vector3(w,1.1f,d));
            int rows=Mathf.CeilToInt(d/1.47f);float row=d/rows;
            for(int z=0;z<rows;z++)
            {
                float x=xmin;
                for(int k=0;x<xmax-.001f;k++)
                {
                    float proposed=(k==0 && (z%2==1))?1.16f:2.32f;
                    float len=Mathf.Min(proposed,xmax-x);
                    int shade=(z*13+k*7+z*k)%13;
                    masonry.Box(shade<4?stoneB:shade<7?stoneC:stoneA,x+len*.5f,top-.058f,zmin+(z+.5f)*row,
                        Mathf.Max(.02f,len-.035f),.115f,row-.034f);
                    x+=len;
                }
            }
        }
        void Stairs()
        {
            const float z0=13.45f,z1=18.75f,width=3.17f,cx=5.71f,run=z1-z0;
            const int count=16;
            for(int i=0;i<count;i++)
            {
                float h=Deck*(count-i-.46f)/count;
                masonry.Box(i%3==0?stoneB:stoneC,cx,h*.5f,z0+(i+.5f)*run/count,width,h,run/count+.002f);
                masonry.Box(edge,cx,h-.03f,z0+(i+1f)*run/count-.018f,width,.063f,.034f);
                if (h>.34f)
                    AddCollider(collision,"Stair foundation",new Vector3(cx,(h-.27f)*.5f,z0+(i+.5f)*run/count),
                        new Vector3(width,h-.27f,run/count));
            }
            var slope=AddCollider(collision,"North stair incline",new Vector3(cx,Deck*.5f-.09f,(z0+z1)*.5f),
                new Vector3(width,.16f,Mathf.Sqrt(run*run+Deck*Deck)+.07f));
            slope.transform.localRotation=Quaternion.Euler(Mathf.Atan2(Deck,run)*Mathf.Rad2Deg,0,0);
        }
        void Canal()
        {
            for(int i=0;i<105;i++)
            {
                float x=Mathf.Repeat(i*3.849f,45f)-22.5f;
                float z=4.16f+Mathf.Repeat(i*.71391f,3.64f);
                masonry.Box(i%6==0?foam:deep,new Vector3(x,-1.445f+(i%3)*.0018f,z),
                    new Vector3(.24f+Mathf.Repeat(i*.41f,1.26f),.01f,.018f+(i%3)*.01f),Quaternion.Euler(0,(i%5)-2,0));
            }
            for(int i=0;i<18;i++)
                masonry.Box(i%5==0?foam:deep,-8+i*.95f,-1.44f,-9.7f+Mathf.Sin(i*2.68f)*.48f,.48f,.014f,.03f);
            foreach(float lip in new[]{3.84f,8.16f})
            {
                for(int i=0;i<12;i++)
                {
                    float x=-7.7f+i*1.4f;
                    masonry.Box(cut,x,-.015f,lip,1.36f,.09f,.28f);
                    if((i%2)==0)masonry.Box(brass,x,.034f,lip,.42f,.012f,.19f);
                }
            }
            foreach(float x in new[]{StoneAt.x-1.51f,StoneAt.x+1.51f})
            {
                masonry.Box(brass,x,.025f,1.64f,.17f,.07f,4.68f);
                masonry.Box(gold,x,.036f,8.68f,.17f,.075f,1.28f);
                masonry.Box(ink,x,-.97f,6,.19f,.21f,4.03f);
                for(int i=0;i<5;i++)
                    masonry.Box(copper,x,.069f,-.28f+i*.86f,.29f,.035f,.1f);
            }
            for(int i=0;i<3;i++)
                Chevron(StoneAt.x,.022f,-.01f-i*.44f,.5f,brass);
            for(int i=0;i<2;i++)
                Chevron(StoneAt.x,.024f,8.52f+i*.45f,.5f,gold);
        }
        void HarbourBasin()
        {
            // The entire yard sits in a stone-lined receiving basin. The apron and galleries
            // continue below pavement level so the broken canal reads as water between buildings.
            masonry.Box(water,0,-1.63f,42,145,.32f,202);
            var random=new System.Random(1708);
            for(int i=0;i<360;i++)
            {
                float x=(float)random.NextDouble()*58f-29f;
                float z=(float)random.NextDouble()*57f-24f;
                float length=.50f+(float)random.NextDouble()*2.45f;
                float width=.035f+(float)random.NextDouble()*.12f;
                Material tint=i%17==0?foam:i%5==0?deep:eddy;
                float y=tint==foam?-1.436f:tint==deep?-1.444f:-1.458f;
                var a=new Vector3(x,y,z);
                var b=a+new Vector3(length*.37f,0,width);
                var c=a+new Vector3(length,0,width*.7f);
                var d=a+new Vector3(length*.42f,0,width*.21f);
                masonry.Quad(tint,a,b,c,d);
            }
            // Tall piers, visible coping seams and arched culverts beneath the three main decks.
            BasinFooting(-4.1f,4.1f,-16.8f,-10.35f);
            BasinFooting(-8.2f,8.2f,-8.95f,4);
            BasinFooting(-8.2f,8.2f,8,20.6f);
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*11.7f;
                masonry.Box(quay,x,-1.12f,.9f,1.13f,1.97f,44.0f);
                for(int j=0;j<18;j++)
                {
                    float z=-19.95f+j*2.45f;
                    masonry.Box(j%3==0?cut:stoneC,x,-.10f,z,1.26f,.23f,2.40f);
                    if(j%3!=0)continue;
                    masonry.Box(foundation,x,-.21f,z,1.55f,1.48f,.80f);
                    masonry.Box(edge,x,.47f,z,1.62f,.17f,.87f);
                    masonry.Box(brass,x,.07f,z,1.58f,.10f,.83f);
                    if(j%6==0)
                    {
                        masonry.Column(copper,new Vector3(x,.55f,z),.23f,.20f,.50f,8);
                        masonry.Column(brass,new Vector3(x,1.03f,z),.28f,.22f,.13f,8);
                    }
                }
            }
            // Timber-and-iron piles with tide rings frame the first leap.
            foreach(float x in new[]{-5.24f,5.28f})
            foreach(float z in new[]{-14.8f,-12.05f})
            {
                var p=new Vector3(x,-2.15f,z);
                masonry.Column(copper,p,.16f,.14f,1.82f,8);
                masonry.Column(brass,p+Vector3.up*1.6f,.18f,.18f,.09f,8);
                masonry.Column(foundation,p+Vector3.up*1.75f,.19f,.16f,.10f,8);
                masonry.Ring(deep,new Vector3(x,-1.443f,z),.40f,.027f,14);
            }
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*5.26f;
                masonry.Beam(ink,new Vector3(x,-.46f,-14.80f),new Vector3(x,-.76f,-13.40f),.055f,.055f);
                masonry.Beam(ink,new Vector3(x,-.76f,-13.40f),new Vector3(x,-.46f,-12.05f),.055f,.055f);
            }
        }
        void BasinFooting(float xmin,float xmax,float zmin,float zmax)
        {
            float cx=(xmin+xmax)*.5f,cz=(zmin+zmax)*.5f;
            float width=xmax-xmin,depth=zmax-zmin;
            masonry.Box(quay,cx,-1.48f,cz,width-.32f,1.16f,depth-.30f);
            masonry.Box(foundation,cx,-1.21f,cz,width-.18f,.12f,depth-.16f);
            int count=Mathf.CeilToInt(width/3.2f);
            for(int i=0;i<count;i++)
            {
                float x=xmin+(i+.5f)*width/count;
                foreach(float z in new[]{zmin+.05f,zmax-.05f})
                {
                    float sign=z<cz?-1:1;
                    masonry.Box(cut,x,-1.24f,z,.46f,.64f,.31f);
                    masonry.Box(brass,x,-.98f,z,.50f,.065f,.34f);
                    // Each outlet is inset in the facade rather than projected over the floor.
                    float slot=x+.5f*(width/count);
                    if(slot>=xmax-.3f)continue;
                    masonry.Box(ink,slot,-1.21f,z+sign*.072f,.75f,.33f,.09f);
                    for(int k=-1;k<=1;k++)
                        masonry.Box(oxide,slot+k*.20f,-1.19f,z+sign*.138f,.05f,.33f,.04f);
                    masonry.Box(edge,slot,-1.00f,z+sign*.108f,.93f,.10f,.14f);
                }
            }
        }
        void Chevron(float x,float y,float z,float width,Material colour)
        {
            masonry.Beam(colour,new Vector3(x-width*.5f,y,z),new Vector3(x,y,z+.18f),.09f,.015f);
            masonry.Beam(colour,new Vector3(x,y,z+.18f),new Vector3(x+width*.5f,y,z),.09f,.015f);
        }
        void Foyer()
        {
            for(int i=0;i<3;i++)Chevron(0,.022f,-12.03f+i*.49f,.75f,i==2?gold:brass);
            masonry.Ring(brass,SealAt+Vector3.up*.019f,1.04f,.10f,20);
            masonry.Ring(gold,SealAt+Vector3.up*.021f,.78f,.025f,20);
            for(int i=0;i<5;i++)
            {
                float angle=i*2*Mathf.PI/5;
                var ray=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle));
                masonry.Beam(ivory,SealAt+ray*.80f+Vector3.up*.031f,SealAt+ray*1.15f+Vector3.up*.031f,.085f,.025f);
            }
            for(int i=0;i<2;i++)
            {
                float sign=i==0?-1:1;
                Pier(sign*3.71f,-14.25f,1.56f);
                Beacon(sign*3.57f,-10.98f,.75f);
                Pier(sign*7.5f,-7.68f,i==0?3.65f:1.7f);
                for(int j=0;j<3;j++)
                {
                    float z=-6.1f+j*3.65f;
                    Parapet(sign*7.92f,z,.43f,2.55f,.66f);
                }
                Pennant(sign*7.5f,-7.68f,1.3f,sign<0?banner:oxide);
            }
            // Scattered stone chippings stay against the broken landing edge.
            for(int i=0;i<13;i++)
            {
                float side=i%2==0?-1:1;
                masonry.Box(i%3==0?edge:cut,new Vector3(side*(2.9f+Mathf.Sin(i*4.1f)*.48f),.055f,-8.67f+(i%4)*.15f),
                    new Vector3(.11f+(i%4)*.055f,.105f,.19f),Quaternion.Euler(0,i*39,5));
            }
        }
        void Beacon(float x,float z,float scale,float y=0)
        { Model("Beacon",shell,new Vector3(x,y,z),Vector3.zero,scale); }
        void Pier(float x,float z,float h,float baseY=0)
        {
            Vector3 point=new Vector3(x,baseY,z);
            masonry.Column(foundation,point,.51f,.52f,.15f);
            masonry.Column(cut,point+Vector3.up*.15f,.48f,.37f,.22f);
            masonry.Column(stoneC,point+Vector3.up*.37f,.36f,.32f,h-.53f);
            masonry.Column(brass,point+Vector3.up*(h-.35f),.357f,.36f,.072f);
            masonry.Column(edge,point+Vector3.up*(h-.16f),.34f,.465f,.16f);
            masonry.Column(cut,point+Vector3.up*h,.47f,.47f,.13f);
            AddCollider(collision,"Stone pier",point+Vector3.up*((h+.13f)*.5f),new Vector3(.7f,h+.13f,.7f));
        }
        void Pennant(float x,float z,float y,Material cloth)
        {
            var p = new Vector3(x,y,z-.42f);
            masonry.Quad(cloth,p+new Vector3(-.28f,0,0),p+new Vector3(-.28f,.91f,0),p+new Vector3(.28f,.91f,0),p+new Vector3(.28f,0,0));
            masonry.Triangle(cloth,p+new Vector3(-.28f,0,0),p+new Vector3(.28f,0,0),p+new Vector3(0,-.30f,0));
            masonry.Box(brass,x,y+.92f,z-.40f,.72f,.07f,.07f);
            masonry.Box(ivory,x,y+.48f,z-.438f,.19f,.19f,.015f);
        }
        void Parapet(float x,float z,float w,float d,float h,float y=0)
        {
            masonry.Box(foundation,x,y+h*.47f,z,w,h*.94f,d);
            masonry.Box(cut,x,y+h-.025f,z,w+.09f,.13f,d+.07f);
            AddCollider(collision,"Parapet",new Vector3(x,y+h*.5f,z),new Vector3(w,h,d));
        }
        void WatchGallery()
        {
            foreach(float z in new[]{4.7f,7.85f,11.85f})
            {
                foreach(float x in new[]{4.38f,7.06f})
                {
                    float floor=Deck-.99f;
                    masonry.Column(foundation,new Vector3(x,-1.47f,z),.35f,.265f,floor+1.47f);
                    masonry.Column(brass,new Vector3(x,floor-.18f,z),.33f,.32f,.15f);
                }
                Parapet(7.11f,z+.02f,.28f,1.53f,.55f,Deck);
            }
            Pier(7.00f,12.73f,1.30f,Deck); Beacon(4.55f,12.54f,.73f,Deck);
            for(int i=0;i<5;i++)
            {
                float x=RootAt.x+Mathf.Cos(i*1.76f)*.56f;
                var a=new Vector3(x,.02f,RootAt.z-.2f-i*.12f);
                var b=a+new Vector3(Mathf.Sin(i)*.22f,.18f+(i%3)*.11f,.24f);
                masonry.Beam(leaf,a,b,.11f,.08f);masonry.Column(leafLight,b,.16f,.006f,.35f,4);
            }
            masonry.Ring(leafLight,new Vector3(RootAt.x,.024f,RootAt.z-.4f),.76f,.052f,10);
            for(int i=0;i<3;i++)
                masonry.Box(oxide,5.71f,Deck+.019f,4.23f+i*.37f,.84f,.021f,.092f);
        }
        void ServiceBay()
        {
            // A nonessential repair niche lets the player try sight, freezing and shadow passage safely.
            foreach(float x in new[]{-7.36f,-3.99f})
                Parapet(x,1.02f,.35f,3.35f,2.76f);
            Parapet(-5.675f,2.61f,3.65f,.4f,2.82f);
            masonry.Box(ink,-5.65f,1.42f,2.34f,2.48f,2.21f,.13f);
            masonry.Box(oxide,-5.65f,2.75f,-.60f,3.71f,.21f,.42f);
            for(int i=0;i<3;i++)
                masonry.Box(brass,-5.65f+(i-1)*.61f,2.76f,-.83f,.28f,.11f,.035f);
        }
        void Gate()
        {
            Model("ForgeArch",shell,new Vector3(0,0,18.6f),new Vector3(0,180,0),1);
            foreach(float sign in new[]{-1f,1f})
            {
                AddCollider(collision,"Gate pilaster",new Vector3(sign*1.97f,1.64f,18.65f),new Vector3(.59f,3.28f,.93f));
                Beacon(sign*2.71f,17.27f,1.02f);
                Pier(sign*3.54f,19.58f,2.27f);
                Pennant(sign*3.54f,19.58f,.92f,banner);
                Parapet(sign*5.79f,20.12f,3.28f,.49f,1.18f);
            }
            for(int i=0;i<4;i++)
            {
                masonry.Box(i%2==0?brass:gold,0,.033f,16.77f+i*.44f,1.65f+i*.23f,.055f,.075f);
            }
            foreach(float z in new[]{9.05f,13.26f,16.96f})
                Parapet(-7.85f,z,.41f,2.08f,.76f);
        }
        void Surroundings()
        {
            for(int i=0;i<10;i++)
            {
                float x=-32+i*7.4f,z=120+(i%3)*3.8f,h=3.8f+(i*7%9)*.49f,baseY=-3.9f;
                masonry.Box(distant,x,baseY+h*.43f,z,4.45f,h*.86f,4.6f);
                masonry.Box(foundation,x,baseY+h*.86f,z,4.7f,.25f,4.75f);
                masonry.Column(distant,new Vector3(x,baseY+h*.88f,z),1.88f,1.45f,h*.4f,8);
                masonry.Column(oxide,new Vector3(x,baseY+h*1.28f,z),1.82f,.08f,h*.30f,8);
                for(int j=-1;j<=1;j++)masonry.Box(window,x+j*.9f,baseY+h*.61f,z-2.31f,.21f,.62f,.028f);
            }
            for(int i=0;i<5;i++)
            {
                float z=-12+i*7;
                foreach(float sign in new[]{-1f,1f})
                {
                    float x=sign*(14.8f+(i%2)*3.2f);
                    float h=3.7f+(i*3%7)*.6f;
                    masonry.Column(distant,new Vector3(x,-6.2f,z),2.4f,1.6f,h,7);
                    masonry.Column(foundation,new Vector3(x,-6.2f+h,z),1.1f,.88f,2.65f,8);
                    masonry.Column(oxide,new Vector3(x,-3.55f+h,z),1.12f,.03f,1.68f,8);
                }
            }
        }
        void BuildBarrier()
        {
            var group=Node("Shadow grille · Trace",actions);
            group.localPosition=new Vector3(-5.675f,0,-.60f);
            barrier=AddCollider(group,"Phase grate",new Vector3(0,1.35f,0),new Vector3(3.08f,2.70f,.21f));
            var art=new ShifterMasonry();
            for(int i=-4;i<=4;i++)
            {
                float x=i*.327f;
                art.Box(oxide,x,1.31f,0,.074f,2.62f,.105f);
                art.Box(foam,x,1.41f,-.065f,.083f,.23f,.028f);
            }
            art.Box(brass,0,.25f,0,3.2f,.12f,.18f);art.Box(oxide,0,2.44f,0,3.2f,.115f,.16f);
            art.Bake(group,owned);
        }
        void BuildGlyphs()
        {
            glyphs=Node("Lantern-revealed maintenance marks",actions).gameObject;
            var a=new ShifterMasonry();
            for(int i=0;i<5;i++)
            {
                float angle=i*Mathf.PI*2/5;
                Vector3 ray=new Vector3(Mathf.Sin(angle),0,Mathf.Cos(angle)),side=new Vector3(-ray.z,0,ray.x);
                var pt=ray*.62f;
                a.Triangle(ember,pt,pt-ray*.31f-side*.11f,pt-ray*.31f+side*.11f);
            }
            a.Ring(ember,Vector3.zero,.7f,.035f,15);a.Bake(glyphs.transform,owned);
            glyphs.transform.localPosition=new Vector3(-5.65f,.035f,.72f);
            glyphs.SetActive(false);
        }
        void BuildLadder()
        {
            vines=Node("Living service ladder",actions).gameObject;
            vines.transform.localPosition=new Vector3(RootAt.x,0,3.48f);
            var a=new ShifterMasonry();
            for(int s=-1;s<=1;s+=2)
            for(int i=0;i<10;i++)
            {
                float y=i*.283f,y2=(i+1)*.283f;
                Vector3 side = new Vector3(s*.53f+Mathf.Sin(i*1.6f)*.05f,y,.07f+Mathf.Sin(i)*.045f);
                Vector3 next = new Vector3(s*.53f+Mathf.Sin((i+1)*1.6f)*.05f,y2,.07f+Mathf.Sin(i+1)*.045f);
                a.Beam(leaf,side,next,.13f,.14f);
                if(i%3==0)a.Column(leafLight,side+new Vector3(s*.12f,0,-.03f),.11f,0,.25f,4);
            }
            for(int i=0;i<7;i++)
            {
                float y=.25f+i*.364f;
                a.Beam(i%2==0?copper:brass,new Vector3(-.56f,y,.045f),new Vector3(.56f,y+.045f,.045f),.13f,.15f);
            }
            a.Bake(vines.transform,owned);vines.SetActive(false);
        }
    }
}
