using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ShifterGame
{
    public static class WorkshopBuild
    {
        public const string ScenePath="Assets/Shifter/Scenes/EmberWorkshop.unity";
        public const string ChapterPath="Assets/Shifter/Scenes/CrownAqueduct.unity";
        static string[] CampaignScenes => Array.ConvertAll(ShifterSession.ChapterScenes,n=>"Assets/Shifter/Scenes/"+n+".unity");
        public static void BakeCrownArchitecture() => BakeCrown("Assets/Shifter/Scenes/CrownAqueductArchitecture.asset");
        public static void BakeGuildQuay() => BakeCrown("Assets/Shifter/Scenes/CrownGuildQuay.asset");
        static void BakeCrown(string meshPath)
        {
            if (File.Exists(meshPath)) throw new IOException("The chapter already has authored architecture.");
            var scene = EditorSceneManager.OpenScene(ChapterPath);
            var level = UnityEngine.Object.FindFirstObjectByType<ShifterLevel>();
            level.PrepareCrownArchitecture();
            UnityEngine.Object container = null;
            void Store(UnityEngine.Object asset)
            {
                if (!asset || EditorUtility.IsPersistent(asset)) return;
                if (!container)
                {
                    container = asset;
                    AssetDatabase.CreateAsset(asset, meshPath);
                }
                else AssetDatabase.AddObjectToAsset(asset, meshPath);
            }
            foreach (var f in level.GetComponentsInChildren<MeshFilter>(true)) Store(f.sharedMesh);
            foreach (var r in level.GetComponentsInChildren<MeshRenderer>(true))
                foreach (var m in r.sharedMaterials) Store(m);
            AssetDatabase.SaveAssets();
            EditorSceneManager.MarkSceneDirty(scene);
            if (!EditorSceneManager.SaveScene(scene)) throw new IOException("Failed to save the chapter.");
        }
        public static void CreateScene()
        {
            if (File.Exists(ScenePath)) throw new IOException("An authored workshop already exists.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
            var root = new GameObject("Ember Workshop");
            var session = root.AddComponent<ShifterSession>();
            var level = new GameObject("Ember Workshop").AddComponent<ShifterLevel>();
            level.transform.SetParent(root.transform);
            level.BuildArchitecture();
            const string artFolder="Assets/Shifter/Workshop";
            if (!AssetDatabase.IsValidFolder(artFolder)) AssetDatabase.CreateFolder("Assets/Shifter","Workshop");
            foreach (var renderer in level.GetComponentsInChildren<MeshRenderer>(true))
                foreach(var mat in renderer.sharedMaterials)
                    if(mat && !EditorUtility.IsPersistent(mat)) AssetDatabase.CreateAsset(mat,artFolder+"/"+mat.name+".mat");
            foreach (var filter in level.GetComponentsInChildren<MeshFilter>(true))
                if(filter.sharedMesh && !EditorUtility.IsPersistent(filter.sharedMesh))
                    AssetDatabase.CreateAsset(filter.sharedMesh,artFolder+"/"+filter.sharedMesh.name+".asset");
            var camera = new GameObject("Workshop camera").AddComponent<Camera>();
            camera.tag="MainCamera";
            camera.transform.SetParent(root.transform);
            camera.transform.position=level.Spawn+ShifterSession.CameraOffset;
            camera.transform.LookAt(level.Spawn);
            camera.orthographic=true; camera.orthographicSize=6.9f;
            camera.nearClipPlane=.15f; camera.farClipPlane=120;
            camera.clearFlags=CameraClearFlags.SolidColor;
            camera.backgroundColor=new Color(.20f,.29f,.32f);
            camera.gameObject.AddComponent<AudioListener>();
            camera.gameObject.AddComponent<UniversalAdditionalCameraData>().renderPostProcessing=false;
            var light = new GameObject("Afternoon light").AddComponent<Light>();
            light.transform.SetParent(root.transform);
            light.type=LightType.Directional; light.intensity=1.45f; light.color=new Color(1,.88f,.71f);
            light.transform.rotation=Quaternion.Euler(45,-38,0);
            light.shadows=LightShadows.Soft; light.shadowStrength=.69f;
            RenderSettings.sun=light;
            RenderSettings.ambientMode=AmbientMode.Trilight;
            RenderSettings.ambientSkyColor=new Color(.62f,.72f,.80f);
            RenderSettings.ambientEquatorColor=new Color(.46f,.53f,.55f);
            RenderSettings.ambientGroundColor=new Color(.32f,.27f,.23f);
            RenderSettings.fog=true;RenderSettings.fogMode=FogMode.Linear;
            RenderSettings.fogColor=camera.backgroundColor;RenderSettings.fogStartDistance=32;RenderSettings.fogEndDistance=78;
            var source = new GameObject("Apprentice");
            source.AddComponent<ShifterPlayer>();
            if (!AssetDatabase.IsValidFolder("Assets/Shifter/Prefabs")) AssetDatabase.CreateFolder("Assets/Shifter","Prefabs");
            var prefab=PrefabUtility.SaveAsPrefabAsset(source,"Assets/Shifter/Prefabs/Apprentice.prefab");
            UnityEngine.Object.DestroyImmediate(source);
            session.PlayerPrefab=prefab.GetComponent<ShifterPlayer>();
            session.Level=level;
            EditorSceneManager.SaveScene(scene,ScenePath);
            EditorBuildSettings.scenes=Array.ConvertAll(CampaignScenes,p=>new EditorBuildSettingsScene(p,true));
            AssetDatabase.SaveAssets();
            Debug.Log("Saved playable workshop scene, geometry, materials and player prefab.");
        }
        public static void MacPlayer() => BuildTutorial(BuildTarget.StandaloneOSX, "SHIFTER_APP_PATH", BuildOptions.CompressWithLz4);
        public static void WindowsPlayer() => BuildTutorial(BuildTarget.StandaloneWindows64, "SHIFTER_WINDOWS_PATH", BuildOptions.CompressWithLz4);
        public static void WebPlayer() => BuildTutorial(BuildTarget.WebGL, "SHIFTER_WEB_PATH", BuildOptions.None);

        static void BuildTutorial(BuildTarget target, string outputVariable, BuildOptions options)
        {
            var path = Environment.GetEnvironmentVariable(outputVariable);
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("Specify " + outputVariable + ".");
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = CampaignScenes, locationPathName = path, target = target, options = options
            });
            if (report.summary.result != BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
            Debug.Log($"Workshop {target} build succeeded: {report.summary.totalSize} bytes.");
        }
    }
}
