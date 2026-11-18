using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShifterGame
{
    static class WorkshopStartScene
    {
        const string FirstOpen = "Shifter.Workshop.StartSceneChecked";

        [InitializeOnLoadMethod]
        static void OnProjectOpened()
        {
            if (!Application.isBatchMode && !SessionState.GetBool(FirstOpen,false))
                EditorApplication.delayCall += OpenIfUntitled;
        }

        static void OpenIfUntitled()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
            Scene active = SceneManager.GetActiveScene();
            if (!active.IsValid() || !active.isLoaded)
            {
                EditorApplication.delayCall += OpenIfUntitled;
                return;
            }
            SessionState.SetBool(FirstOpen,true);
            if (!active.isDirty && string.IsNullOrEmpty(active.path) && SceneManager.sceneCount == 1 &&
                AssetDatabase.LoadAssetAtPath<SceneAsset>(WorkshopBuild.ScenePath))
                EditorSceneManager.OpenScene(WorkshopBuild.ScenePath);
        }
    }
}
