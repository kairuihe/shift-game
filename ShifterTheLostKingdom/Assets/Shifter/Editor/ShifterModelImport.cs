using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Shifter.Art
{
    // The FBX files carry the editable rigs and full animation takes. One shared
    // palette keeps the same material across the characters and workshop props.
    public sealed class ShifterModelImport : AssetPostprocessor
    {
        private const string Models = "Assets/Shifter/Resources/Shifter/Models/";
        private const string Portraits = "Assets/Shifter/Resources/Shifter/Portraits/";
        private const string Materials = "Assets/Shifter/Art/Materials/";

        private static readonly HashSet<string> Characters = new HashSet<string>
        {
            "Stone", "Halo", "Iris", "Flora", "Trace", "Guard", "Archer"
        };

        private bool IsModel => assetPath.StartsWith(Models, StringComparison.Ordinal);
        private bool IsCharacter => IsModel && Characters.Contains(Path.GetFileNameWithoutExtension(assetPath));

        public override uint GetVersion() => 1;

        private void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith(Portraits, StringComparison.Ordinal)) return;
            var importer = (TextureImporter)assetImporter;
            importer.alphaIsTransparency = true;
            importer.mipmapEnabled = false;
            importer.wrapMode = TextureWrapMode.Clamp;
            importer.npotScale = TextureImporterNPOTScale.None;
        }

        private void OnPreprocessModel()
        {
            if (!IsModel) return;
            var importer = (ModelImporter)assetImporter;
            importer.importLights = false;
            importer.importCameras = false;
            importer.importBlendShapes = false;
            importer.importNormals = ModelImporterNormals.Import;
            importer.animationType = IsCharacter ? ModelImporterAnimationType.Legacy : ModelImporterAnimationType.None;
            importer.importAnimation = IsCharacter;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.materialLocation = ModelImporterMaterialLocation.InPrefab;
        }

        private void OnPreprocessAnimation()
        {
            if (!IsCharacter) return;
            var importer = (ModelImporter)assetImporter;
            var clips = importer.defaultClipAnimations;
            foreach (var clip in clips)
            {
                var name = clip.takeName;
                int divider = name.LastIndexOf('|');
                clip.name = name.Substring(divider + 1);
                bool loop = clip.name == "Idle" || clip.name == "Run" || clip.name == "Climb";
                clip.loopTime = loop;
                clip.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            }
            importer.clipAnimations = clips;
        }

        private void OnPostprocessModel(GameObject root)
        {
            if (!IsModel) return;
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; ++i)
                {
                    if (!slots[i] || !slots[i].name.StartsWith("SLK_", StringComparison.Ordinal)) continue;
                    string path = Materials + slots[i].name + ".mat";
                    context.DependsOnArtifact(path);
                    var palette = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (palette) slots[i] = palette;
                }
                renderer.sharedMaterials = slots;
            }
        }
    }
}
