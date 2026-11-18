using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace LostKingdom
{
    public static class KingdomEffects
    {
        static readonly Dictionary<string,Material> materials=new Dictionary<string,Material>();
        public static int MaterialCount=>materials.Count;
        public static readonly Color[] Colors={new Color(1,.48f,.12f),new Color(1,.88f,.5f),new Color(.35f,.8f,1),new Color(.38f,.9f,.35f),new Color(.65f,.35f,1)};
        public static Material Material(Color color)
        {
            string key=color.ToString();if(materials.TryGetValue(key,out var found)&&found)return found;
            var shader=Shader.Find("Universal Render Pipeline/Unlit");if(!shader)shader=Shader.Find("Sprites/Default");
            var m=new Material(shader);m.color=color;if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);materials[key]=m;return m;
        }
        public static void FixMaterials(GameObject go)
        {
            KingdomComicStyle.Apply(go,false);
        }
        public static GameObject Model(string name,Transform parent)
        {
            var prefab=Resources.Load<GameObject>("KingdomArt/"+name);
            if(!prefab)prefab=Resources.Load<GameObject>("ShifterArt/"+name);
            if(!prefab){Debug.LogError("Missing Blender asset: "+name);return new GameObject(name+" MISSING ASSET");}
            var go=Object.Instantiate(prefab,parent);go.transform.localPosition=Vector3.zero;
            FixMaterials(go);return go;
        }
        public static Transform Find(Transform root,string name)
        {foreach(var t in root.GetComponentsInChildren<Transform>(true))if(t.name==name||t.name.StartsWith(name+".")||t.name.EndsWith("_"+name))return t;return null;}
        public static LineRenderer Line(string name,Color color,float width=.05f)
        {
            var go=new GameObject(name);var line=go.AddComponent<LineRenderer>();line.sharedMaterial=Material(color);line.startWidth=line.endWidth=width;line.useWorldSpace=true;return line;
        }
        public static void Circle(LineRenderer line,Vector3 center,float radius,int count=48)
        {line.loop=true;line.positionCount=count;for(int i=0;i<count;i++){float a=i*Mathf.PI*2/count;line.SetPosition(i,center+new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));}}
        public static void Arc(LineRenderer line,Vector3 center,Vector3 direction,float radius,float degrees)
        {
            line.loop=true;line.positionCount=27;line.SetPosition(0,center);
            for(int i=0;i<25;i++)line.SetPosition(i+1,center+Quaternion.AngleAxis(-degrees*.5f+i*degrees/24,Vector3.up)*direction*radius);
            line.SetPosition(26,center);
        }
        public static void Burst(Vector3 point,Color color,float radius=.8f,float life=.25f)
        {
            var go=new GameObject("Comic impact");go.transform.position=point;
            var effect=go.AddComponent<KingdomPulse>();effect.Color=color;effect.Radius=radius;effect.Life=life;
        }
        public static void Beam(Vector3 start,Vector3 end,Color color,float width=.14f,float life=.2f)
        {var lr=Line("Element stroke",color,width);lr.positionCount=2;lr.SetPosition(0,start);lr.SetPosition(1,end);Object.Destroy(lr.gameObject,life);}
    }
    public sealed class KingdomPulse:MonoBehaviour
    {
        public Color Color;public float Radius=1,Life=.3f;float age;LineRenderer line;
        void Start(){line=KingdomEffects.Line("Impact ring",Color,.09f);line.transform.SetParent(transform);}
        void Update(){age+=Time.deltaTime;KingdomEffects.Circle(line,transform.position+Vector3.up*.05f,Radius*Mathf.Clamp01(age/Life));line.startWidth=line.endWidth=.12f*(1-age/Life);if(age>=Life)Destroy(gameObject);}
    }
    public sealed class KingdomCamera:MonoBehaviour
    {
        public Transform Target;public float ShakeAmount=1;float trauma;Vector3 smooth;
        public static Quaternion ViewRotation=>Quaternion.Euler(KingdomBalance.Active.CameraPitch,0,0);
        readonly Dictionary<Renderer,UnityEngine.Rendering.ShadowCastingMode> hidden=new Dictionary<Renderer,UnityEngine.Rendering.ShadowCastingMode>();
        void Awake(){var c=GetComponent<Camera>();c.orthographic=true;c.orthographicSize=KingdomBalance.Active.OrthographicSize;c.clearFlags=CameraClearFlags.SolidColor;c.nearClipPlane=.15f;c.farClipPlane=180;c.backgroundColor=new Color(.035f,.043f,.065f);}
        public void Shake(float amount){trauma=Mathf.Min(.25f,trauma+amount);}
        void LateUpdate()
        {
            if(!Target)return;ShakeAmount=GameRoot.Instance?GameRoot.Instance.Shake:KingdomBalance.Active.DefaultShake;
            Vector3 aim=Target.position+Vector3.up*.9f;Vector3 goal=aim-ViewRotation*Vector3.forward*KingdomBalance.Active.CameraDistance;
            if(smooth==Vector3.zero)smooth=goal;smooth=Vector3.Lerp(smooth,goal,1-Mathf.Exp(-KingdomBalance.Active.CameraFollowSpeed*Time.unscaledDeltaTime));
            transform.SetPositionAndRotation(smooth+Random.insideUnitSphere*(trauma*ShakeAmount),ViewRotation);trauma=Mathf.MoveTowards(trauma,0,Time.deltaTime*1.5f);
            foreach(var item in hidden)if(item.Key)item.Key.shadowCastingMode=item.Value;hidden.Clear();
            foreach(var hit in Physics.RaycastAll(transform.position,(aim-transform.position).normalized,Vector3.Distance(aim,transform.position)-1,~0,QueryTriggerInteraction.Ignore))
            {
                if(hit.collider.GetComponentInParent<HeroController>()||hit.collider.GetComponentInParent<KingdomEnemy>())continue;
                if(hit.collider.bounds.size.y<2.5f)continue;
                foreach(var r in hit.collider.GetComponentsInChildren<Renderer>()){if(!hidden.ContainsKey(r))hidden.Add(r,r.shadowCastingMode);r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly;}
            }
        }
        void OnDisable(){foreach(var item in hidden)if(item.Key)item.Key.shadowCastingMode=item.Value;hidden.Clear();}
    }
}
