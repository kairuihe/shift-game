using System.Collections.Generic;
using UnityEngine;

namespace ShifterGame
{
    /// <summary>The king's canal, linked aqueducts and a working undershot mill.</summary>
    public sealed class RoyalWaterworksArt : MonoBehaviour
    {
        readonly List<Object> assets = new List<Object>();
        [SerializeField] List<Transform> rotors = new List<Transform>();
        Material limestone, pale, blueStone, dark, bronze, gold, river, dregs, foam;
        [SerializeField] Transform waterline, discharge, gate;
        [SerializeField] Vector3 gateClosed;
        float flow, rotorAngle;
        bool restored;

        public static RoyalWaterworksArt Create(Transform parent, float channelX, float nearZ, float farZ, float arenaHalfWidth)
        {
            var existing = parent.Find("Royal headworks and high aqueduct");
            if (existing && existing.TryGetComponent<RoyalWaterworksArt>(out var baked)) return baked;
            var root = Child(parent, "Royal headworks and high aqueduct");
            var art = root.gameObject.AddComponent<RoyalWaterworksArt>();
            art.Build(channelX, nearZ, farZ, arenaHalfWidth);
            return art;
        }

        void Awake()
        {
            if (waterline && discharge) ApplyFlow();
        }

        public void SetFlow(bool enabled)
        {
            restored = enabled;
        }

        static Transform Child(Transform parent, string label)
        {
            var child = new GameObject(label).transform;
            child.SetParent(parent, false);
            return child;
        }

        Material Surface(string label, Color32 tint, bool current = false)
        {
            Shader shader = current ? Resources.Load<Shader>("Shifter/Print/CanalFlow") : Shader.Find("Shifter/Etched Surface");
            if (!shader) shader = Shader.Find("Universal Render Pipeline/Lit");
            var material = new Material(shader) { name = label };
            material.SetColor("_BaseColor", tint);
            if (material.HasProperty("_PrintMarks")) material.SetFloat("_PrintMarks", .37f);
            assets.Add(material);
            return material;
        }

        void Build(float channelX, float near, float far, float halfWidth)
        {
            limestone = Surface("Aqueduct · sandstone", new Color32(213,181,139,255));
            pale = Surface("Aqueduct · cornice", new Color32(241,215,171,255));
            blueStone = Surface("Aqueduct · tide-stained slate", new Color32(102,130,135,255));
            dark = Surface("Aqueduct · deep reveals", new Color32(47,65,71,255));
            bronze = Surface("Aqueduct · aged copper", new Color32(160,103,62,255));
            gold = Surface("Aqueduct · imperial brass", new Color32(221,171,88,255));
            dregs = Surface("Canal · exposed clay", new Color32(156,126,99,255));
            river = Surface("Canal · restored water", new Color32(65,163,162,255), true);
            foam = Surface("Canal · spillway foam", new Color32(177,229,208,255));

            const float crossingNear = 18f, crossingFar = 25.5f;
            var works = new ShifterMasonry();
            var wet = new ShifterMasonry();
            float left = channelX - 1.5f, right = channelX + 1.5f;
            float terminal = far + 2.5f;
            // The entire district occupies a low alluvial valley. Its floor grounds the arcade
            // piers and side platforms while leaving the depressed dry/wet reaches unobstructed.
            works.Box(dregs, 0, -3.83f, (near+far)*.5f, 113f, 3.96f, far-near+89f);
            float curtainZ = far+14f;
            works.Box(blueStone, 0, .54f, curtainZ, 49f, 4.94f, 2.5f);
            works.Box(pale, 0, 3.03f, curtainZ, 49.4f, .27f, 2.74f);
            for(int i=-13; i<=13; i++)
                works.Box(limestone, i*1.73f, 3.50f, curtainZ-.73f, 1.04f, .81f, .66f);
            // The cistern throat stays visible through the raised gate and feeds the overfall.
            works.Box(blueStone,0,-.85f,terminal+3.9f,4.6f,1.30f,5.42f);
            wet.Box(river,0,-.055f,terminal+3.55f,3.33f,.09f,5.75f);
            for(int i=-1;i<=1;i+=2)
                works.Box(limestone,i*1.95f,.18f,terminal+3.55f,.46f,.82f,5.75f);
            Reach(works, wet, left, right, near - 3f, terminal + .65f);
            Reach(works, wet, -halfWidth - 1.0f, left, crossingNear, crossingFar);
            Reach(works, wet, -4.3f, left, far + .45f, terminal + .65f);
            Bank(works, left, near - 3f, crossingNear, -.31f);
            Bank(works, left, crossingFar, far + .43f, -.31f);
            Bank(works, right, near - 3f, terminal + .65f, -.04f);
            for (int i = 0; i < 5; i++)
            {
                float z = Mathf.Lerp(near + 4f, far - 3, i / 4f);
                works.Box(blueStone, right - .15f, -.86f, z, .48f, 1.48f, .75f);
                works.Box(dark, right - .4f, -.74f, z, .035f, 1.12f, .26f);
                for (int tick = 0; tick < 5; tick++)
                    works.Box(pale, right - .422f, -1.16f + tick * .196f, z, .015f, .043f, tick % 2 == 0 ? .20f : .10f);
            }
            // An elevated arcade follows each outer bank; stagger the groups to leave views of the landscape.
            float west = -halfWidth - 4.45f;
            Viaduct(works, west + .5f, near + 2.4f, 3, 2.05f, -22f);
            Viaduct(works, west + 1.3f, crossingNear + 1.7f, 2, 2.53f, -28f);
            Viaduct(works, west, far - 14.8f, 3, 2.88f, -21f);
            Viaduct(works, right + 1.05f, near + 17.2f, 3, 1.7f, 24f);
            Viaduct(works, right + 1.18f, far - 20.9f, 3, 2.2f, 19f);
            Viaduct(works, -19.2f, far + 6.7f, 3, 2.1f, 82f);
            Viaduct(works, 4.6f, far + 8.1f, 3, 2.5f, 96f);
            FountainTower(works, -10.1f, far + 11f, 5.3f, 1.65f);
            FountainTower(works, -5.5f, far + 13.3f, 4.3f, 1.0f);
            FountainTower(works, 8.6f, far + 12f, 6.4f, 1.88f);
            FountainTower(works, right + 6.2f, near + 24f, 5.7f, 1.6f);
            FountainTower(works, west - 3.1f, crossingNear+12, 6f, 1.51f);
            // Landing, horizontal mill axle bearings, and buttresses lie outside the player's corridor.
            Mill(works, channelX, near + 14.4f, .90f);
            Mill(works, channelX, far - 10.5f, 1.12f);
            var administration = Child(transform, "Crowned kingfisher sluice");
            administration.localPosition = new Vector3(0, -.18f, terminal + 1.5f);
            administration.localRotation = Quaternion.Euler(0, 180f, 0);
            administration.localScale = Vector3.one * 1.18f;
            var gatehouse = ShifterAssets.Model("RoyalHeadworks", administration);
            if (gatehouse)
            {
                foreach (var part in gatehouse.GetComponentsInChildren<Renderer>())
                    if (part.name == "Sluice leaf") { gate = part.transform; gateClosed = gate.position; break; }
            }
            works.Box(blueStone, 0, -.83f, terminal + 1.28f, 8.38f, 1.46f, 2.3f);
            works.Box(pale, 0, -.18f, terminal + 1.28f, 8.58f, .19f, 2.48f);
            // Two smaller bronze scuppers flank the wide lifting leaf of the three-port headworks.
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*2.95f, z=terminal+.06f;
                works.Box(dark,x,.23f,z,.67f,.78f,.15f);
                Vector3 leftLip=new Vector3(x-.34f,.60f,z-.084f);
                Vector3 rightLip=new Vector3(x+.34f,.60f,z-.084f);
                Vector3 peak=new Vector3(x,.87f,z-.084f);
                works.Triangle(dark,leftLip,peak,rightLip);
                works.Beam(bronze,leftLip+Vector3.down*.74f,leftLip,.11f,.13f);
                works.Beam(bronze,rightLip+Vector3.down*.74f,rightLip,.11f,.13f);
                works.Beam(gold,leftLip,peak,.12f,.14f);
                works.Beam(gold,peak,rightLip,.12f,.14f);
            }
            works.Bake(Child(transform, "Stone arches, cistern and dry canal bed"), assets);
            waterline = Child(transform, "Restored water surface");
            wet.Bake(waterline, assets);
            discharge = Child(transform, "Water pouring from the royal gate");
            discharge.localPosition = new Vector3(0,-1.23f,terminal);
            var falls = new ShifterMasonry();
            // Trace the sheet over the spillway lip, then curve it out from the wall.
            // The two narrow foam streaks follow the same profile, just above the water.
            Spill(falls,-1.52f,1.52f,river,0);
            Spill(falls,-.98f,-.89f,foam,.014f);
            Spill(falls,.69f,.76f,foam,.014f);
            for(int side=-1;side<=1;side+=2)
            {
                float x=side*2.95f;
                Spill(falls,x-.27f,x+.27f,river,0);
                Spill(falls,x-.16f,x-.12f,foam,.014f);
            }
            for(int i=0;i<4;i++)
                falls.Box(foam,-1.09f+i*.73f,.032f,-.51f-(i%2)*.09f,.43f,.026f,.15f);
            falls.Bake(discharge, assets);
            ApplyFlow();
        }

        void Reach(ShifterMasonry dry, ShifterMasonry wet, float x0, float x1, float z0, float z1)
        {
            float cx = (x0 + x1) * .5f, cz = (z0 + z1) * .5f;
            dry.Box(dregs, cx, -1.92f, cz, x1 - x0, .46f, z1 - z0);
            wet.Box(river, cx, -1.26f, cz, x1 - x0, .06f, z1 - z0);
            int count = Mathf.Max(2, Mathf.FloorToInt((z1-z0) / 3.4f));
            for (int i = 0; i < count; i++)
            {
                // Thin branching fissures and occasional fallen voussoirs distinguish the empty bed.
                float z = Mathf.Lerp(z0+.52f, z1-.52f, (i+.36f)/count);
                float x = Mathf.Lerp(x0+.43f, x1-.43f, .22f+Mathf.Repeat(i*.387f+.19f,.56f));
                var p = new Vector3(x, -1.679f, z);
                var q = p + new Vector3(.41f, 0, .28f);
                dry.Beam(blueStone, p, q, .057f, .010f);
                dry.Beam(blueStone, q, q + new Vector3(.39f, 0, -.12f), .052f, .010f);
                dry.Beam(blueStone, q, q + new Vector3(.11f, 0, .28f), .029f, .010f);
                if (i%4 == 0)
                    dry.Box(blueStone, p + Vector3.right*.52f, new Vector3(.48f,.21f,.31f), Quaternion.Euler(0, 22f + 13f*i, 8f));
            }
        }

        void Bank(ShifterMasonry m, float x, float z0, float z1, float top)
        {
            float z = (z0+z1)*.5f, h = 2.05f + top;
            m.Box(blueStone, x, top - h*.5f, z, .42f, h, z1-z0);
            int spans = Mathf.CeilToInt((z1-z0)/4.0f);
            float span = (z1-z0)/spans;
            for(int i=0;i<spans;i++)
                m.Box(pale,x,top,z0+(i+.5f)*span,.49f,.14f,span-.038f);
        }

        void Mill(ShifterMasonry m, float x, float z, float scale)
        {
            var anchor = Child(transform, "Cast bronze undershot wheel");
            anchor.localPosition = new Vector3(x,.05f*scale,z);
            // A bearing on either side of the rim carries the axle through the pier.
            anchor.localRotation = Quaternion.Euler(0,-25f,0);
            anchor.localScale = Vector3.one*scale;
            var spin = Child(anchor,"Wheel axle");
            ShifterAssets.Model("RoyalImpeller",spin);
            rotors.Add(spin);
            var normal = anchor.localRotation*Vector3.forward;
            for(int side=-1;side<=1;side+=2)
            {
                var p = anchor.localPosition+normal*(.78f*scale*side);
                m.Box(blueStone,p.x,p.y-.67f*scale,p.z,.69f*scale,1.77f*scale,.61f*scale);
                m.Box(pale,p.x,p.y+.18f*scale,p.z,.78f*scale,.19f*scale,.7f*scale);
                m.Box(bronze,p.x,p.y+.29f*scale,p.z,.35f*scale,.1f*scale,.34f*scale);
            }
        }

        void Viaduct(ShifterMasonry m,float x,float zStart,int spans,float springY,float yaw)
        {
            const float pitch=5.0f, inner=1.96f, outer=2.38f, thickness=1.03f;
            Vector3 origin = new Vector3(x,0,zStart);
            Quaternion orientation = Quaternion.Euler(0,yaw,0);
            Vector3 Point(float lx,float ly,float lz) => origin+orientation*new Vector3(lx,ly,lz);
            void Box(Material mat,float lx,float y,float lz,float w,float h,float d)
                => m.Box(mat,Point(lx,y,lz),new Vector3(w,h,d),orientation);
            for(int bay=0;bay<=spans;bay++)
            {
                float z=bay*pitch;
                Box(blueStone,0,-.56f,z,1.64f,2.6f,1.39f);
                Box(limestone,0,springY*.5f,z,1.19f,springY,1.13f);
                Box(pale,0,springY-.035f,z,1.44f,.23f,1.30f);
                if(bay==spans)break;
                for (int s=0;s<11;s++)
                {
                    float a=s*Mathf.PI/11+.009f, b=(s+1)*Mathf.PI/11-.009f;
                    float mid=z+pitch*.5f;
                    Vector3 Arc(float t,float radius,float side) =>
                        Point(side*thickness*.5f,springY+Mathf.Sin(t)*radius,mid+Mathf.Cos(t)*radius);
                    var p=Arc(a,inner,-1);var q=Arc(a,outer,-1);var r=Arc(b,outer,-1);var u=Arc(b,inner,-1);
                    var dx=orientation*Vector3.right*thickness;
                    var stone=s==5?pale:limestone;
                    m.Quad(stone,p,q,r,u);m.Quad(stone,p+dx,u+dx,r+dx,q+dx);
                    m.Quad(stone,p,p+dx,q+dx,q);m.Quad(stone,q,q+dx,r+dx,r);
                    m.Quad(stone,r,r+dx,u+dx,u);m.Quad(blueStone,u,u+dx,p+dx,p);
                }
                // The load-bearing spandrel is infilled above each haunch; the opening remains clear.
                for(int side=-1;side<=1;side+=2)
                {
                    float edge=z+pitch*.5f+side*2.19f;
                    Box(limestone,0,springY+1.64f,edge,.96f,1.38f,.60f);
                    Box(limestone,0,springY+2.06f,edge-side*.50f,.96f,.54f,.55f);
                }
                Box(blueStone,0,springY+outer+.035f,z+pitch*.5f,1.37f,.18f,pitch);
                Box(pale,0,springY+outer+.19f,z+pitch*.5f,1.49f,.19f,pitch-.022f);
                Box(limestone,.45f,springY+outer+.4f,z+pitch*.5f,.21f,.33f,pitch);
                Box(limestone,-.45f,springY+outer+.4f,z+pitch*.5f,.21f,.33f,pitch);
            }
        }

        void FountainTower(ShifterMasonry m,float x,float z,float h,float radius)
        {
            var p=new Vector3(x,-1.8f,z);
            m.Column(blueStone,p,radius*1.16f,radius,h+1.8f,8);
            m.Column(pale,new Vector3(x,h-.25f,z),radius*1.14f,radius*1.27f,.25f,8);
            m.Column(limestone,new Vector3(x,h,z),radius*1.06f,radius*.98f,1.18f,8);
            m.Box(dark,x,h+.57f,z-radius*.91f,.22f,.85f,.04f);
            m.Column(bronze,new Vector3(x,h+1.14f,z),radius*1.23f,radius*1.19f,.14f,8);
            m.Column(blueStone,new Vector3(x,h+1.28f,z),radius*1.17f,radius*.16f,radius*1.31f,8);
            m.Column(gold,new Vector3(x,h+1.28f+radius*1.31f,z),radius*.17f,0,.70f,8);
        }

        static void Spill(ShifterMasonry m,float left,float right,Material mat,float offset)
        {
            // Profile is (distance forward from gate, height above basin); the lower lip sits over the pool.
            Vector2[] profile = {
                new Vector2(1.3f,1.19f), new Vector2(.37f,1.185f), new Vector2(.055f,1.17f),
                new Vector2(-.12f,1.01f), new Vector2(-.23f,.35f), new Vector2(-.34f,.065f),
                new Vector2(-.60f,.028f)
            };
            Vector3 P(float x,Vector2 k) => new Vector3(x,k.y+offset,k.x-offset);
            for(int i=0;i+1<profile.Length;i++)
                m.Quad(mat,P(left,profile[i]),P(right,profile[i]),P(right,profile[i+1]),P(left,profile[i+1]));
        }

        void ApplyFlow()
        {
            bool visible = flow > 0;
            waterline.gameObject.SetActive(visible);
            discharge.gameObject.SetActive(visible);
            float eased = Mathf.SmoothStep(0,1,flow);
            waterline.localPosition=Vector3.down*((1-eased)*.59f);
            discharge.localScale=new Vector3(1,Mathf.Max(.015f,eased),1);
            if(gate)gate.position=gateClosed+transform.up*(eased*2.66f);
        }

        void Update()
        {
            float target = restored ? 1f : 0f;
            if (flow != target)
            {
                flow = Mathf.MoveTowards(flow, target, Time.deltaTime*.59f);
                ApplyFlow();
            }
            if(flow<=0) return;
            rotorAngle=Mathf.Repeat(rotorAngle+Time.deltaTime*42f*flow,360f);
            for(int i=0;i<rotors.Count;i++)
                rotors[i].localRotation=Quaternion.AngleAxis(rotorAngle,Vector3.forward);
        }

        void OnDestroy()
        {
            foreach(var asset in assets)
            {
                if(!asset)continue;
#if UNITY_EDITOR
                if(UnityEditor.EditorUtility.IsPersistent(asset))continue;
#endif
                if(Application.isPlaying)Destroy(asset);else DestroyImmediate(asset);
            }
        }
    }
}
