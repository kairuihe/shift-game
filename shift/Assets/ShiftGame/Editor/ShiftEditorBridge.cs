#if UNITY_EDITOR
using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.Build.Reporting;

namespace ShiftGame.Editor
{
    [InitializeOnLoad]
    public static class ShiftEditorBridge
    {
        [Serializable] class Command { public string action; public string path; }
        static double next;
        static readonly string CommandPath=Path.GetFullPath("Temp/shift-command.json");
        static readonly string StatusPath=Path.GetFullPath("Temp/shift-status.json");
        const string ScenePath="Assets/Scenes/SHIFT_Fivefold.unity";
        static ShiftEditorBridge() { EditorApplication.update+=Tick; }
        static void Tick()
        {
            if(EditorApplication.timeSinceStartup<next || EditorApplication.isCompiling || EditorApplication.isUpdating)return;
            next=EditorApplication.timeSinceStartup+.5;
            if(!File.Exists(CommandPath))return;
            try
            {
                var cmd=JsonUtility.FromJson<Command>(File.ReadAllText(CommandPath));
                File.Delete(CommandPath);
                switch(cmd.action)
                {
                    case "setup":Setup();break;
                    case "play":if(!EditorApplication.isPlaying)EditorApplication.isPlaying=true;break;
                    case "stop":if(EditorApplication.isPlaying)EditorApplication.isPlaying=false;break;
                    case "validate":ShiftValidation.RunFromEditor();break;
                    case "encounter":EditorApplication.ExecuteMenuItem("SHIFT/Run Encounter Validation");break;
                    case "screenshot":ScreenCapture.CaptureScreenshot(cmd.path,1);break;
                    case "build":Build(cmd.path);break;
                    case "diagnose":Diagnose();break;
                    case "refresh":AssetDatabase.Refresh();break;
                    case "roster":if(ShiftGameController.Instance){ShiftGameController.Instance.SetPaused(true);typeof(ShiftGameController).GetProperty("RosterOpen").SetValue(ShiftGameController.Instance,true);}break;
                    case "close-menu":if(ShiftGameController.Instance)ShiftGameController.Instance.CloseMenus();break;
                    case "reset-render":UnityEngine.Rendering.Universal.UniversalRenderPipelineDebugDisplaySettings.Instance.Reset();break;
                }
                File.WriteAllText(StatusPath,JsonUtility.ToJson(new Command{action=cmd.action,path="OK "+DateTime.UtcNow.ToString("o")}));
            }
            catch(Exception e){Debug.LogException(e);File.WriteAllText(StatusPath,e.ToString());}
        }
        static void Diagnose()
        {
            var b=new System.Text.StringBuilder();
            b.AppendLine("Pipeline "+UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline);
            b.AppendLine("Camera "+Camera.main.transform.position+" "+Camera.main.transform.eulerAngles+" "+Camera.main.cullingMask);
            var g=ShiftGameController.Instance;
            b.AppendLine("Player "+(g&&g.Player?g.Player.transform.position.ToString():"none"));
            foreach(var r in UnityEngine.Object.FindObjectsByType<Renderer>(FindObjectsSortMode.None))
            {
                if(r.transform.position.z>15 || r.transform.position.z< -7)continue;
                b.AppendLine(r.name+" bounds "+r.bounds+" enabled "+r.enabled+" visible "+r.isVisible);
                foreach(var m in r.sharedMaterials)if(m)b.AppendLine("  "+m.name+" shader "+m.shader.name+" supported "+m.shader.isSupported+" color "+(m.HasProperty("_BaseColor")?m.GetColor("_BaseColor").ToString():"n/a"));
            }
            File.WriteAllText("Temp/shift-diagnose.txt",b.ToString());
        }
        [MenuItem("SHIFT/Open Fivefold Path")]
        public static void Setup()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before setting up scene.");
            if(File.Exists(ScenePath))EditorSceneManager.OpenScene(ScenePath);
            else
            {
                var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
                var root=new GameObject("SHIFT • The Fivefold Path");
                root.AddComponent<ShiftGameController>();root.AddComponent<ShiftHUD>();
                var cam=new GameObject("Main Camera");cam.tag="MainCamera";cam.AddComponent<Camera>();cam.AddComponent<AudioListener>();
                EditorSceneManager.SaveScene(scene,ScenePath);
            }
            Directory.CreateDirectory("Assets/ShiftGame/Resources/ShaderAnchors");
            foreach(string shaderName in new[]{"Universal Render Pipeline/Lit","Universal Render Pipeline/Unlit"})
            {
                string path="Assets/ShiftGame/Resources/ShaderAnchors/"+shaderName.Substring(shaderName.LastIndexOf('/')+1)+".mat";
                if(!File.Exists(path))AssetDatabase.CreateAsset(new Material(Shader.Find(shaderName)),path);
            }
            var view=EditorWindow.GetWindow(Type.GetType("UnityEditor.GameView,UnityEditor"));
            view.maximized=true;
            var lowRes=view.GetType().GetProperty("lowResolutionForAspectRatios",System.Reflection.BindingFlags.Instance|System.Reflection.BindingFlags.Public|System.Reflection.BindingFlags.NonPublic);
            if(lowRes!=null && lowRes.CanWrite)lowRes.SetValue(view,false);
            PlayerSettings.companyName="Fivefold Studio";PlayerSettings.productName="SHIFT — The Fivefold Path";
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone,"com.fivefold.shift");
            PlayerSettings.bundleVersion="0.1.0";
            PlayerSettings.defaultScreenWidth=1600;PlayerSettings.defaultScreenHeight=900;
            PlayerSettings.fullScreenMode=FullScreenMode.FullScreenWindow;
            PlayerSettings.runInBackground=true;
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            AssetDatabase.SaveAssets();
            EditorApplication.ExecuteMenuItem("Window/General/Game");
            Debug.Log("SHIFT_SETUP_COMPLETE");
        }
        public static void Build(string destination)
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Stop Play before building.");
            Directory.CreateDirectory(Path.GetDirectoryName(destination));
            var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{ScenePath},locationPathName=destination,target=BuildTarget.StandaloneOSX,options=BuildOptions.None});
            File.WriteAllText("Temp/shift-build-result.txt",report.summary.result+"\nErrors: "+report.summary.totalErrors+"\nSize: "+report.summary.totalSize);
            if(report.summary.result!=BuildResult.Succeeded)throw new Exception("Build failed: "+report.summary.result);
        }
    }
}
#endif
