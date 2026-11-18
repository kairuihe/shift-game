using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace LostKingdom
{
    public sealed class KingdomWorld : MonoBehaviour
    {
        public static KingdomWorld Current;
        public static Vector3 SpawnPoint=new Vector3(0,.12f,0);
        public static readonly string[] ChapterTitlesEn={"Ember Workshop","Drywater Ward","The Unlit Archive","Hanging Roots","The Palace Line","Throne of the Hollow Sun"};
        public static readonly string[] ChapterTitlesZh={"余烬修复所","断流区","无光档案馆","悬根庭院","宫殿防线","空日王座"};
        public static string ObjectiveEn=>Current?Current.ObjectiveEnglish:"";
        public static string ObjectiveZh=>Current?Current.ObjectiveChinese:"";
        public string ObjectiveEnglish,ObjectiveChinese;
        public int Chapter;
        public readonly List<KingdomDevice> Devices=new List<KingdomDevice>();
        readonly List<Mesh> sceneryMeshes=new List<Mesh>();
        Mesh cleanFloorCap;Material cleanFloorPigment;
        readonly List<Action> floorPaintBuild=new List<Action>();
        readonly List<Action> updates=new List<Action>();
        readonly List<Material> transientMaterials=new List<Material>();
        string[] hintsEn,hintsZh;
        GameRoot G=>GameRoot.Instance;
        Transform root;
        static readonly Color Ink=new Color(.035f,.045f,.07f),Stone=new Color(.26f,.29f,.32f),Gold=new Color(.92f,.61f,.18f),Green=new Color(.18f,.43f,.3f);
        public static void Build(int chapter,Transform parent)
        {
            var go=new GameObject("Kingdom · "+ChapterTitlesEn[Mathf.Clamp(chapter,0,5)]);go.transform.SetParent(parent,false);
            Current=go.AddComponent<KingdomWorld>();Current.root=go.transform;Current.Chapter=chapter;
            Current.BuildChapter();Physics.SyncTransforms();
        }
        void Update(){if(!G||G.Paused)return;for(int i=0;i<updates.Count;i++)updates[i]();}
        void OnDestroy(){foreach(var m in transientMaterials)if(m)Destroy(m);foreach(var mesh in sceneryMeshes)if(mesh)Destroy(mesh);}
        Material TransientMaterial(bool unlit){var m=new Material(Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit"));transientMaterials.Add(m);return m;}
        public static string GetHint(int tier)
        {
            if(!Current)return "";int n=Mathf.Clamp(tier-1,0,2);
            return GameRoot.Instance.T(Current.hintsEn[n],Current.hintsZh[n]);
        }
        public static bool ClearSight(Vector3 from,Vector3 to)
        {
            Vector3 d=to-from;
            foreach(var hit in Physics.RaycastAll(from,d.normalized,d.magnitude,~0,QueryTriggerInteraction.Ignore))
                if(hit.collider.name.StartsWith("Wall")||hit.collider.GetComponent<PhaseBarrier>()||hit.collider.GetComponent<KingdomGate>())return false;
            return true;
        }
        public static bool TryAbility(int hero,Vector3 pos,Vector3 aim)
        {
            if(!Current)return false;
            float max=hero==2?5:hero==0?2.7f:3.5f;
            var list=Current.Devices.Where(d=>d&&d.Available&&d.Distance(pos)<=max).OrderBy(d=>d.Distance(pos));
            foreach(var d in list)
            {
                if(hero==0&&Vector3.Dot((d.transform.position-pos).normalized,aim)<.1f)continue;
                if(hero==2&&Vector3.Dot((d.transform.position-pos).normalized,aim)<.4f)continue;
                if(!ClearSight(pos+Vector3.up,d.transform.position+Vector3.up))continue;
                if(d.Activate(hero,pos,aim))return true;
            }
            GameRoot.Instance.Notify(hero==0?"No pushable object in reach. Look for a rail and stone handles.":hero==2?"No freezable mechanism in the frost beam.":"No usable growth anchor nearby.",hero==0?"范围内没有可推动物体。寻找轨道和石制把手。":hero==2?"霜束范围内没有可冻结机关。":"附近没有可用的生长点。");return false;
        }
        public static bool TryInteract(Vector3 pos)
        {
            if(!Current)return false;
            foreach(var d in Current.Devices.Where(d=>d&&d.Available&&d.Distance(pos)<=d.Range).OrderBy(d=>d.Distance(pos)))
                if(ClearSight(pos+Vector3.up,d.transform.position+Vector3.up)&&d.Interact())return true;
            return false;
        }
        public static string PromptAt(Vector3 pos)
        {
            if(!Current)return "";
            var d=Current.Devices.Where(d=>d&&d.Available&&d.Distance(pos)<=d.Range&&ClearSight(pos+Vector3.up,d.transform.position+Vector3.up)).OrderBy(d=>d.Distance(pos)).FirstOrDefault();
            return d?d.Prompt:"";
        }
        public static void SetPhasing(CharacterController player,bool phase)
        {
            if(!player||!Current)return;
            foreach(var b in Current.GetComponentsInChildren<PhaseBarrier>())foreach(var c in b.GetComponents<Collider>())Physics.IgnoreCollision(player,c,phase);
        }
        public static bool TryGetClimb(Vector3 pos,out Vector3 bottom,out Vector3 top)
        {
            bottom=top=Vector3.zero;if(!Current)return false;
            foreach(var d in Current.Devices.OfType<KingdomGrowth>())if(d&&d.Ladder&&d.Built&&d.Distance(pos)<2.5f){bottom=d.Bottom;top=d.Top;return true;}return false;
        }
        void BuildChapter()
        {
            SpawnPoint=new Vector3(0,.12f,0);
            KingdomComicStyle.SetChapter(Chapter);
            Boundary();
            if(Chapter==0)Workshop();else if(Chapter==1)Waterway();else if(Chapter==2)Archive();else if(Chapter==3)Roots();else if(Chapter==4)Palace();else Throne();
            for(int i=0;i<5;i++)Coin("c"+Chapter+".coin"+i,new Vector3((i%2==0?-1:1)*8,0,4+i*8),8+Chapter*2);
            foreach(var paint in floorPaintBuild)paint();floorPaintBuild.Clear();
            Decorate();
        }
        void Boundary()
        {
            Wall(new Vector3(-12.5f,0,26),new Vector3(.7f,3,66));Wall(new Vector3(12.5f,0,26),new Vector3(.7f,3,66));
            Wall(new Vector3(0,0,-7),new Vector3(25,2,.7f));Wall(new Vector3(0,0,59),new Vector3(25,3,.7f));
        }
        void Floor(float z,float length,float y=0,float width=24,float x=0)
        {
            var go=Model("FloorTile",new Vector3(x,y,z),new Vector3(width/4,1,length/4));go.name="Floor · "+z;
            var c=go.AddComponent<BoxCollider>();c.center=new Vector3(0,-.15f,0);c.size=new Vector3(4,.3f,4);
            Color[] themes={new Color(.28f,.24f,.22f),new Color(.19f,.3f,.34f),new Color(.22f,.23f,.33f),new Color(.17f,.30f,.22f),new Color(.28f,.23f,.26f),new Color(.25f,.18f,.29f)};
            foreach(var r in go.GetComponentsInChildren<Renderer>())
            {
                // Large floor slabs keep their collision and foundation; drawn paving replaces stretched mortar marks.
                if(r.name.StartsWith("Mortar")){r.enabled=false;continue;}
                var ms=r.sharedMaterials;for(int i=0;i<ms.Length;i++)if(ms[i]&&ms[i].color.maxColorComponent>=.1f)
                {var m=new Material(ms[i]);transientMaterials.Add(m);m.SetColor("_BaseColor",Color.Lerp(ms[i].color,themes[Chapter],.65f));if(m.HasProperty("_Paving"))m.SetFloat("_Paving",1);if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.08f);ms[i]=m;}r.sharedMaterials=ms;
            }
            floorPaintBuild.Add(()=>Paving(x,z,width,length,y,themes[Chapter]));
        }
        GameObject Wall(Vector3 p,Vector3 size)
        {
            var go=Model("WallModule",p,new Vector3(size.x/4,size.y/3,size.z/.5f));go.name="Wall · masonry";
            var c=go.AddComponent<BoxCollider>();c.center=new Vector3(0,1.5f,0);c.size=new Vector3(4,3,.5f);return go;
        }
        public GameObject Model(string name,Vector3 position,Vector3 scale)
        {
            var prefab=Resources.Load<GameObject>("KingdomArt/"+name);var go=new GameObject(name);go.transform.SetParent(root,false);
            if(prefab){var imported=Instantiate(prefab,go.transform);imported.name=name+" mesh";}
            go.transform.position=position;go.transform.localScale=scale;
            if(name=="FloorTile")CleanFloorSurface(go);
            KingdomComicStyle.Apply(go,true);
            return go;
        }
        void CleanFloorSurface(GameObject foundation)
        {
            // FloorTile is a merged Blender mesh: its old mortar/crack triangles cannot be hidden by object name.
            // Sink the complete authored slab below a clean cap; keep its thickness, bevelled sides and all colliders unchanged.
            var oldRenderers=foundation.GetComponentsInChildren<Renderer>();float highest=float.NegativeInfinity;
            foreach(var r in oldRenderers)highest=Mathf.Max(highest,foundation.transform.InverseTransformPoint(new Vector3(foundation.transform.position.x,r.bounds.max.y,foundation.transform.position.z)).y);
            if(!float.IsNegativeInfinity(highest))
                foreach(Transform imported in foundation.transform)imported.localPosition+=Vector3.down*(highest+.05f);
            if(!cleanFloorCap)
            {
                var vertices=new List<Vector3>();var triangles=new List<int>();
                Action<Vector3,Vector3,Vector3,Vector3> face=(a,b,c,d)=>{int i=vertices.Count;vertices.Add(a);vertices.Add(b);vertices.Add(c);vertices.Add(d);triangles.Add(i);triangles.Add(i+1);triangles.Add(i+2);triangles.Add(i);triangles.Add(i+2);triangles.Add(i+3);};
                Vector3 nw=new Vector3(-2,0,2),ne=new Vector3(2,0,2),se=new Vector3(2,0,-2),sw=new Vector3(-2,0,-2);
                Vector3 bnw=new Vector3(-1.96f,-.08f,1.96f),bne=new Vector3(1.96f,-.08f,1.96f),bse=new Vector3(1.96f,-.08f,-1.96f),bsw=new Vector3(-1.96f,-.08f,-1.96f);
                face(sw,nw,ne,se);face(nw,bnw,bne,ne);face(ne,bne,bse,se);face(se,bse,bsw,sw);face(sw,bsw,bnw,nw);
                cleanFloorCap=new Mesh{name="Clean world-scale paving cap · top Y0"};cleanFloorCap.SetVertices(vertices);cleanFloorCap.SetTriangles(triangles,0);cleanFloorCap.RecalculateNormals();cleanFloorCap.RecalculateBounds();sceneryMeshes.Add(cleanFloorCap);
                cleanFloorPigment=TransientMaterial(false);cleanFloorPigment.name="Clean paving stone";cleanFloorPigment.SetColor("_BaseColor",new Color(.31f,.30f,.29f));
            }
            var top=new GameObject("FloorTile clean paving surface");top.transform.SetParent(foundation.transform,false);top.AddComponent<MeshFilter>().sharedMesh=cleanFloorCap;top.AddComponent<MeshRenderer>().sharedMaterial=cleanFloorPigment;
            // Exact local bounds: x/z ±2m, visual top 0; all old surface decoration is at y <= -0.05m.
            // The separate printed wear mesh remains at world floor Y + 0.018m, so no faces are coplanar.
        }
        void Label(Vector3 p,string en,string zh,float size=.12f,Color? color=null)
        {
            var go=new GameObject("Inscription");go.transform.SetParent(root);go.transform.position=p;go.transform.rotation=Quaternion.Euler(35,0,0);
            var t=go.AddComponent<TextMesh>();t.text=G.T(en,zh);t.characterSize=size;t.fontSize=64;t.anchor=TextAnchor.MiddleCenter;t.alignment=TextAlignment.Center;t.color=color??new Color(.91f,.86f,.7f);
            var font=Resources.Load<Font>("Fonts/NotoSansSC");if(!font)font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");t.font=font;go.GetComponent<MeshRenderer>().sharedMaterial=font.material;
        }
        T Device<T>(string model,string id,Vector3 pos,string en,string zh) where T:KingdomDevice
        {
            var go=Model(model,pos,Vector3.one);var d=go.AddComponent<T>();d.Id=id;d.LabelEn=en;d.LabelZh=zh;Devices.Add(d);return d;
        }
        KingdomNote Note(string id,Vector3 p,string en,string zh,bool hidden=false,string model="SymbolTablet")
        {
            var n=Device<KingdomNote>(model,id,p,"F · Read record","F · 阅读记录");n.TextEn=en;n.TextZh=zh;n.Hidden=hidden;
            Label(p+Vector3.up*1.8f,hidden?"ERASED RECORD":"RECORD",hidden?"被擦去的记录":"记录",.07f);return n;
        }
        KingdomSwitch Switch(string id,Vector3 p,string en,string zh,Action action,string model="OpticalDevice")
        {
            var s=Device<KingdomSwitch>(model,id,p,"F · "+en,"F · "+zh);s.Action=action;Label(p+Vector3.up*1.8f,en,zh,.07f);return s;
        }
        KingdomWeight Weight(string id,Vector3 start,Vector3 end)
        {
            string asset=id.Contains("column")?"StoneColumn":id.Contains("obstruction")||id.Contains("pressure")?"PushBoulder":"Counterweight";
            var d=Device<KingdomWeight>(asset,id,G.HasFlag(id+".placed")?end:start,"","");d.StartPoint=start;d.EndPoint=end;
            var c=d.gameObject.AddComponent<BoxCollider>();float height=asset=="StoneColumn"?3.2f:1.7f;c.center=new Vector3(0,height*.5f,0);c.size=new Vector3(1.6f,height,1.6f);
            var rail=Model("FloorTile",(start+end)*.5f-Vector3.up*.03f,new Vector3(.58f,.1f,(Vector3.Distance(start,end)+2)/4));rail.name="Rail marker";
            Label(start+new Vector3(0,2.3f,0),"RAIL WEIGHT","轨道配重",.058f);return d;
        }
        KingdomRotor Rotor(string id,Vector3 p,float speed=28)
        {
            bool mirror=id.Contains("mirror");var d=Device<KingdomRotor>(mirror?"Mirror":id.Contains("regulator")?"SluiceWheel":"FreezeWheel",id,p,"","");d.Speed=speed;var pivot=new GameObject("Rotating dial").transform;pivot.SetParent(d.transform,false);pivot.localPosition=Vector3.up*(mirror?1.45f:1.14f);
            foreach(var renderer in d.GetComponentsInChildren<Renderer>())if(renderer.name.StartsWith("Wheel")||renderer.name.StartsWith("Spoke")||renderer.name.StartsWith("FreezeMark")||renderer.name.StartsWith("Hub")||(mirror&&(renderer.name.StartsWith("Frame")||renderer.name.StartsWith("MirrorGlass"))))renderer.transform.SetParent(pivot,true);
            var marker=new GameObject("Single split-line pointer").AddComponent<LineRenderer>();marker.transform.SetParent(pivot,false);marker.useWorldSpace=false;marker.positionCount=2;marker.SetPositions(new[]{new Vector3(0,.12f,-.12f),new Vector3(0,.62f,-.12f)});marker.startWidth=marker.endWidth=.055f;marker.sharedMaterial=TransientMaterial(true);marker.sharedMaterial.color=Gold;
            d.Wheel=pivot;d.Angle=70;
            Label(p+Vector3.up*2,"│ ALIGN │","│ 对齐凹口 │",.075f);
            return d;
        }
        KingdomGate Gate(string flag,float z,Func<bool> condition=null)
        {
            var go=Wall(new Vector3(0,0,z),new Vector3(24,3,.65f));go.name="Gate · "+flag;
            var gate=go.AddComponent<KingdomGate>();gate.Flag=flag;gate.Condition=condition;if(G.HasFlag(flag))gate.RestoreOpen();
            return gate;
        }
        KingdomGrowth Bridge(string id,Vector3 anchor,float gapStart,float length,Func<bool> requirement=null)
        {
            var d=Device<KingdomGrowth>("GrowthAnchor",id,anchor,"","");d.Requirement=requirement;
            var structure=Model("VineBridge",new Vector3(anchor.x,0,gapStart+length*.5f),new Vector3(1.7f,1,length/6));
            var c=structure.AddComponent<BoxCollider>();c.center=new Vector3(0,-.08f,0);c.size=new Vector3(2,.24f,6);d.Structure=structure;d.Restore();return d;
        }
        KingdomGrowth Ladder(string id,Vector3 bottom,Vector3 top)
        {
            var d=Device<KingdomGrowth>("GrowthAnchor",id,bottom,"","");d.Ladder=true;d.Bottom=bottom;d.Top=top;
            d.Structure=Model("VineLadder",bottom,new Vector3(1,(top.y-bottom.y)/4,1));d.Restore();return d;
        }
        void SideRoom(string id,Vector3 center,Action internalAction,string labelEn,string labelZh)
        {
            // The only entrance is a tagged thin curtain. All other masonry stays solid during phase.
            Wall(center+new Vector3(-2,0,0),new Vector3(.4f,3,5));Wall(center+new Vector3(2,0,0),new Vector3(.4f,3,5));Wall(center+new Vector3(0,0,2.5f),new Vector3(4.4f,3,.4f));
            var barrier=Model("ShadowBarrier",center-new Vector3(0,0,2.5f),new Vector3(1.9f,1,1));
            var bc=barrier.AddComponent<BoxCollider>();bc.center=new Vector3(0,1.2f,0);bc.size=new Vector3(2.2f,2.4f,.25f);barrier.AddComponent<PhaseBarrier>();
            Label(center+new Vector3(0,2,-2.5f),"THIN SHADOW SEAM","薄型影缝",.066f,new Color(.72f,.63f,.87f));
            Switch(id,center,labelEn,labelZh,internalAction);
        }
        void Checkpoint(string id,Vector3 p){var go=new GameObject("Checkpoint "+id);go.transform.SetParent(root);go.transform.position=p;var c=go.AddComponent<KingdomCheckpoint>();c.Id=id;c.SafePosition=p;}
        void Exit(Func<bool> condition)
        {
            Model("Archway",new Vector3(0,0,55),new Vector3(1.4f,1.2f,1));var d=Device<KingdomExit>("Lantern","c"+Chapter+".exit",new Vector3(0,0,54),"F · Continue the journey","F · 继续旅程");d.Unlocked=condition;d.Range=3;
            Label(new Vector3(0,3,54),Chapter<5?"ONWARD":"DAWN",Chapter<5?"前往下一章":"晨曦",.17f);
        }
        void Coin(string id,Vector3 p,int amount){if(G.HasFlag("reward."+id))return;var d=Device<KingdomCoin>("Lantern",id,p,"F · Collect supplies","F · 收集物资");d.Amount=amount;d.transform.localScale=Vector3.one*.35f;d.Range=1.5f;}
        void CompletePuzzle(string flag,Vector3 checkpoint,string en,string zh)
        {
            if(G.HasFlag(flag))return;G.SetFlag(flag);G.AddCoins(35,flag+".reward");G.AddJournal(flag,en,zh);G.Notify(en,zh,6);G.Checkpoint(checkpoint);
        }
        void EnemySpawn(string id,Vector3 pos,int kind)
        {
            if(G.HasFlag("killed."+id))return;
            // Factory bridged through a method to keep chapter authoring separate from combat tuning.
            var enemy=KingdomEnemy.Create(id,pos,(EnemyKind)kind);enemy.transform.SetParent(root);
        }
        // Purely visual set dressing. No renderer in this block owns or changes a collider.
        void Paving(float x,float z,float width,float depth,float y,Color theme)
        {
            var vertices=new List<Vector3>();var colors=new List<Color>();var triangles=new List<int>();
            Action<Vector3,Vector3,float,Color> stroke=(a,b,w,c)=>
            {
                Vector3 across=Vector3.Cross((b-a).normalized,Vector3.up)*w*.5f;int first=vertices.Count;
                vertices.Add(a-across);vertices.Add(a+across);vertices.Add(b+across);vertices.Add(b-across);for(int i=0;i<4;i++)colors.Add(c);
                triangles.Add(first);triangles.Add(first+1);triangles.Add(first+2);triangles.Add(first);triangles.Add(first+2);triangles.Add(first+3);
            };
            float top=y+.018f,minZ=z-depth*.5f+.12f,maxZ=z+depth*.5f-.12f;
            Color dark=Color.Lerp(theme,Ink,.48f),warm=Color.Lerp(theme,new Color(.77f,.65f,.44f),.20f);
            // Continuous edge courses explain the shape of the platform without outlining puzzle answers.
            if(width>12)
            {
                for(int side=-1;side<=1;side+=2)
                {
                    float edge=x+side*(width*.5f-.65f);
                    stroke(new Vector3(edge,top,minZ),new Vector3(edge,top,maxZ),.12f,dark);
                    stroke(new Vector3(edge-side*.20f,top,minZ),new Vector3(edge-side*.20f,top,maxZ),.035f,warm);
                    for(float zz=minZ+.4f;zz<maxZ;zz+=3.8f)stroke(new Vector3(edge-side*.38f,top,zz),new Vector3(edge,top,zz),.13f,warm);
                }
                // Fine paired seams form a quiet travel lane; combat telegraphs retain stronger value and saturation.
                Color lane=Color.Lerp(theme,Ink,.12f);
                for(int side=-1;side<=1;side+=2)for(float zz=minZ+.3f;zz<maxZ-.6f;zz+=4.8f)
                    stroke(new Vector3(x+side*2.65f,top,zz),new Vector3(x+side*2.65f,top,Mathf.Min(zz+.24f,maxZ)),.025f,lane);
            }
            var random=new System.Random(734+Chapter*101+(int)(z*17)+(int)(x*7));
            int count=Mathf.Clamp(Mathf.RoundToInt(width*depth/18f),3,70);
            for(int i=0;i<count;i++)
            {
                float xx=x+((float)random.NextDouble()-.5f)*(width-.8f),zz=minZ+(float)random.NextDouble()*(maxZ-minZ);
                // Sparse paired hatching and chips: visible at the fixed camera scale, never dense on a device footprint.
                if(Devices.Any(d=>d&&Vector2.Distance(new Vector2(xx,zz),new Vector2(d.transform.position.x,d.transform.position.z))<1.5f))continue;
                float len=.08f+(float)random.NextDouble()*.16f;Color c=Color.Lerp(theme,Ink,.12f);
                stroke(new Vector3(xx,top,zz),new Vector3(xx+len,top,zz+.10f),.025f,c);
                if(i%3==0)stroke(new Vector3(xx+.06f,top,zz+.10f),new Vector3(xx+len*.8f,top,zz+.19f),.018f,c);
            }
            var mesh=new Mesh{name="Merged painted stone seams"};mesh.SetVertices(vertices);mesh.SetColors(colors);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();sceneryMeshes.Add(mesh);
            var go=new GameObject("FloorTile · printed wear and edge courses");go.transform.SetParent(root,false);go.AddComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.AddComponent<MeshRenderer>();var baseMaterial=TransientMaterial(false);baseMaterial.SetColor("_BaseColor",Color.white);renderer.sharedMaterial=baseMaterial;
            renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;KingdomComicStyle.Apply(go,true);
            // Separate the ink strokes from the slab's world-space paving pattern and suppress thin-geometry outlines.
            foreach(var r in go.GetComponentsInChildren<Renderer>()){var ms=r.sharedMaterials;for(int i=0;i<ms.Length;i++)if(ms[i]){var m=new Material(ms[i]);transientMaterials.Add(m);if(m.HasProperty("_Paving"))m.SetFloat("_Paving",0);if(m.HasProperty("_Hatching"))m.SetFloat("_Hatching",0);if(m.HasProperty("_Rim"))m.SetFloat("_Rim",0);ms[i]=m;}r.sharedMaterials=ms;}
        }
        GameObject Scenery(string asset,Vector3 position,Vector3 scale,float yaw=0)
        {
            var go=Model(asset,position,scale);go.name="Scenery · "+asset;go.transform.rotation=Quaternion.Euler(0,yaw,0);foreach(var c in go.GetComponentsInChildren<Collider>()){c.enabled=false;Destroy(c);}return go;
        }
        void WallLamp(Vector3 position,Color tint)
        {
            Scenery("Lantern",position,Vector3.one*.75f);
            // An opaque comic glint is inexpensive and remains clear without additional real-time point lights.
            var vertices=new List<Vector3>();var triangles=new List<int>();Vector3 right=Vector3.right,up=Quaternion.Euler(35,0,0)*Vector3.up;
            Vector3 center=position+Vector3.up*.42f;float[] radii={.22f};
            for(int i=0;i<radii.Length;i++)
            {
                int first=vertices.Count;float r=radii[i];vertices.Add(center-right*r);vertices.Add(center+up*r*1.5f);vertices.Add(center+right*r);vertices.Add(center-up*r*1.5f);
                triangles.Add(first);triangles.Add(first+1);triangles.Add(first+2);triangles.Add(first);triangles.Add(first+2);triangles.Add(first+3);
            }
            var mesh=new Mesh{name="Lantern printed star glint"};mesh.SetVertices(vertices);mesh.SetTriangles(triangles,0);mesh.RecalculateNormals();mesh.RecalculateBounds();sceneryMeshes.Add(mesh);
            var halo=new GameObject("Scenery · warm lamp accent");halo.transform.SetParent(root,false);halo.AddComponent<MeshFilter>().sharedMesh=mesh;var r2=halo.AddComponent<MeshRenderer>();var material=TransientMaterial(true);material.SetColor("_BaseColor",tint*1.35f);r2.sharedMaterial=material;r2.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        void DressChapter()
        {
            // Exterior silhouettes are beyond the existing solid boundary, leaving every tested movement route untouched.
            string[] facades={"ForgeFurnace","CanalButtress","ArchiveFacade","RootCanopy","PalaceFacade","PalaceFacade"};
            string[] accents={"PipeCluster","PipeCluster","ArchiveFacade","RootCanopy","PalaceFacade","ThroneBackdrop"};
            float[] stations={2,14,27,41,53};
            Color lamp=Chapter==1?new Color(.39f,.78f,.82f):Chapter==3?new Color(.60f,.77f,.34f):Chapter==5?new Color(.75f,.48f,.93f):new Color(1,.65f,.27f);
            for(int side=-1;side<=1;side+=2)
            {
                var foundation=Scenery("FloorTile",new Vector3(side*16,-.12f,26),new Vector3(1.7f,4,16));
                foreach(var r in foundation.GetComponentsInChildren<Renderer>())if(r.name.StartsWith("Mortar"))r.enabled=false;
                for(int i=0;i<stations.Length;i++)
                {
                    float z=stations[i]+(side>0?2.2f:0),scale=i%2==0?1:.9f;
                    float setback=Chapter==3?14.5f:14.1f;
                    string asset=i%3==1?accents[Chapter]:facades[Chapter];
                    float yaw=side<0?90:-90;
                    // These +Z-facing silhouettes are broad and shallow: present their decorated face to the fixed camera.
                    // Move their wider X envelope beyond the wall before turning them; volumetric machinery keeps its layout.
                    if(asset=="ArchiveFacade"||asset=="PalaceFacade"||asset=="RootCanopy"||asset=="ThroneBackdrop")
                    {
                        setback=asset=="ThroneBackdrop"?16.8f:asset=="RootCanopy"?16.2f:16f;
                        yaw=side<0?165:195;
                    }
                    Scenery(asset,new Vector3(side*setback,0,z),new Vector3(scale,1+(i%3)*.08f,scale),yaw);
                    // Every other bay has a restrained low-frequency light accent; no flicker, no shadowed point lights.
                    if(i%2==0)WallLamp(new Vector3(side*12.65f,2.15f,z+2),lamp);
                    if(i%2==1)Scenery("ScatterCluster",new Vector3(side*13.7f,.02f,z+3.3f),Vector3.one*.9f,side<0?85:-95);
                }
                // Inner wall pilasters sit inside the wall's own solid thickness, not in a walkable lane.
                for(int i=0;i<6;i++)Scenery(Chapter==3?"RootCanopy":"CanalButtress",new Vector3(side*12.5f,0,-2+i*11),Chapter==3?new Vector3(.13f,.5f,.13f):new Vector3(.16f,.72f,.22f));
            }
            // Chapter-specific story silhouettes, all behind the far wall or outside the side walls.
            if(Chapter==0)
            {
                Scenery("ForgeFurnace",new Vector3(-7,0,62),new Vector3(1.4f,1.4f,1.1f),180);
                Scenery("PipeCluster",new Vector3(5,0,62),new Vector3(1.6f,1.2f,1),180);
                Scenery("Banner",new Vector3(13.3f,1,6),new Vector3(.9f,1.1f,.9f),-90);
            }
            else if(Chapter==1)
            {
                for(int i=0;i<3;i++)Scenery("Aqueduct",new Vector3(-7+i*7,0,62),new Vector3(1.4f,1.5f,1),180);
                Scenery("CanalButtress",new Vector3(15.4f,0,19),new Vector3(1.2f,1.2f,1.2f),-90);
            }
            else if(Chapter==2)
            {
                for(int i=0;i<3;i++)Scenery("ArchiveFacade",new Vector3(-6+i*6,0,62),new Vector3(1.1f,1.4f,1),180);
                Scenery("Banner",new Vector3(-13.2f,1.5f,31),Vector3.one,90);
            }
            else if(Chapter==3)
            {
                for(int i=0;i<3;i++)Scenery("RootCanopy",new Vector3(-7+i*7,-.2f,63),new Vector3(1.25f,1.3f,1.25f),160+i*17);
                Scenery("RootCanopy",new Vector3(-17.3f,-1,17),new Vector3(1.4f,.85f,1.15f),165);
            }
            else if(Chapter==4)
            {
                for(int i=0;i<3;i++)Scenery("PalaceFacade",new Vector3(-6+i*6,0,62),new Vector3(1.1f,1.5f,1),180);
                Scenery("ThroneBackdrop",new Vector3(0,4.4f,66),new Vector3(.7f,.7f,.7f),180);
            }
            else
            {
                Scenery("ThroneBackdrop",new Vector3(0,0,62),new Vector3(1.8f,1.43f,1),180);
                Scenery("PalaceFacade",new Vector3(-8,0,62),new Vector3(1.1f,1.45f,1),180);Scenery("PalaceFacade",new Vector3(8,0,62),new Vector3(1.1f,1.45f,1),180);
                WallLamp(new Vector3(-11.9f,2.7f,44),new Color(.97f,.66f,.29f));WallLamp(new Vector3(11.9f,2.7f,44),new Color(.97f,.66f,.29f));
            }
        }
        void Decorate()
        {
            DressChapter();
            Label(new Vector3(0,.15f,-3),ChapterTitlesEn[Chapter].ToUpperInvariant(),ChapterTitlesZh[Chapter],.17f,Gold);
        }
        void Workshop()
        {
            ObjectiveEnglish="Restore the exit drive, bridge the repair pit, and find your mentor's trail.";ObjectiveChinese="恢复出口动力，跨越维修坑，寻找导师的踪迹。";
            hintsEn=new[]{"The erased maintenance drawing and the split mark on the dial describe the same machine.","A frozen aligned dial needs a counterweight to latch permanently. The shadow service room has a second release.","Use Halo E by the record, put the weight at its rail stop with Stone, then freeze the dial at its notch with Iris. Or phase into the service room, vent, then release. Flora grows the exit bridge."};
            hintsZh=new[]{"被擦去的维修图与转盘上的断线描述的是同一台机器。","冻结并对准的转盘，需要配重才能永久锁定。影缝后的维修室有另一种释放方式。","用 Halo E 阅读记录，Stone 将配重推到限位，Iris 在凹口处冻结转盘。也可影行进维修室，先泄压后释放。最后 Flora 生长出口藤桥。"};
            Floor(4,20);Floor(35,38);
            Note("tutorial.mentor",new Vector3(-4,0,0),"Apprentice — the coup has reached the workshop. Take the Shifter mark. The five forms are tools, not keys. Find me beyond the dry canals. — Master Sen","学徒：政变已蔓延到修复所。带走移形印记。五种形态是工具，而非钥匙。穿过断流的水渠来找我。——导师森");
            var weight=Weight("tutorial.weight",new Vector3(-4,0,7),new Vector3(-4,0,10));var rotor=Rotor("tutorial.rotor",new Vector3(-.5f,0,9),22);
            Note("tutorial.plan",new Vector3(-8,0,5),"Maintenance plan: a split line joins at the upper notch. Stop the dial there. The weight closes a lasting latch; ice alone cannot keep the exit open. Service alternative: vent the pipe before releasing its hand brake.","维修图：断线在上方凹口处连接。在此停止转盘。配重闭合永久锁扣，冰冻本身无法一直开启出口。备用维修程序：先泄压，再释放手闸。",true);
            bool vent=G.HasFlag("tutorial.vent");
            SideRoom("tutorial.service",new Vector3(8,0,8),()=>{if(!vent){vent=true;G.SetFlag("tutorial.vent");G.Notify("Pressure vented. Operate the release once more.","压力已释放。再次操作手闸解除锁定。");}else CompletePuzzle("tutorial.drive",new Vector3(0,.15f,10.8f),"The manual brake is free. The exit drive holds without ice.","手闸已解除。出口动力已锁定，无需持续冻结。");},"VENT / RELEASE","泄压 / 释放");
            updates.Add(()=>{if(weight.AtEnd&&rotor.Frozen&&rotor.Aligned)CompletePuzzle("tutorial.drive",new Vector3(0,.15f,10.8f),"The counterweight locks the aligned wheel. This mechanism now holds permanently.","配重锁住了对准的转盘，机关将永久保持此状态。");});
            Gate("tutorial.door",12,()=>G.HasFlag("tutorial.drive"));
            Bridge("tutorial.bridge",new Vector3(0,0,13),14,2,()=>G.HasFlag("tutorial.drive"));
            Checkpoint("tutorial.crossed",new Vector3(0,.15f,20));
            Note("tutorial.combat",new Vector3(-5,0,21),"Coup patrol ahead. Tap and release left mouse for a strike; hold past 0.25 seconds to charge. Right mouse previews the real reach. Your five health pools never regenerate; a checkpoint does not heal you.","前方是政变军巡逻队。短按并松开左键普攻，按住超过 0.25 秒进入蓄力。右键预览真实攻击范围。五种形态的生命都不会自动恢复，检查点也不治疗。");
            EnemySpawn("tutorial.guard1",new Vector3(-3,0,30),0);EnemySpawn("tutorial.guard2",new Vector3(4,0,35),0);
            Note("tutorial.trail",new Vector3(3,0,45),"Sen's discarded map marks the canal pumps, the royal archive, and the hanging garden. Above them, the palace core burns black. The king is alive, but nobody outside the walls knows why Veylan keeps him.","导师遗落的地图标记了水渠泵房、王家档案馆和悬根庭院。它们上方，宫殿核心燃烧着黑光。国王仍活着，但城外无人知道维兰为何留下他。");
            Exit(()=>G.HasFlag("tutorial.drive")&&G.HasFlag("tutorial.bridge"));
        }
        void Waterway()
        {
            ObjectiveEnglish="Read the water marks, restore the canal flow, and ride the reopened transport route.";ObjectiveChinese="观察水位刻度，恢复水渠流向，重新开启运输路线。";
            hintsEn=new[]{"The dry basin and the worker's record show where water was diverted.","Opening intake while the palace waste line is open drains everything. Stabilize the regulator before operating the valves.","Push the obstruction with Stone and freeze the aligned regulator with Iris, or use Trace inside the pump room. Close PALACE DRAIN, then open PUBLIC INTAKE. Flora can reach the stranded residents."};
            hintsZh=new[]{"干涸水池和工人的记录说明水被引向了哪里。","宫殿排水口开启时打开进水阀，只会继续流失。操作阀门前先稳定调节器。","Stone 推开阻水石，Iris 冻结对准的闸轮；或 Trace 进入泵房。先关闭宫殿排水口，再开启公共进水阀。Flora 可抵达受困居民处。"};
            Floor(4,20);Floor(36,40);
            Note("water.witness",new Vector3(-5,0,1),"Canal worker: 'They told us drought had emptied the basin. But the high-water stain is fresh on the palace drain. Close that theft before you let the river back in.'","水渠工人：他们说干旱让池子见底。可宫殿排水道的高水位痕迹还是新的。重新引水之前，先堵住这条偷水的路。");
            Note("water.audit",new Vector3(6,0,4),"Pump audit: the public wheel stopped when the palace intake doubled. A second meter reads ROOT RESERVE, not rainfall. Someone has renamed living energy as water supply.","泵房审计：宫殿取用翻倍时，公共水轮停转。第二只计量器标着“根系储量”，而非降水量。有人把活体能量改名成了供水。",true);
            var weight=Weight("water.obstruction",new Vector3(-5,0,7),new Vector3(-5,0,10));var rotor=Rotor("water.regulator",new Vector3(-1,0,8),25);
            SideRoom("water.bypass",new Vector3(8,0,8),()=>{G.SetFlag("water.manual");G.Notify("The bypass holds the regulator. The two public valves can now be sequenced.","旁路保持了调节器，现可按顺序操作两个公共阀门。");},"PUMP BYPASS","泵房旁路");
            var seq=new GameObject("Canal hydraulic order").AddComponent<KingdomSequence>();seq.transform.SetParent(root);seq.SolvedFlag="water.flow";seq.TokensEn=new[]{"PUBLIC INTAKE","PALACE DRAIN"};seq.TokensZh=new[]{"公共进水阀","宫殿排水口"};seq.Answer=new[]{1,0};
            seq.Requirement=()=>G.HasFlag("water.regulated")||G.HasFlag("water.manual");
            updates.Add(()=>{if(weight.AtEnd&&rotor.Frozen&&rotor.Aligned)G.SetFlag("water.regulated");});
            seq.Solved=()=>{G.AddCoins(40,"water.flow.reward");G.AddJournal("water.restored","The restored flow now drives public transport, not the palace drain.","恢复的水流重新驱动公共运输，而非流入宫殿排水道。");G.Checkpoint(new Vector3(0,.15f,11));};
            Switch("water.intake",new Vector3(-4,0,12),"PUBLIC INTAKE","公共进水阀",()=>seq.Choose(0),"SluiceWheel");
            Switch("water.drain",new Vector3(3,0,12),"PALACE DRAIN","宫殿排水口",()=>seq.Choose(1),"SluiceWheel");
            var water=Model("FloorTile",new Vector3(0,-2,15),new Vector3(6,.2f,.5f));var waterMat=TransientMaterial(false);waterMat.SetColor("_BaseColor",new Color(.12f,.45f,.52f));foreach(var r in water.GetComponentsInChildren<Renderer>())r.sharedMaterial=waterMat;
            var transport=Model("MovingPlatform",new Vector3(0,0,15),new Vector3(2,1,1));var tc=transport.AddComponent<BoxCollider>();tc.size=new Vector3(2,.3f,2);tc.center=new Vector3(0,-.1f,0);transport.SetActive(G.HasFlag("water.flow"));
            updates.Add(()=>{bool flow=G.HasFlag("water.flow");water.transform.position=Vector3.MoveTowards(water.transform.position,new Vector3(0,flow?-.45f:-2,15),Time.deltaTime*.8f);transport.SetActive(flow);});
            Gate("water.transport",13.8f,()=>G.HasFlag("water.flow"));
            Floor(25,7,4,5,-8);Ladder("water.rescue.ladder",new Vector3(-8,0,21),new Vector3(-8,4.15f,21));
            var resident=Note("water.resident",new Vector3(-8,4,25),"Rescued family: 'We will carry your warning to the lower wards. If the palace falls, we will be ready to help people leave the control wards.'","获救的家庭：我们会把你的警告带到下城区。宫殿倒下时，我们会帮助人们离开控制区。",false,"Resident");resident.Rescue=true;
            EnemySpawn("water.chaser",new Vector3(-4,0,31),0);EnemySpawn("water.ranger",new Vector3(5,0,36),1);EnemySpawn("water.patrol",new Vector3(-6,0,42),4);
            Checkpoint("water.crossed",new Vector3(0,.15f,21));Exit(()=>G.HasFlag("water.flow"));
        }
        void Archive()
        {
            ObjectiveEnglish="Restore the light circuit and reconstruct the erased chronology from two records.";ObjectiveChinese="恢复光路，结合两处记录复原被删去的历史。";
            hintsEn=new[]{"One record describes what existed first; another says what the crown ordered erased.","The roots existed before the crown. Veylan's chains came after the royal cover-up. The mirror needs a clear, stable beam.","Stone moves the column; Iris freezes the mirror at the upper notch. Read Halo's erased testimony and the witness note. Press ROOT, CROWN, CHAIN. Trace or Flora can recover the optional original page."};
            hintsZh=new[]{"一处记录讲述最早的事物，另一处说明王室下令擦去了什么。","根系早于王冠，维兰的锁链晚于王室的隐瞒。镜面需要无遮挡且稳定的光束。","Stone 推开石柱，Iris 在上方凹口冻结镜面。用 Halo 阅读隐去的证词并对照另一处记录，依次选择根系、王冠、锁链。Trace 或 Flora 可取得原始缺页。"};
            Floor(25,62);
            Note("archive.recordA",new Vector3(-7,0,2),"Witness: 'Before any king wore a crown, the roots carried light beneath Aetherlan. The first core borrowed their breath; the court later called it an eternal gift.'","见证记录：在第一位国王戴上王冠之前，根系就已在艾瑟兰地下传递光明。最初的核心借取它们的呼吸，后来王室把它称作永恒恩赐。");
            Note("archive.recordB",new Vector3(5,0,4),"Erased decree, signed by the king: 'Remove all references to exhausted roots.' A later military seal reads: 'Veylan: replace the crown's silence with obedience.' Neither ruler ended the extraction.","隐去的敕令有国王签名：“删除一切关于根系枯竭的记录。”后来的军方印章写着：“维兰：以服从替代王冠的沉默。”两位统治者都没有停止抽取。",true);
            var column=Weight("archive.column",new Vector3(-4,0,8),new Vector3(-4,0,11));var mirror=Rotor("archive.mirror",new Vector3(0,0,8),32);
            updates.Add(()=>{if(column.AtEnd&&mirror.Frozen&&mirror.Aligned)G.SetFlag("archive.beam");});
            var beam=new GameObject("Archive beam").AddComponent<LineRenderer>();beam.transform.SetParent(root);beam.positionCount=2;beam.SetPositions(new[]{new Vector3(-4,1,8),new Vector3(4,1,8)});beam.startWidth=beam.endWidth=.08f;beam.sharedMaterial=TransientMaterial(true);beam.sharedMaterial.color=Gold;updates.Add(()=>beam.enabled=G.HasFlag("archive.beam"));
            var seq=new GameObject("Archive chronology").AddComponent<KingdomSequence>();seq.transform.SetParent(root);seq.SolvedFlag="archive.truth";seq.Answer=new[]{0,1,2};seq.TokensEn=new[]{"ROOT","CROWN","CHAIN"};seq.TokensZh=new[]{"根系","王冠","锁链"};seq.Requirement=()=>G.HasFlag("archive.beam");
            seq.Solved=()=>{G.AddCoins(45,"archive.truth.reward");G.AddJournal("archive.public_truth","FACT: the king approved concealment of extraction. Veylan exposed it but continued the harm to control the population. The original documents can now be carried to the palace.","事实：国王批准隐瞒抽取代价。维兰揭露真相，却继续伤害根系以控制人民。原始记录现在可以带往宫殿。");G.Checkpoint(new Vector3(0,.15f,11));};
            for(int i=0;i<3;i++){int token=i;Switch("archive.token"+i,new Vector3(-5+i*5,0,12),seq.TokensEn[i],seq.TokensZh[i],()=>seq.Choose(token),"SymbolTablet");}
            Gate("archive.door",15,()=>G.HasFlag("archive.truth"));
            SideRoom("archive.original",new Vector3(8,0,24),()=>{G.SetFlag("archive.original");G.AddCoins(35,"archive.original.reward");G.AddJournal("archive.original.note","The intact extraction ledger names every displaced district. Publishing it will prevent the court from rewriting the story again.","完整的抽取账册记载了每个被迫迁离的地区。公开它，才能阻止王室再次改写历史。");G.Notify("The intact ledger is secured.","完整账册已取得。");},"SECURE ORIGINAL LEDGER","取得原始账册");
            // Second route to the same optional evidence: climb above the partition and drop inside.
            Floor(24,5,4,5,8);Ladder("archive.ladder",new Vector3(8,0,21),new Vector3(8,4.15f,21));
            Switch("archive.highcopy",new Vector3(8,4,24),"ARCHIVIST'S DUPLICATE","档案员的备份",()=>{G.SetFlag("archive.original");G.AddCoins(35,"archive.original.reward");G.AddJournal("archive.original.note","The archivist's duplicate preserves the districts erased from the royal ledger.","档案员的备份保留了被王室账册抹除的地区。");G.Notify("The duplicate preserves the missing evidence.","备份保住了缺失的证据。");},"Bookshelf");
            EnemySpawn("archive.guard",new Vector3(-3,0,32),2);var turret=KingdomEnemy.Create("archive.turret",new Vector3(6,0,36),EnemyKind.Turret);turret.transform.SetParent(root);turret.PowerFlag="archive.truth";
            Checkpoint("archive.crossed",new Vector3(0,.15f,20));Exit(()=>G.HasFlag("archive.truth"));
        }
        void Roots()
        {
            ObjectiveEnglish="Isolate the poisoned drain, reconnect living roots, and reach the palace terraces.";ObjectiveChinese="隔离污染排流，重新连接活根，抵达宫殿高台。";
            hintsEn=new[]{"The scarred drain drinks from both branches. Healthy veins run upward, toward the garden.","Pressure must be released before growth. Either move the crushing weight or operate the valve beyond the shadow seam. Connect only the upper branch.","Read the vein record with Halo. Stone pushes the weight, or Trace opens the internal relief. Set the router to UPPER ROOT, shut the POISON DRAIN, then Flora grows both crossings. Freeze the second wheel before locking its safety catch."};
            hintsZh=new[]{"受伤的排流口同时抽取两条根系。健康脉络向上延伸，通往庭院。","生长前必须解除压力：推动压根重物，或影穿到另一侧操作泄压阀。只连接上方枝路。","用 Halo 阅读根脉记录。Stone 推重物或 Trace 打开内部泄压阀。路由设为上层根系，关闭污染排流，Flora 生长两处通路。冻结第二只轮盘后锁定安全扣。"};
            Floor(4,20);Floor(26,16);Floor(47,18);
            Note("roots.veins",new Vector3(-6,0,3),"Botanical diagram: healthy veins branch upward into leaf-shaped cells. The scarred spiral is a drain, not a second source. Feeding both branches will spread the black sap.","植物图谱：健康脉络向上分枝，进入叶形细胞。带伤的螺旋是排流口，不是第二个源头。同时供给两路会扩散黑色汁液。",true);
            var weight=Weight("roots.pressure",new Vector3(-5,0,7),new Vector3(-5,0,10));
            SideRoom("roots.relief",new Vector3(8,0,8),()=>{G.SetFlag("roots.relief");G.Notify("Internal pressure released. The roots can carry new growth.","内部压力已释放，根系可以承受新的生长。");},"INTERNAL RELIEF","内部泄压");
            int route=(int)G.GetNumber("roots.route",0);bool isolated=G.HasFlag("roots.isolated");
            var routeLabel=Switch("roots.router",new Vector3(-1,0,10),"ROOT ROUTER","根系路由",()=>{route=1-route;G.SetNumber("roots.route",route);G.Notify(route==1?"Routing to the upward leaf branch.":"Routing to the scarred spiral drain.",route==1?"连接到向上的叶形分枝。":"连接到受伤的螺旋排流。");},"RootNode");
            Switch("roots.isolate",new Vector3(4,0,10),"POISON DRAIN","污染排流",()=>{isolated=!isolated;G.SetFlag("roots.isolated",isolated);G.Notify(isolated?"The poisoned drain is isolated.":"The poisoned drain is open again.",isolated?"污染排流已隔离。":"污染排流重新开启。");},"SluiceWheel");
            var b1=Bridge("roots.bridge1",new Vector3(0,0,13),14,4,()=>route==1&&isolated&&(weight.AtEnd||G.HasFlag("roots.relief")));
            b1.RequirementEn="Roots resist: check the pressure, the upward branch, and the poisoned drain.";b1.RequirementZh="根系无法生长：检查压力、上层枝路和污染排流。";
            var healthy=Model("RootNode",new Vector3(-3,0,20),Vector3.one*1.5f);updates.Add(()=>{if(b1.Built){G.SetFlag("roots.restored");healthy.transform.localScale=Vector3.Lerp(healthy.transform.localScale,Vector3.one*2,Time.deltaTime);}});
            Checkpoint("roots.crossed1",new Vector3(0,.15f,21));
            Floor(25,6,4,5,-8);Ladder("roots.rescue.ladder",new Vector3(-8,0,21.5f),new Vector3(-8,4.15f,21.5f));
            var rescue=Note("roots.residents",new Vector3(-8,4,25),"Garden refugees: 'The roots kept us alive. We will tend them when the core goes quiet. Sen is at the palace gate; he has been trying to undo his work.'","庭院难民：根系让我们活到现在。核心沉寂以后，我们会照看它们。森导师在宫殿门口，他一直想补救自己做过的事。",false,"Resident");rescue.Rescue=true;
            EnemySpawn("roots.thorn",new Vector3(5,0,26),5);EnemySpawn("roots.charger",new Vector3(-3,0,29),3);
            var rotor=Rotor("roots.safetywheel",new Vector3(-2,0,31),24);
            Switch("roots.catch",new Vector3(2,0,31),"SAFETY CATCH","安全锁扣",()=>{if(rotor.Frozen&&rotor.Aligned){G.SetFlag("roots.catch");G.Notify("The arbor is locked. The final span can grow safely.","支架已锁定，最后一段藤桥可以安全生长。");}else G.Notify("Freeze the split mark at its notch before closing the catch.","闭合锁扣前，在凹口处冻结断线标记。");},"Counterweight");
            Bridge("roots.bridge2",new Vector3(0,0,33),34,4,()=>G.HasFlag("roots.catch"));
            Checkpoint("roots.crossed2",new Vector3(0,.15f,41));Exit(()=>G.HasFlag("roots.bridge1")&&G.HasFlag("roots.bridge2"));
        }
        void Palace()
        {
            ObjectiveEnglish="Divert the defense grid or break the guard line. Find Sen and enter the throne hall.";ObjectiveChinese="改接防御电网或突破守卫防线，找到森导师，进入王座大厅。";
            hintsEn=new[]{"Two towers share a source. The thick line feeds cannons; the hollow-ring line dumps excess power.","A stable relay can divert the source. Moving the counterweight also creates cover. The shadow chamber contains an internal isolator.","Select HOLLOW RING, push the weight, freeze the aligned relay, then close DIVERSION. Or use Trace: disconnect the cannon bus before ground discharge. Turning off defense saves a difficult fight, but defeating all three field guards also opens the gate."};
            hintsZh=new[]{"两座塔共用一个源头。粗线供给炮台，空心环线路用于释放多余能量。","稳定中继器后可改接供能。移动配重也能形成掩体，影缝后的房间有内部隔离器。","选择空心环，推动配重，冻结对准的中继器，再闭合分流。也可用 Trace 先断开炮台母线再接地。关闭防御可降低难度，但击败三名阵地守卫同样能开门。"};
            Floor(25,62);
            Note("palace.grid",new Vector3(-6,0,2),"Grid legend: solid crowns feed weapons. Hollow rings lead to the grounded reservoir. The second crown line is a decoy alarm, not an alternative exit.","电网图例：实心王冠通向武器，空心环通往接地储能器。第二条王冠线路是诱饵警报，不是另一条出口。",true);
            var weight=Weight("palace.cover",new Vector3(-4,0,7),new Vector3(-4,0,10));var relay=Rotor("palace.relay",new Vector3(0,0,8),30);
            int channel=(int)G.GetNumber("palace.channel",0);
            Switch("palace.channel",new Vector3(4,0,8),"CROWN / HOLLOW RING","王冠 / 空心环",()=>{channel=1-channel;G.SetNumber("palace.channel",channel);G.Notify(channel==1?"Hollow-ring discharge route selected.":"Crown cannon route selected.",channel==1?"已选择空心环释放线路。":"已选择王冠炮台线路。");},"PowerPylon");
            Switch("palace.divert",new Vector3(0,0,12),"CLOSE DIVERSION","闭合分流",()=>{if(channel==1&&weight.AtEnd&&relay.Frozen&&relay.Aligned)CompletePuzzle("palace.power_cut",new Vector3(0,.15f,15),"The cannon bus is grounded. Defenses fall silent; the gate motor is released.","炮台母线已接地。防御停止，城门电机解除锁定。");else G.Notify("The source cannot hold the selected route. Check the rail weight, dial notch, and hollow-ring destination.","源头无法保持选定线路。检查配重、转盘凹口和空心环终点。");});
            int sideStep=0;SideRoom("palace.internal",new Vector3(8,0,13),()=>{if(sideStep==0){sideStep=1;G.Notify("Cannon bus isolated. Operate again to discharge to ground.","炮台母线已隔离，再次操作释放到地面。");}else CompletePuzzle("palace.power_cut",new Vector3(0,.15f,15),"Internal isolator grounded the cannon network.","内部隔离器已让炮台网络接地。");},"ISOLATE / DISCHARGE","隔离 / 接地");
            var turret=KingdomEnemy.Create("palace.turret",new Vector3(7,0,27),EnemyKind.Turret);turret.transform.SetParent(root);turret.PowerFlag="palace.power_cut";
            EnemySpawn("palace.guard1",new Vector3(-3,0,26),2);EnemySpawn("palace.guard2",new Vector3(3,0,32),1);EnemySpawn("palace.guard3",new Vector3(-4,0,36),3);
            Func<bool> cleared=()=>G.HasFlag("palace.power_cut")||(G.HasFlag("killed.palace.guard1")&&G.HasFlag("killed.palace.guard2")&&G.HasFlag("killed.palace.guard3"));
            Gate("palace.hall",40,cleared);
            // Optional plant-built high route gives a safe sightline and a valuable refugee cache.
            Floor(26,7,4,4,-8);Ladder("palace.ladder",new Vector3(-8,0,22),new Vector3(-8,4.15f,22));Coin("palace.highcache",new Vector3(-8,4,26),40);
            var sen=Note("palace.mentor",new Vector3(4,0,46),"Sen: 'I signed the false maintenance reports. The king ordered silence; I obeyed. Veylan knows your mark can stabilize the core. Do not give it to him. Save the king, then end the extraction — even if he begs you to preserve it.'","森：我签了伪造的维修报告。国王命令沉默，我服从了。维兰知道你的印记可以稳定核心。不要交给他。救出国王，然后终止抽取——即使国王恳求你保留它。",false,"Mentor");
            sen.OnRead=()=>G.SetFlag("mentor.found");Checkpoint("palace.cleared",new Vector3(0,.15f,44));Exit(cleared);
        }
        void Throne()
        {
            ObjectiveEnglish="Defeat Veylan, sever the shield supply, then shut down extraction and free the king.";ObjectiveChinese="击败维兰，切断护盾供能，再终止抽取并解救国王。";
            hintsEn=new[]{"The supply diagram is visible before combat. The shield returns stolen life to Veylan through a ring circuit.","When the shield engages, isolate its supply. One route uses the familiar weight and frozen dial; the shadow service route has a two-step isolator.","At the shield phase, move the left counterweight and freeze its aligned rotor, then use CUT SUPPLY. Or Trace enters the right room: isolate first, discharge second. Defeat Veylan, use the core, then speak to the king."};
            hintsZh=new[]{"供能图在开战前就可观察。护盾通过环形回路将偷取的生命输送给维兰。","护盾启动后，隔离其供能。一路利用熟悉的配重和冻结转盘，另一路是影缝后两步操作的隔离器。","护盾阶段将左侧配重推到位，冻结对准的转盘，再操作切断供能。或 Trace 进右侧房间：先隔离，再释放。击败维兰后操作核心，再与国王交谈。"};
            Floor(25,62);
            Note("boss.diagram",new Vector3(-5,0,2),"Defense schematic: the throne's emergency shield activates after armor failure. The left ring is mechanically locked by a weight and aligned dial. The right service path isolates then discharges the same source. The core's final extraction lever is safe only after Veylan falls.","防御图：王座紧急护盾会在护甲受损后启动。左侧回路由配重与对准的转盘机械锁定。右侧维修通路可先隔离再释放同一源头。维兰倒下后，才可安全操作核心的最终抽取杆。");
            Note("boss.veylan.words",new Vector3(5,0,4),"Veylan: 'The king fed the roots into his lamps and called it peace. I exposed him. Now give me the mark, and I will end disorder.' The diagram shows his control army still drains the very same roots.","维兰：国王把根系喂进灯火，称之为和平。我揭露了他。现在把印记给我，我将终结混乱。旁边的图纸显示，他的控制军团仍在抽取同样的根系。");
            var weight=Weight("boss.weight",new Vector3(-7,0,14),new Vector3(-7,0,17));var rotor=Rotor("boss.rotor",new Vector3(-4,0,16),25);
            Switch("boss.cut",new Vector3(-4,0,20),"CUT SUPPLY","切断供能",()=>
            {
                if(!G.HasFlag("boss.shield_phase")){G.Notify("The emergency circuit is dormant. Its shield has not engaged yet.","紧急回路尚未启动，护盾还没有展开。");return;}
                if(weight.AtEnd&&rotor.Frozen&&rotor.Aligned){G.SetFlag("boss.power_cut");G.Notify("Supply severed. Veylan's shield is gone for good.","供能已切断，维兰的护盾永久失效。");}
                else G.Notify("The live circuit resists. Set the weight and freeze the aligned dial.","带电回路抵抗操作。放好配重，并冻结对准的转盘。");
            });
            int isolated=0;SideRoom("boss.internal",new Vector3(8,0,18),()=>
            {
                if(!G.HasFlag("boss.shield_phase")){G.Notify("Emergency supply is not live yet.","紧急供能尚未启动。");return;}
                if(isolated==0){isolated=1;G.Notify("Shield source isolated. Operate once more to discharge.","护盾源头已隔离，再次操作以释放能量。");}
                else {G.SetFlag("boss.power_cut");G.Notify("Shield supply discharged. Veylan is exposed.","护盾供能已释放，维兰暴露了破绽。");}
            },"ISOLATE / DISCHARGE","隔离 / 释放");
            Model("Throne",new Vector3(0,0,42),Vector3.one*1.7f);Model("Core",new Vector3(0,0,47),Vector3.one*1.7f);
            if(!G.HasFlag("boss.dead"))EnemySpawn("boss.veylan",new Vector3(0,0,28),7);
            Checkpoint("boss.entry",new Vector3(0,.15f,8));
            var core=Switch("boss.shutdown",new Vector3(0,0,45),"STOP EXTRACTION","终止抽取",()=>
            {
                if(!G.HasFlag("boss.dead")){G.Notify("Veylan still controls the core. Defeat him first.","维兰仍控制着核心，先击败他。");return;}
                if(!G.HasFlag("core.stopped")){G.SetFlag("core.stopped");G.AddJournal("core.shutdown","The dark control collapses. The dawn core no longer takes life from the underground network. Lamps go dim, then root-fed lights return on their own terms.","黑暗控制崩溃，晨曦核心不再抽取地下生命网络。灯火一度暗下，随后根系的光按它们自己的节奏重新亮起。");G.Notify("Extraction ended. The king's cell is open.","抽取已终止，国王的牢门打开了。",6);G.Checkpoint(new Vector3(0,.15f,43));}
            },"PowerPylon");
            var king=Note("ending.king",new Vector3(5,0,49),"King: 'You saved my life. You did not save my lie. Publish the records. Sen and I will answer to those who kept this kingdom alive.'","国王：你救了我的命，却没有保住我的谎言。公开记录吧。森和我会向那些真正让王国活着的人负责。",false,"King");
            king.OnRead=()=>{if(G.HasFlag("core.stopped")){G.SetFlag("king.freed");G.CompleteGame();}else G.Notify("The cell remains tied to the extraction circuit. Stop the core first.","牢门仍与抽取回路相连，先关闭核心。");};
            updates.Add(()=>{if(G.HasFlag("core.stopped")){RenderSettings.ambientLight=Color.Lerp(RenderSettings.ambientLight,new Color(.65f,.61f,.5f),Time.deltaTime*.4f);ObjectiveEnglish="Extraction has ended. Speak to the freed king.";ObjectiveChinese="抽取已经终止，与获救的国王交谈。";}else if(G.HasFlag("boss.dead")){ObjectiveEnglish="Veylan is dead. Shut down the dawn core.";ObjectiveChinese="维兰已死，关闭晨曦核心。";}});
        }
    }
}
