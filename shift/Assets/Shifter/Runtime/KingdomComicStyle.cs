using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace LostKingdom
{
    /// <summary>Shared pigment materials and single-draw ink hulls; no gameplay colliders.</summary>
    public static class KingdomComicStyle
    {
        static readonly Dictionary<string,Material> pigments=new Dictionary<string,Material>();
        static readonly Dictionary<Mesh,Mesh> inkMeshes=new Dictionary<Mesh,Mesh>();
        static Material ink;
        static Volume volume;
        public static int MaterialCount=>pigments.Count;
        public static int OutlineMeshCount=>inkMeshes.Count;

        public static void Apply(GameObject root,bool environment=true)
        {
            bool paving=root.name.Contains("FloorTile");
            Shader shader=Resources.Load<Shader>("KingdomShaders/KingdomComic");
            if(!shader)shader=Shader.Find("Shifter/Comic Surface");
            if(!shader)return;
            var renderers=root.GetComponentsInChildren<Renderer>(true);
            foreach(var r in renderers)
            {
                if(r is LineRenderer || r is ParticleSystemRenderer || r is TrailRenderer)continue;
                if(r.name.Contains("InkOutline")||r.name=="Comic ink")
                {r.shadowCastingMode=ShadowCastingMode.Off;r.receiveShadows=false;continue;}
                var ms=r.sharedMaterials;
                for(int i=0;i<ms.Length;i++)
                {
                    var source=ms[i];if(!source)continue;
                    if(source.shader==shader)continue;
                    Color c=source.HasProperty("_BaseColor")?source.GetColor("_BaseColor"):source.color;
                    string key=ColorUtility.ToHtmlStringRGBA(c)+(environment?"e":"h")+(paving?"p":"")+source.name;
                    if(!pigments.TryGetValue(key,out var material)||!material)
                    {
                        material=new Material(shader){name="Comic / "+source.name};
                        material.SetColor("_BaseColor",c);
                        material.SetFloat("_Paving",paving?1:0);
                        material.SetFloat("_Hatching",environment?.18f:.1f);
                        material.SetFloat("_Rim",environment?.08f:.35f);
                        string lower=source.name.ToLowerInvariant();
                        if(lower.Contains("glow")||lower.Contains("emiss")||lower.Contains("ember"))material.SetFloat("_Emission",.55f);
                        pigments[key]=material;
                    }
                    ms[i]=material;
                }
                r.sharedMaterials=ms;
                if(environment&&!paving)AddInk(r);
            }
        }

        static void AddInk(Renderer source)
        {
            var filter=source.GetComponent<MeshFilter>();
            if(!filter||!filter.sharedMesh||source.transform.Find("Comic ink"))return;
            Mesh original=filter.sharedMesh;
            if(!original.isReadable)return;
            if(!ink)
            {
                var shader=Resources.Load<Shader>("KingdomShaders/KingdomInk");if(!shader)return;
                ink=new Material(shader){name="Shared silhouette ink"};
                ink.SetColor("_BaseColor",new Color(.008f,.012f,.023f));ink.SetFloat("_Width",1.25f);
            }
            if(!inkMeshes.TryGetValue(original,out var combined)||!combined)
            {
                combined=new Mesh{name=original.name+" / merged ink",indexFormat=original.indexFormat};
                combined.vertices=original.vertices;combined.normals=original.normals;
                combined.triangles=original.triangles;combined.bounds=original.bounds;
                inkMeshes[original]=combined;
            }
            var hull=new GameObject("Comic ink");hull.transform.SetParent(source.transform,false);
            hull.AddComponent<MeshFilter>().sharedMesh=combined;
            var renderer=hull.AddComponent<MeshRenderer>();renderer.sharedMaterial=ink;
            renderer.shadowCastingMode=ShadowCastingMode.Off;renderer.receiveShadows=false;
            renderer.lightProbeUsage=LightProbeUsage.Off;renderer.reflectionProbeUsage=ReflectionProbeUsage.Off;
        }

        public static void SetChapter(int chapter)
        {
            chapter=Mathf.Clamp(chapter,0,5);
            var shadows=new[]{new Color(.65f,.74f,.91f),new Color(.54f,.78f,.91f),new Color(.68f,.67f,.91f),new Color(.56f,.78f,.78f),new Color(.66f,.68f,.88f),new Color(.72f,.59f,.86f)};
            var paper=new[]{new Color(1.16f,1.04f,.86f),new Color(.94f,1.1f,1.12f),new Color(1.05f,1.01f,1.19f),new Color(1.03f,1.15f,.94f),new Color(1.18f,1.02f,.91f),new Color(1.16f,.99f,1.13f)};
            Shader.SetGlobalColor("_KingdomShadowTint",shadows[chapter]);
            Shader.SetGlobalColor("_KingdomPaperTint",paper[chapter]);
            var key=GameObject.Find("Ink & Amber Key");
            if(key&&key.TryGetComponent<Light>(out var sun))
            {
                sun.intensity=1.2f;sun.color=Color.Lerp(Color.white,paper[chapter],.35f);
                sun.shadows=LightShadows.Hard;sun.shadowStrength=.8f;
                sun.transform.rotation=Quaternion.Euler(48,-32,0);
            }
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.5f,.56f,.68f);
            RenderSettings.ambientEquatorColor=shadows[chapter]*.35f;
            RenderSettings.ambientGroundColor=new Color(.13f,.11f,.17f);
            Camera camera=Camera.main;if(!camera)return;
            camera.backgroundColor=Color.Lerp(new Color(.035f,.045f,.075f),shadows[chapter]*.11f,.35f);
            var data=camera.GetUniversalAdditionalCameraData();data.renderPostProcessing=true;
            data.antialiasing=AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            data.antialiasingQuality=AntialiasingQuality.High;
            if(!volume)
            {
                var go=new GameObject("Comic print finishing");volume=go.AddComponent<Volume>();volume.isGlobal=true;volume.priority=20;
                var profile=ScriptableObject.CreateInstance<VolumeProfile>();volume.profile=profile;
                var color=profile.Add<ColorAdjustments>();color.contrast.Override(11);color.saturation.Override(8);
                var bloom=profile.Add<Bloom>();bloom.intensity.Override(.14f);bloom.threshold.Override(1.1f);bloom.scatter.Override(.55f);
                var vignette=profile.Add<Vignette>();vignette.color.Override(new Color(.025f,.035f,.07f));vignette.intensity.Override(.18f);vignette.smoothness.Override(.52f);
                go.AddComponent<KingdomComicProfileLifetime>().Profile=profile;
            }
        }
    }
    sealed class KingdomComicProfileLifetime:MonoBehaviour
    {
        public VolumeProfile Profile;
        void OnDestroy(){if(Profile)Destroy(Profile);}
    }
}
