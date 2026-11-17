using System.Collections.Generic;
using UnityEngine;

namespace ShiftGame
{
    public static class ShiftVisual
    {
        static readonly Dictionary<int,Material> imported=new Dictionary<int,Material>();
        public static Material Material(Color color,bool unlit=false)
        {
            var shader=Shader.Find(unlit?"Universal Render Pipeline/Unlit":"Universal Render Pipeline/Lit");
            if(!shader)shader=Shader.Find("Standard");
            var m=new Material(shader){color=color};
            if(m.HasProperty("_BaseColor"))m.SetColor("_BaseColor",color);
            if(m.HasProperty("_Smoothness"))m.SetFloat("_Smoothness",.28f);
            return m;
        }
        public static GameObject Part(string name,PrimitiveType shape,Transform parent,Vector3 position,Vector3 scale,Color color,bool unlit=false)
        {
            var go=GameObject.CreatePrimitive(shape);go.name=name;
            if(parent)go.transform.SetParent(parent,false);
            go.transform.localPosition=position;go.transform.localScale=scale;
            var collider=go.GetComponent<Collider>();if(collider)Object.Destroy(collider);
            go.GetComponent<Renderer>().sharedMaterial=Material(color,unlit);
            return go;
        }
        public static LineRenderer Line(string name,Transform parent,Color color,float width)
        {
            var go=new GameObject(name);go.transform.SetParent(parent,false);
            var line=go.AddComponent<LineRenderer>();line.useWorldSpace=true;line.startWidth=line.endWidth=width;
            line.sharedMaterial=Material(Color.white,true);line.startColor=line.endColor=color;line.numCapVertices=3;line.numCornerVertices=3;line.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
            return line;
        }
        public static void FixMaterials(GameObject root)
        {
            foreach(var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var materials=renderer.sharedMaterials;
                for(int i=0;i<materials.Length;i++)
                {
                    var old=materials[i];if(!old)continue;
                    if(!imported.TryGetValue(old.GetInstanceID(),out var mapped))
                    {
                        Color c=old.HasProperty("_BaseColor")?old.GetColor("_BaseColor"):old.HasProperty("_Color")?old.color:Color.white;
                        mapped=Material(c);mapped.name=old.name+" URP";imported[old.GetInstanceID()]=mapped;
                    }
                    materials[i]=mapped;
                }
                renderer.sharedMaterials=materials;
            }
        }
        public static void Burst(Vector3 position,Color color,int count)
        {
            for(int i=0;i<count;i++)
            {
                var go=Part("Element spark",PrimitiveType.Sphere,null,position,Vector3.one*Random.Range(.08f,.18f),color,true);
                var fx=go.AddComponent<ShiftSpark>();fx.Velocity=Random.insideUnitSphere*3+Vector3.up*1.8f;fx.Life=Random.Range(.25f,.5f);
            }
        }
        public static void FloatingText(Vector3 position,string content,Color color)
        {
            var go=new GameObject("Combat number");go.transform.position=position;
            var text=go.AddComponent<TextMesh>();text.text=content;text.fontSize=52;text.characterSize=.095f;text.anchor=TextAnchor.MiddleCenter;text.alignment=TextAlignment.Center;text.color=color;
            var font=Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");text.font=font;go.GetComponent<MeshRenderer>().sharedMaterial=font.material;
            go.AddComponent<ShiftNumber>();
        }
        public static void Slash(Vector3 position,Vector3 direction,Color color,float radius,bool heavy)
        {
            var go=new GameObject("Weapon sweep");go.transform.position=position;go.transform.rotation=Quaternion.LookRotation(direction);
            var line=go.AddComponent<LineRenderer>();line.useWorldSpace=false;line.positionCount=28;line.sharedMaterial=Material(color,true);line.startWidth=line.endWidth=heavy?.27f:.08f;
            for(int i=0;i<28;i++){float a=Mathf.Lerp(-75,75,i/27f)*Mathf.Deg2Rad;line.SetPosition(i,new Vector3(Mathf.Sin(a)*radius,Mathf.Sin(i/27f*Mathf.PI)*.15f,Mathf.Cos(a)*radius));}
            if(heavy)
            {
                var inner=Line("Charged sweep core",go.transform,Color.Lerp(color,Color.white,.7f),.07f);inner.useWorldSpace=false;inner.positionCount=28;
                for(int i=0;i<28;i++){float a=Mathf.Lerp(-90,90,i/27f)*Mathf.Deg2Rad;inner.SetPosition(i,new Vector3(Mathf.Sin(a)*radius*.8f,.13f,Mathf.Cos(a)*radius*.8f));}
            }
            var sweep=go.AddComponent<ShiftSweep>();sweep.Duration=heavy?.38f:.16f;
        }
        public static void Shockwave(Vector3 position,Color color,float radius)
        {
            var go=new GameObject("Charged release shockwave");go.transform.position=position;
            var line=Line("Element shock ring",go.transform,color,.075f);line.useWorldSpace=false;line.loop=true;line.positionCount=40;
            for(int i=0;i<40;i++){float a=i/40f*Mathf.PI*2;line.SetPosition(i,new Vector3(Mathf.Cos(a)*radius,0,Mathf.Sin(a)*radius));}
            go.AddComponent<ShiftSweep>().Duration=.32f;
        }
    }
    public sealed class ShiftSpark : MonoBehaviour
    {
        public Vector3 Velocity;public float Life=.4f;
        void Update(){if(Time.timeScale==0)return;Life-=Time.deltaTime;Velocity+=Vector3.down*5f*Time.deltaTime;transform.position+=Velocity*Time.deltaTime;transform.localScale*=Mathf.Exp(-3f*Time.deltaTime);if(Life<=0)Destroy(gameObject);}
    }
    public sealed class ShiftNumber : MonoBehaviour
    {
        float life=.7f;
        void Update(){if(Time.timeScale==0)return;life-=Time.deltaTime;transform.position+=Vector3.up*Time.deltaTime*.9f;if(Camera.main)transform.rotation=Camera.main.transform.rotation;if(life<=0)Destroy(gameObject);}
    }
    public sealed class ShiftSweep : MonoBehaviour
    {
        public float Duration=.18f;
        float age;
        void Update(){if(Time.timeScale==0)return;age+=Time.deltaTime;transform.localScale=Vector3.one*(1+age*1.7f);if(age>=Duration)Destroy(gameObject);}
    }
}
