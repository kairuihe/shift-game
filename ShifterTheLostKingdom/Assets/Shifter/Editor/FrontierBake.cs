using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object=UnityEngine.Object;

namespace ShifterGame
{
    public static class FrontierBake
    {
        static readonly string[] Districts={"EmberfallMine","ThornGlasshouse","DrownedArchive","DawnThrone"};
        [MenuItem("Shifter/Bake missing frontier districts")]
        public static void BakeMissing()
        {
            foreach(string entry in Districts)
            {
                string path="Assets/Shifter/Scenes/"+entry;
                var scene=EditorSceneManager.OpenScene(path+".unity");
                var level=Object.FindFirstObjectByType<ShifterLevel>();
                var shell=level.transform.Find(ShifterLevel.FrontierShell);
                string meshes=path+"Architecture.asset";
                if(shell && File.Exists(meshes))continue;
                if(shell || File.Exists(meshes))throw new IOException("Incomplete district bake: "+entry);
                level.PrepareLegacyArchitecture();
                shell=level.transform.Find(ShifterLevel.FrontierShell);
                if(!shell)throw new InvalidOperationException("District missing: "+entry);
                Object first=null;
                void Save(Object o)
                {
                    if(!o || EditorUtility.IsPersistent(o))return;
                    if(!first){first=o;AssetDatabase.CreateAsset(first,meshes);}
                    else AssetDatabase.AddObjectToAsset(o,meshes);
                }
                int tris=0;
                var filters=shell.GetComponentsInChildren<MeshFilter>(true);
                foreach(var f in filters){
                    Save(f.sharedMesh);tris+=f.sharedMesh.triangles.Length/3;
                    Save(f.GetComponent<MeshRenderer>().sharedMaterial);
                }
                AssetDatabase.SaveAssets();
                EditorSceneManager.MarkSceneDirty(scene);
                if(!EditorSceneManager.SaveScene(scene))throw new IOException("Failed to save "+entry);
                Debug.Log($"FRONTIER BAKED {entry} blocks={shell.childCount}, batches={filters.Length}, triangles={tris}, solids={shell.GetComponentsInChildren<Collider>().Length}");
            }
        }
    }
}
