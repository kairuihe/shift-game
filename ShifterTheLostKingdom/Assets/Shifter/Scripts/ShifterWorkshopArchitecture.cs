using UnityEngine;

namespace ShifterGame
{
    public sealed partial class ShifterLevel
    {
        Material stoneA,stoneB,stoneC,foundation,cut,edge,brass,gold,ember,water,foam,deep,
            copper,leaf,leafLight,ink,oxide,banner,ivory,distant,window,eddy,quay,joint;
        ShifterMasonry masonry;
        Transform shell, collision;
        Material Colour(string label,string html,float glow=0,float metal=0)
        {
            ColorUtility.TryParseHtmlString("#"+html,out Color tint);
            var shader=Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat=new Material(shader){name=label};
            WorkshopSurface.Apply(mat);
            if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",tint);
            if(mat.HasProperty("_Metallic"))mat.SetFloat("_Metallic",metal);
            if(mat.HasProperty("_Smoothness"))mat.SetFloat("_Smoothness",metal>.05f?.42f:.16f);
            if(glow>0 && mat.HasProperty("_EmissionColor"))
            { mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",tint*glow); }
            owned.Add(mat);return mat;
        }
        void Palette()
        {
            if(stoneA)return;
            stoneA=Colour("Paving · blue shale","D9C59E");stoneB=Colour("Paving · weathered limestone","E1CFAB");
            stoneC=Colour("Paving · ash","D2BF9C");foundation=Colour("Masonry · cut basalt","627178");
            cut=Colour("Edges · bluestone","B6AC96");edge=Colour("Capstones · damp limestone","EFDCB1");
            brass=Colour("Brass · aged","B48448",0,.25f);gold=Colour("Brass · burnished","E9AF54",.15f,.28f);
            ember=Colour("Signal · amber","FFB949",1.2f);water=Colour("Water · deep jade","4F9D9C",.13f,.16f);
            foam=Colour("Water · glint","BBDACC",.33f,.2f);deep=Colour("Water · current","78ADB0",.08f,.2f);
            copper=Colour("Iron · umber","9B654D",0,.2f);leaf=Colour("Vine · ivy","557751");
            leafLight=Colour("Vine · unfurling","ACC466",.16f);ink=Colour("Iron · midnight","384450");
            oxide=Colour("Copper · verdigris","5D9790",0,.18f);banner=Colour("Cloth · madder","BC624E");
            ivory=Colour("Inlay · pale chalk","F1DBAC");distant=Colour("Silhouette · citadel","71878B");
            window=Colour("Window · sundown","E39954",.5f);
            eddy=Colour("Water · shaded eddies","437D84",.1f,.16f);
            quay=Colour("Masonry · tidal stone","748383");joint=Colour("Paving · sandstone joints","AE9C83");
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
            masonry.Box(joint,cx,top-.070f,cz,w,.10f,d);
            int rows=Mathf.Max(1,Mathf.RoundToInt(d/2.45f));
            float rowDepth=d/rows;
            int start=Mathf.RoundToInt(zmin*10);
            for(int row=0;row<rows;row++)
            {
                float x=xmin;
                for(int k=0;x<xmax-.01f;k++)
                {
                    int pattern=Mathf.Abs(start+row*19+k*13);
                    float span=k==0 && row%2==1 ? 1.77f : 3.72f+(pattern%4)*.23f;
                    float right=x+Mathf.Min(span,xmax-x);
                    if(xmax-right<.77f)right=xmax;
                    var shade=pattern%9==0?stoneB:pattern%8==1?stoneC:stoneA;
                    Paver(shade,x+.011f,right-.011f,zmin+row*rowDepth+.014f,
                        zmin+(row+1)*rowDepth-.014f,top,pattern);
                    x=right;
                }
            }
        }
        void Paver(Material material,float left,float right,float near,float far,float y,int pattern)
        {
            float chip=pattern%5==1 ? .16f+(pattern%3)*.06f : .026f;
            Vector3 a=new Vector3(left,y,near+chip);
            Vector3 b=new Vector3(left,y,far);
            Vector3 c=new Vector3(right,y,far);
            Vector3 d=new Vector3(right,y,near);
            Vector3 e=new Vector3(left+chip*1.6f,y,near);
            masonry.Quad(material,a,b,c,d);
            masonry.Triangle(material,a,d,e);
            // A few broken corners carry the interior pen marks. Most of the paving is open paper.
            if(pattern%8!=1 || right-left<.9f)return;
            var origin=a+new Vector3(.07f,.004f,.17f);
            masonry.Triangle(joint,origin,origin+new Vector3(.18f,0,.115f),origin+new Vector3(.49f,0,.24f));
            origin+=new Vector3(.24f,0,.03f);
            masonry.Triangle(joint,origin,origin+new Vector3(.07f,0,.065f),origin+new Vector3(.20f,0,.08f));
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
            // Higher flumes empty into the harbour at their sides. At a low viewing angle,
            // a single water plane at the bottom of the harbour would be hidden by the near bank.
            Watercourse(-4.28f,4.28f,-10.35f,-8.95f,-.22f);
            Watercourse(-8.26f,8.26f,4f,8f,-.55f);
            Watercourse(-6.51f,6.51f,69f,72.18f,-.47f);
            foreach(float lip in new[]{3.86f,8.14f})
            {
                for(int i=0;i<6;i++)
                {
                    float x=-6.82f+i*2.73f;
                    masonry.Box(edge,x,.005f,lip,2.71f,.08f,.24f);
                    if(i==1 || i==3)masonry.Box(brass,x,.048f,lip,.32f,.012f,.21f);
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
        void Watercourse(float left,float right,float near,float far,float level)
        {
            float width=right-left, depth=far-near;
            float x=(left+right)*.5f, z=(near+far)*.5f;
            masonry.Box(water,x,level-.065f,z,width,.13f,depth+.045f);
            float shadow=Mathf.Min(.43f,depth*.12f);
            masonry.Quad(eddy,new Vector3(left,level+.008f,far-shadow),
                new Vector3(left,level+.008f,far),new Vector3(right,level+.008f,far),
                new Vector3(right,level+.008f,far-shadow*.67f));
            WaterDash(left+width*.25f,z+.10f,level+.025f,.76f);
            WaterDash(left+width*.65f,z-.19f,level+.025f,1.07f);
            WaterDash(left+width*.67f,z-.02f,level+.025f,.43f);
            for(int outlet=0;outlet<2;outlet++)
            {
                float rim=outlet==0?left:right;
                float inside=outlet==0?1:-1;
                masonry.Box(quay,rim,-.85f,z,.22f,1.34f,depth+.08f);
                // The squared weir conceals the side of the elevated water plane.
                masonry.Box(edge,rim,level+.045f,z,.29f,.13f,depth+.09f);
                float post=rim+inside*.34f;
                masonry.Box(ink,post,-.22f,far-.025f,.17f,.44f,.075f);
                for(int line=0;line<3;line++)
                    masonry.Box(ivory,post,-.10f-line*.12f,far-.07f,line==1?.072f:.14f,.032f,.019f);
                float spout=rim-inside*.28f;
                float mouth=near+.34f;
                masonry.Box(quay,spout,-.83f,mouth,.62f,1.25f,.62f);
                masonry.Box(brass,spout,level+.035f,mouth,.72f,.12f,.61f);
                masonry.Box(ink,spout,level-.067f,mouth-.32f,.46f,.16f,.085f);
                Overflow(spout,mouth-.36f,level-.10f);
                float bank=rim+inside*1.13f;
                masonry.Box(foam,bank,level+.018f,far-shadow-.057f,.71f,.014f,.028f);
            }
        }
        void Overflow(float x,float z,float top)
        {
            const float pool=-1.46f;
            var a=new Vector3(x-.12f,top,z);
            var b=new Vector3(x+.15f,top,z);
            var c=new Vector3(x+.14f,top-.20f,z-.14f);
            var d=new Vector3(x-.15f,top-.20f,z-.14f);
            var e=new Vector3(x+.21f,pool+.04f,z-.23f);
            var f=new Vector3(x-.18f,pool+.04f,z-.23f);
            masonry.Quad(deep,a,b,c,d);masonry.Quad(deep,d,c,e,f);
            masonry.Quad(foam,a+Vector3.right*.07f,a+Vector3.right*.12f,
                d+new Vector3(.125f,0,-.012f),d+new Vector3(.06f,0,-.012f));
            masonry.Triangle(foam,d+new Vector3(.06f,0,-.012f),
                d+new Vector3(.125f,0,-.012f),f+new Vector3(.09f,.13f,-.012f));
            masonry.Ring(deep,new Vector3(x,pool+.027f,z-.24f),.34f,.037f,20);
            masonry.Ring(foam,new Vector3(x,pool+.032f,z-.24f),.22f,.039f,16);
        }
        void WaterDash(float x,float z,float y,float width)
        {
            var a=new Vector3(x-width*.50f,y,z);
            var b=new Vector3(x-width*.19f,y,z+.057f);
            var c=new Vector3(x+width*.5f,y,z+.019f);
            var d=new Vector3(x+width*.035f,y,z-.019f);
            masonry.Quad(foam,a,b,c,d);
        }
        void HarbourBasin()
        {
            // The entire yard sits in a stone-lined receiving basin. The apron and galleries
            // continue below pavement level so the broken canal reads as water between buildings.
            masonry.Box(water,0,-1.63f,42,145,.32f,202);
            // Deep piers continue below the lower harbour; the stepped courses also show the drop into a flume.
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
                    masonry.Box(quay,x,-.47f,z+sign*.08f,.28f,.55f,.14f);
                    masonry.Box(cut,x,-.22f,z+sign*.085f,.42f,.12f,.17f);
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
            // Loose stones mark the two broken corners; the takeoff remains clear.
            for(int i=0;i<5;i++)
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
