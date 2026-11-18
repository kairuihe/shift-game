#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object=UnityEngine.Object;

namespace LostKingdom.Editor
{
    /// <summary>Read-only import/runtime-material audit in an isolated preview scene.</summary>
    public static class KingdomArtAudit
    {
        static readonly string[] Names={"Stone","Halo","Iris","Flora","Trace","StoneHammer","HaloStaff","IrisSword","FloraLauncher","TraceGlaive","Chaser","Ranger","Armored","Charger","Veylan","Resident","Mentor","King","Patrol","Thorn","Turret","PushBoulder","Counterweight","StoneColumn","BrokenColumn","OpticalDevice","Mirror","SymbolTablet","FreezeWheel","SluiceWheel","MovingPlatform","GrowthAnchor","VineBridge","VineLadder","ShadowBarrier","FloorTile","WallModule","Archway","Rubble","Bookshelf","Aqueduct","RootNode","PowerPylon","Core","Throne","Banner","Crate","Lantern"};
        static readonly HashSet<string> Rigged=new HashSet<string>{"Stone","Halo","Iris","Flora","Trace","Chaser","Ranger","Armored","Charger","Veylan","Resident","Mentor","King"};
        static readonly string[] Bones={"Root","Spine","Head","ArmR","ArmL","ForearmR","ForearmL","LegR","LegL","ShinR","ShinL","WeaponSocket","BackSocket","FXSocket"};
        static readonly string[] Clips={"idle","run","jump","fall","land","attack","charge_start","charge_loop","charge_release","recover","skill","hit","control","death","climb"};
        [Serializable] public sealed class CheckResult {public string name,details;public bool passed;}
        [Serializable] public sealed class AssetResult
        {
            public string name,loadedName,path,error;public Vector3 rootRotation,boundsCenter,boundsSize;public int renderers,materials,animationClips,skinnedRenderers,rawUnsupportedMaterials;
            public string[] clipNames,missingClips,missingBones,runtimeShaders;public List<CheckResult> checks=new List<CheckResult>();
        }
        [Serializable] public sealed class Report
        {
            public string startedUtc,finishedUtc,status,unityVersion,scope;
            public int expectedAssets,loadedAssets,passed,failed;
            public List<AssetResult> assets=new List<AssetResult>();
        }
        static void Check(Report report,AssetResult asset,string name,bool passed,string details)
        {asset.checks.Add(new CheckResult{name=name,passed=passed,details=details});if(passed)report.passed++;else report.failed++;}
        [MenuItem("SHIFTER/Audit Blender Assets")]
        public static void Run()
        {
            var report=new Report{startedUtc=DateTime.UtcNow.ToString("o"),unityVersion=Application.unityVersion,expectedAssets=Names.Length,scope="Loads all expected FBX assets into an isolated Unity preview scene; checks bounds, skinned bones, authored animation curves, runtime URP material conversion, and portrait import. This is structural import validation; it does not claim a rendered visual inspection."};
            var preview=EditorSceneManager.NewPreviewScene();
            try
            {
                foreach(var name in Names)
                {
                    var a=new AssetResult{name=name};report.assets.Add(a);GameObject instance=null;
                    try
                    {
                        string loadName=name;GameObject prefab=null;
                        if(name=="Veylan") {prefab=Resources.Load<GameObject>("KingdomArt/Virlan");if(prefab)loadName="Virlan";}
                        if(!prefab)prefab=Resources.Load<GameObject>("KingdomArt/"+name);
                        a.loadedName=loadName;
                        Check(report,a,"FBX loads",prefab!=null,"Resources/KingdomArt/"+loadName);
                        if(!prefab)continue;
                        report.loadedAssets++;a.path=AssetDatabase.GetAssetPath(prefab);
                        Check(report,a,"FBX model asset",a.path.EndsWith(".fbx",StringComparison.OrdinalIgnoreCase),a.path);
                        instance=Object.Instantiate(prefab);instance.hideFlags=HideFlags.HideAndDontSave;
                        SceneManager.MoveGameObjectToScene(instance,preview);
                        instance.transform.position=Vector3.zero;
                        foreach(var animator in instance.GetComponentsInChildren<Animator>(true))animator.enabled=false;
                        a.rootRotation=instance.transform.localEulerAngles;
                        var renderers=instance.GetComponentsInChildren<Renderer>(true);a.renderers=renderers.Length;
                        a.skinnedRenderers=renderers.OfType<SkinnedMeshRenderer>().Count();
                        Check(report,a,"render mesh present",renderers.Length>0,"Renderers="+renderers.Length);
                        bool hasBounds=false;Bounds b=new Bounds();
                        foreach(var r in renderers)
                        {
                            // Bounds are measured in the imported orientation, never after resetting FBX root rotation.
                            if(!hasBounds){b=r.bounds;hasBounds=true;}else b.Encapsulate(r.bounds);
                        }
                        a.boundsCenter=b.center;a.boundsSize=b.size;
                        bool finite=hasBounds&&Finite(b.size.x)&&Finite(b.size.y)&&Finite(b.size.z)&&b.size.sqrMagnitude>.001f;
                        Check(report,a,"finite nonempty bounds",finite,"Center="+b.center+" Size="+b.size+" Root="+a.rootRotation);
                        if(Rigged.Contains(name))
                        {
                            // Generous enough for equipped staves/crowns and 15 mm outline extrusion.
                            Check(report,a,"upright metre-scale character",b.size.y>1.45f&&b.size.y<3.6f&&b.size.y>b.size.z*1.25f&&b.min.y>-.12f&&b.min.y<.20f,"MinY="+b.min.y+" Height="+b.size.y+" Depth="+b.size.z);
                            a.missingBones=Bones.Where(n=>KingdomEffects.Find(instance.transform,n)==null).ToArray();
                            Check(report,a,"all 14 rig bones and sockets",a.missingBones.Length==0,string.Join(", ",a.missingBones));
                            bool skin=renderers.OfType<SkinnedMeshRenderer>().Any(r=>r.sharedMesh&&r.bones.Length>=10&&r.sharedMesh.bindposes.Length>=10);
                            Check(report,a,"bound skinned character mesh",skin,"Skinned renderers="+a.skinnedRenderers);
                            var clips=AssetDatabase.LoadAllAssetsAtPath(a.path).OfType<AnimationClip>().Where(c=>!c.name.StartsWith("__preview__")).ToArray();
                            a.animationClips=clips.Length;a.clipNames=clips.Select(c=>c.name).ToArray();
                            a.missingClips=Clips.Where(n=>!clips.Any(c=>ClipMatches(c.name,n))).ToArray();
                            Check(report,a,"15 authored animation takes",a.missingClips.Length==0&&clips.Length>=15,"Missing="+string.Join(", ",a.missingClips)+" Count="+clips.Length);
                            var empty=clips.Where(c=>c.length<=0||AnimationUtility.GetCurveBindings(c).Length==0).Select(c=>c.name).ToArray();
                            Check(report,a,"animation takes contain curves",empty.Length==0,"Empty="+string.Join(", ",empty));
                        }
                        if(name=="FloorTile")Check(report,a,"floor lies in XZ plane",b.size.y<.5f&&b.size.x>3.8f&&b.size.z>3.8f,"Size="+b.size);
                        if(name=="VineBridge")Check(report,a,"bridge runs along Z",b.size.z>5.8f&&b.size.x>1.8f&&b.size.x<2.4f&&b.size.y<1.2f,"Size="+b.size);
                        if(name=="VineLadder")Check(report,a,"ladder rises along Y",b.size.y>3.8f&&b.size.z<.3f,"Size="+b.size);
                        var raw=renderers.SelectMany(r=>r.sharedMaterials).ToArray();
                        a.rawUnsupportedMaterials=raw.Count(m=>!m||!m.shader||!m.shader.isSupported||m.shader.name.Contains("InternalError"));
                        KingdomEffects.FixMaterials(instance);
                        var materials=renderers.SelectMany(r=>r.sharedMaterials).ToArray();a.materials=materials.Length;
                        a.runtimeShaders=materials.Where(m=>m&&m.shader).Select(m=>m.shader.name).Distinct().ToArray();
                        bool supported=materials.Length>0&&materials.All(m=>m&&m.shader&&m.shader.isSupported&&!m.shader.name.Contains("InternalError")&&!m.shader.name.Contains("Hidden/InternalError"));
                        Check(report,a,"runtime shaders supported (no error shader)",supported,string.Join(", ",a.runtimeShaders));
                        if(Rigged.Contains(name))
                        {
                            var outlines=renderers.Where(r=>r.name.Contains("InkOutline")).ToArray();
                            Check(report,a,"ink outline does not cast self-shadow",outlines.Length>0&&outlines.All(r=>r.shadowCastingMode==UnityEngine.Rendering.ShadowCastingMode.Off&&!r.receiveShadows),"Outline renderers="+outlines.Length);
                        }
                        if(Array.IndexOf(Names,name)<5)
                        {
                            var portrait=Resources.Load<Texture2D>("KingdomArt/Portraits/"+name);
                            Check(report,a,"portrait imported",portrait&&portrait.width>=400&&portrait.height>=500,portrait?portrait.width+"x"+portrait.height:"Missing portrait");
                            Check(report,a,"equipped weapon mesh",KingdomEffects.Find(instance.transform,"Weapon")!=null,"Weapon supports Blender numeric suffixes");
                        }
                    }
                    catch(Exception e){a.error=e.ToString();Check(report,a,"asset audit exception",false,e.Message);}
                    finally{if(instance)Object.DestroyImmediate(instance);}
                }
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(preview);
                report.finishedUtc=DateTime.UtcNow.ToString("o");report.status=report.failed==0?"passed":"failed";
                Directory.CreateDirectory("Temp");File.WriteAllText("Temp/kingdom-art-audit.json",JsonUtility.ToJson(report,true));
                Debug.Log("KINGDOM_ART_AUDIT "+report.status+" | "+report.loadedAssets+"/"+report.expectedAssets+" models | "+report.passed+" checks passed, "+report.failed+" failed");
            }
        }
        static bool Finite(float value)=>!float.IsNaN(value)&&!float.IsInfinity(value);
        static bool ClipMatches(string clip,string expected)
        {
            // FBX importer may prefix takes with armature/stack names and separators.
            return clip==expected||clip.EndsWith("_"+expected,StringComparison.OrdinalIgnoreCase)||clip.EndsWith("|"+expected,StringComparison.OrdinalIgnoreCase)||clip.EndsWith("/"+expected,StringComparison.OrdinalIgnoreCase);
        }
    }
}
#endif
