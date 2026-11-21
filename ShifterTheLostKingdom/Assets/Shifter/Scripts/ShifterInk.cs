using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShifterGame
{
    // Two ink plates batch the painted and heraldic effects. Atlas regions are the twelve original
    // illustrations, followed by individual pieces taken from those paintings.
    public sealed partial class ShifterInk : MonoBehaviour
    {
        enum Art { Stone, Halo, Ice, Bramble, Shadow, Dust, SteelSweep, HammerSweep, Comet, Seed, Blade, Leaf, Flint, IceChip, EmberSeal, OreSeal, UmbralSeal, WardMantle, HammerBreak, SunLance, FrostBlade, BriarHook, ShadeRibbon, SpearRush, ClayBreak, WarArrow }
        static readonly Rect[] regions = {
            Region(2,11,353,342), Region(360,0,358,360), Region(725,12,353,343), Region(1083,4,357,353),
            Region(1,376,351,337), Region(362,373,348,339), Region(716,398,364,285), Region(1085,372,360,339),
            Region(1,794,357,219), Region(398,720,292,361), Region(721,720,355,348), Region(1102,724,330,347),
            Region(210,50,32,45), Region(852,38,43,75)
        };
        static readonly Art[] impact = { Art.Stone,Art.Halo,Art.Ice,Art.Bramble,Art.Shadow };
        static readonly Art[] chips = { Art.Flint,Art.Comet,Art.IceChip,Art.Leaf,Art.SteelSweep };
        static readonly string[] strikeSounds = { "impact-rock","impact-light","impact-frost","impact-vine","impact-steel" };
        static readonly Color dust = new Color(.88f,.82f,.72f,.68f);
        static readonly Color shade = new Color(.51f,.32f,.78f,.70f);
        const int capacity=260;

        struct Mark
        {
            public Art art;
            public Vector3 point,velocity,heading;
            public float born,life,start,end,aspect,roll,spin,gravity;
            public Color tint;
            public bool ground,attached;
            public int impactPlate;
            public Transform follow;
        }

        static ShifterInk active;
        readonly List<Mark> marks=new List<Mark>(capacity);
        readonly List<Vector3> vertices=new List<Vector3>(4*capacity);
        readonly List<Vector2> uvs=new List<Vector2>(4*capacity);
        readonly List<Vector3> pages=new List<Vector3>(4*capacity);
        readonly List<Color32> colors=new List<Color32>(4*capacity);
        readonly List<int> indices=new List<int>(6*capacity);
        readonly List<int> heraldryIndices=new List<int>(6*capacity);
        Mesh sheet;
        MeshRenderer inkRenderer;
        Camera view;

        static Rect Region(int x,int y,int w,int h) => new Rect(x/1448f,1-(y+h)/1086f,w/1448f,h/1086f);

        internal static ShifterInk InScene()
        {
            if(active) return active;
            var session=ShifterSession.I;
            if(!session || !session.Level) return null;
            var obj=new GameObject("Printed combat effects",typeof(MeshFilter),typeof(MeshRenderer));
            obj.transform.SetParent(session.Level.transform,false);
            return obj.AddComponent<ShifterInk>();
        }

        void Awake()
        {
            active=this;
            view=ShifterSession.I.View;
            sheet=new Mesh {name="Animated combat impressions"};
            sheet.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh=sheet;
            inkRenderer=GetComponent<MeshRenderer>();
            inkRenderer.sharedMaterials=new[]{Resources.Load<Material>("Shifter/Effects/CombatPrint"),Resources.Load<Material>("Shifter/Effects/HeraldicPrint")};
            inkRenderer.shadowCastingMode=ShadowCastingMode.Off;
            inkRenderer.receiveShadows=false;
            inkRenderer.lightProbeUsage=LightProbeUsage.Off;
        }
        void OnDestroy()
        {
            if(active==this) active=null;
            if(sheet) Destroy(sheet);
        }

        void Print(Art art,Vector3 at,float width,float endWidth,float seconds,Vector3 heading=default,
            Vector3 motion=default,float roll=0,float spin=0,float gravity=0,Color? tint=null,
            float aspect=1,bool ground=false,Transform follow=null,float delay=0,int impactPlate=0)
        {
            if(marks.Count>=capacity) marks.RemoveAt(0);
            marks.Add(new Mark {art=art,point=at,born=Time.time+delay,life=seconds,start=width,end=endWidth,
                heading=heading,velocity=motion,roll=roll,spin=spin,gravity=gravity,tint=tint??Color.white,
                aspect=aspect,ground=ground,attached=follow,follow=follow,impactPlate=impactPlate});
        }

        internal void Contact(int form,Vector3 at,Vector3 incoming,bool heavy)
        {
            form=Mathf.Clamp(form,0,4);
            var dir=incoming.sqrMagnitude>.001f?incoming.normalized:Vector3.forward;
            float k=heavy?1.47f:1f;
            var towardsEye=view ? -view.transform.forward : Vector3.up;
            var struckSide=Vector3.ProjectOnPlane(-dir,towardsEye).normalized;
            // Keep the impression on the struck side and in front of the armour, above floor telegraphs.
            var point=at+towardsEye*.47f+struckSide*.13f+(view?view.transform.up:Vector3.up)*.09f;
            PrintWeaponContact(form,point,dir,heavy);
            if(form==0) Print(Art.Dust,at,.32f,1.08f*k,.45f,motion:dir*.42f+Vector3.up*.55f,spin:24,tint:dust);
            if(form==1) Print(Art.Halo,point,.45f,1.7f*k,.25f,roll:32,spin:130,tint:new Color(1,.8f,.52f,.55f));
            var sideways=Vector3.Cross(Vector3.up,dir);
            if(sideways.sqrMagnitude<.01f) sideways=Vector3.right;
            for(int i=0;i<(heavy?9:6);i++)
            {
                var impulse=dir*Random.Range(-1.0f,2.7f)+sideways*Random.Range(-3.2f,3.2f)+Vector3.up*Random.Range(1.6f,4.4f);
                float width=Random.Range(.15f,.31f)*k;
                Print(chips[form],at,width,width*.6f,Random.Range(.26f,.52f),impulse,impulse,
                    Random.Range(-35,35),Random.Range(-280,280),form==1?1:8,form==4?shade:Color.white,form==1?.45f:1);
            }
            Print(impact[form],point,1.02f*k,2.03f*k,heavy?.36f:.28f,
                roll:Random.Range(-21,21),impactPlate:form+1+(heavy?5:0));
            ShifterSession.I?.Cue(strikeSounds[form],at);
        }

        internal void Received(Vector3 at,Vector3 incoming)
        {
            Print(Art.Halo,at,.53f,.96f,.16f,roll:23,tint:new Color(1,.47f,.24f));
            for(int i=0;i<4;i++)
            {
                Vector3 v=incoming*1.4f+Random.insideUnitSphere*2.4f;
                Print(Art.Comet,at,.36f,.08f,.19f,v,v,gravity:3,tint:new Color(1,.62f,.39f),aspect:.36f);
            }
        }

        internal void Release(int form,Vector3 socket,Vector3 direction,bool charged)
        {
            Print(weapons[form],socket+direction*.18f,.45f,charged?1.38f:.87f,.19f,direction,motion:direction*2f,aspect:.78f);
            if(form==1)
                Print(Art.Halo,socket,charged?.61f:.27f,charged?.96f:.53f,.16f,spin:140);
            else if(form==4)
                Print(Art.SteelSweep,socket,.42f,.90f,.15f,direction,motion:direction*.85f,tint:shade,aspect:.5f);
            else
                for(int i=0;i<4;i++)
                {
                    var v=direction*Random.Range(.5f,2.1f)+Vector3.up*.7f+Random.insideUnitSphere;
                    Print(Art.Leaf,socket,.20f,.09f,.29f,v,v,spin:240,gravity:3);
                }
        }

        internal void Deflect(Vector3 point,Vector3 normal,int form)
        {
            // Scuffs on architecture have no illustrated damage burst or enemy-hit sound.
            Print(Art.Dust,point+normal*.08f,.16f,.58f,.28f,motion:normal*.55f,tint:dust);
            for(int i=0;i<3;i++)
            {
                Vector3 velocity=normal*Random.Range(.9f,2.5f)+Random.insideUnitSphere*1.8f;
                Print(form==2?Art.IceChip:Art.Comet,point,.24f,.07f,.2f,velocity,velocity,gravity:3,aspect:.45f);
            }
        }

        internal void Slash(bool hammer,Vector3 feet,Vector3 dir,float radius,bool charged,bool hostile=false)
        {
            var side=Vector3.Cross(Vector3.up,dir);
            float length=radius*(hammer?1.15f:1.02f);
            Print(hammer?Art.HammerSweep:Art.SteelSweep,feet+dir*radius*.58f+Vector3.up*.95f,
                length*.72f,length,hammer?.21f:.16f,side,motion:side*1.4f,roll:hammer?20:-12,
                tint:hostile?new Color(1,.56f,.37f,.88f):Color.white,aspect:hammer?.48f:.42f);
            if(!hostile) Print(hammer?Art.HammerBreak:Art.FrostBlade,feet+dir*(radius*.64f)+Vector3.up*.85f,
                .72f,charged?1.95f:1.30f,.18f,side,motion:dir*.95f,roll:hammer?-17:15);
            if(charged && !hammer) Print(Art.SteelSweep,feet+dir*radius*.57f+Vector3.up*.65f,length*.77f,length*1.15f,
                .22f,side,motion:dir*1.65f,roll:-22,tint:new Color(.52f,.88f,1,.8f),aspect:.48f);
        }

        internal void Shock(Vector3 at,float radius,float progress)
        {
            int n=Mathf.CeilToInt(radius*4.4f);
            for(int i=0;i<n;i++)
            {
                float a=(i+.28f*progress)*Mathf.PI*2/n;
                var dir=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                Print(i%3==0?Art.Stone:Art.Dust,at+dir*radius, .21f,.48f+progress*.35f,.31f,
                    motion:dir*.84f+Vector3.up*.58f,roll:Random.Range(-32,32),tint:i%3==0?Color.white:dust);
            }
        }

        internal void Cast(int form,Vector3 at,Vector3 dir)
        {
            var palm=at+Vector3.up*.95f+dir*.35f;
            if(form==1) Print(Art.Halo,palm,.42f,1.65f,.45f,motion:Vector3.up*.55f,spin:70);
            else if(form==4) Print(Art.Shadow,palm,.64f,1.52f,.40f,motion:dir*.9f,tint:shade);
            else if(form==3)
                for(int i=0;i<6;i++)
                    Print(Art.Leaf,palm,.29f,.2f,.57f,motion:dir*2+Random.insideUnitSphere*1.7f,spin:180,gravity:1);
            else if(form==0) Print(Art.Dust,at+dir*.58f+Vector3.up*.12f,.4f,1,.45f,motion:dir*.85f,tint:dust);
        }

        internal void FrostJet(Vector3 from,Vector3 end)
        {
            Vector3 d=end-from;
            if(d.sqrMagnitude<.005f) return;
            int n=Mathf.Max(1,Mathf.CeilToInt(d.magnitude/.78f));
            for(int i=0;i<n;i++)
            {
                float t=(i+.48f)/n;
                Print(Art.SteelSweep,from+d*t,.7f+t*.5f,1.15f+t*.75f,.22f,d,
                    motion:d.normalized*.48f,roll:i%2==0?-8:12,tint:new Color(.60f,.91f,1,.85f),aspect:.35f,delay:t*.04f);
            }
        }

        internal void Charge(int form,Vector3 socket,float strength,bool full)
        {
            Art bit=chips[form];
            if(full) Print(weapons[form],socket,.40f,1.06f,.27f,roll:20,spin:-34);
            if(full)
            {
                Print(Art.Halo,socket,.38f,.75f,.19f,tint:ShifterPlayer.Colors[form]);
                return;
            }
            var from=Random.onUnitSphere*(.28f+strength*.15f);
            Print(bit,socket+from,.11f+strength*.11f,.045f,.20f,-from,-from*4,spin:100,
                tint:form==4?shade:Color.white);
        }

        internal void Missile(ShifterShot type,Transform owner,Vector3 direction,float power)
        {
            Art art=type==ShifterShot.Arrow?Art.WarArrow:type==ShifterShot.Blade?Art.Blade:type==ShifterShot.Seed?Art.Seed:Art.Comet;
            float w=type==ShifterShot.Blade?.86f:type==ShifterShot.Nova?1.20f:type==ShifterShot.Seed?.61f:.80f;
            if(type==ShifterShot.Nova || type==ShifterShot.Seed || type==ShifterShot.Blade) w*=1+.2f*Mathf.Clamp01(power);
            float spin=type==ShifterShot.Blade?885:type==ShifterShot.Seed?205:0;
            Print(art,Vector3.zero,w,w,10,direction,spin:spin,follow:owner,
                tint:type==ShifterShot.Arrow?new Color(1,.47f,.25f):Color.white,
                aspect:art==Art.Comet?.51f:1);
            if(type==ShifterShot.Nova) Print(Art.Halo,Vector3.zero,.50f,.50f,10,spin:190,follow:owner);
        }

        internal void Wake(ShifterShot type,Vector3 at,Vector3 dir)
        {
            if(type==ShifterShot.Seed)
                Print(Art.Leaf,at,.19f,.09f,.32f,motion:-dir*.48f+Vector3.up*.35f,spin:190);
            else if(type==ShifterShot.Blade)
                Print(Art.SteelSweep,at,.50f,.22f,.16f,dir,motion:-dir*.35f,tint:shade,aspect:.55f);
            else
                Print(Art.Comet,at,.54f,.15f,.16f,dir,tint:type==ShifterShot.Arrow?new Color(1,.40f,.18f,.7f):new Color(1,.9f,.65f,.72f),aspect:.32f);
        }

        internal void Bloom(Vector3 at,float radius,bool vines,float seconds)
        {
            var source=vines?Art.Bramble:Art.Halo;
            Print(source,at+Vector3.up*.12f,.5f,radius*1.75f,.4f,roll:Random.Range(0,30),ground:vines);
            if(!vines) return;
            for(int i=0;i<8;i++)
            {
                var dir=Quaternion.AngleAxis(i*45+Random.Range(-12f,12f),Vector3.up)*Vector3.forward;
                Print(Art.Bramble,at+dir*radius*.67f+Vector3.up*.06f,radius*.43f,radius*.72f,
                    seconds,dir,ground:true,roll:36,delay:.03f);
                Print(Art.Leaf,at,.25f,.16f,.56f,dir,dir*2+Vector3.up*1.75f,spin:180,gravity:5);
            }
        }

        void LateUpdate()
        {
            if(!view) return;
            vertices.Clear();uvs.Clear();pages.Clear();colors.Clear();indices.Clear();heraldryIndices.Clear();
            float now=Time.time;
            DrawLiveWards(now);
            for(int i=0;i<marks.Count;)
            {
                var p=marks[i];
                float age=now-p.born;
                if(age>=p.life || p.attached && !p.follow) { marks.RemoveAt(i); continue; }
                if(age>=0) Draw(p,age);
                i++;
            }
            if(vertices.Count==0 && !inkRenderer.enabled)return;
            sheet.Clear(false);
            inkRenderer.enabled=vertices.Count!=0;
            if(vertices.Count==0) return;
            sheet.SetVertices(vertices);sheet.SetColors(colors);sheet.SetUVs(0,uvs);sheet.SetUVs(1,pages);
            sheet.subMeshCount=2;
            sheet.SetTriangles(indices,0,false);sheet.SetTriangles(heraldryIndices,1,false);sheet.RecalculateBounds();
        }

        void Draw(Mark p,float age)
        {
            float u=age/p.life;
            // Hold the first contact drawing for two exposures. Movement and the camera keep their cadence.
            float spread=p.impactPlate!=0?Mathf.Clamp01(Mathf.Floor(age*24f)/24f/(p.life*.54f)):u;
            float size=Mathf.Lerp(p.start,p.end,Mathf.SmoothStep(0,1,spread));
            var point=p.attached?p.follow.position+p.point:p.point+p.velocity*age-Vector3.up*(.5f*p.gravity*age*age);
            Vector3 right=p.ground?Vector3.right:view.transform.right;
            Vector3 up=p.ground?Vector3.forward:view.transform.up;
            float rot=p.roll+p.spin*age;
            if(p.heading.sqrMagnitude>.001f)
                rot+=Mathf.Atan2(Vector3.Dot(p.heading,up),Vector3.Dot(p.heading,right))*Mathf.Rad2Deg;
            float s=Mathf.Sin(rot*Mathf.Deg2Rad),c=Mathf.Cos(rot*Mathf.Deg2Rad);
            var x=(right*c+up*s)*(.5f*size);
            var y=(up*c-right*s)*(.5f*size*p.aspect);
            var tint=p.tint;
            tint.a*=p.attached?1f:1f-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.43f,1,u));
            int cell=(int)p.art-(int)Art.EmberSeal;
            Rect r=cell<0 ? regions[(int)p.art] : new Rect((cell%4)/4f,1f-(cell/4+1)/3f,.25f,1f/3f);
            int j=vertices.Count;
            // The level root can be moved in the editor without offsetting world-space hit points.
            vertices.Add(transform.InverseTransformPoint(point-x-y));vertices.Add(transform.InverseTransformPoint(point+x-y));
            vertices.Add(transform.InverseTransformPoint(point+x+y));vertices.Add(transform.InverseTransformPoint(point-x+y));
            uvs.Add(new Vector2(r.xMin,r.yMin));uvs.Add(new Vector2(r.xMax,r.yMin));
            uvs.Add(new Vector2(r.xMax,r.yMax));uvs.Add(new Vector2(r.xMin,r.yMax));
            float keyline=p.impactPlate;
            pages.Add(new Vector3(0,0,keyline));pages.Add(new Vector3(1,0,keyline));
            pages.Add(new Vector3(1,1,keyline));pages.Add(new Vector3(0,1,keyline));
            for(int k=0;k<4;k++) colors.Add(tint);
            var triangles=cell<0 ? indices : heraldryIndices;
            triangles.Add(j);triangles.Add(j+2);triangles.Add(j+1);triangles.Add(j);triangles.Add(j+3);triangles.Add(j+2);
        }
    }
}
