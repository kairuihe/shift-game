using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Shifter.Art
{
    // The FBX files carry the rigs and animation takes. Playable figures use their
    // painted UV atlases, while equipment and workshop props share the ink palette.
    public sealed class ShifterModelImport : AssetPostprocessor
    {
        private const string Models = "Assets/Shifter/Resources/Shifter/Models/";
        private const string Portraits = "Assets/Shifter/Resources/Shifter/Portraits/";
        private const string Materials = "Assets/Shifter/Art/Materials/";
        private const string HeroPaint = "Assets/Shifter/Art/HeroPaint/";

        private static readonly HashSet<string> Characters = new HashSet<string>
        {
            "Stone", "Halo", "Iris", "Flora", "Trace", "Guard", "Archer"
        };

        private bool IsModel => assetPath.StartsWith(Models, StringComparison.Ordinal);
        private bool IsCharacter => IsModel && Characters.Contains(Path.GetFileNameWithoutExtension(assetPath));

        public override uint GetVersion() => 5;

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
                bool loop = clip.name == "Idle" || clip.name == "Run" || clip.name == "Climb" ||
                            clip.name == "Walk" || clip.name == "Backstep" || clip.name == "SideL" ||
                            clip.name == "SideR" || clip.name == "ChargeHold";
                clip.loopTime = loop;
                clip.wrapMode = loop ? WrapMode.Loop : WrapMode.ClampForever;
            }
            importer.clipAnimations = clips;
        }

        // Inks use the undeformed figure surface. World-space or screen-space dots would
        // slide over a turning shoulder and crawl while the character ran across the page.
        private static void StampRestCoordinates(SkinnedMeshRenderer figure)
        {
            var mesh = figure.sharedMesh;
            var vertices = mesh.vertices;
            if (vertices.Length == 0) return;
            var transform = figure.transform.localToWorldMatrix;
            var bounds = new Bounds(transform.MultiplyVector(vertices[0]), Vector3.zero);
            for (int i = 0; i < vertices.Length; i++)
            {
                vertices[i] = transform.MultiplyVector(vertices[i]);
                bounds.Encapsulate(vertices[i]);
            }
            float span = Mathf.Max(.001f, Mathf.Max(bounds.size.x, Mathf.Max(bounds.size.y,bounds.size.z)));
            var coordinates = new List<Vector4>(vertices.Length);
            foreach (var vertex in vertices)
            {
                Vector3 p = (vertex - bounds.center) / span;
                coordinates.Add(new Vector4(p.x,p.y,p.z,2f));
            }
            mesh.SetUVs(2,coordinates);
        }

        private void OnPostprocessModel(GameObject root)
        {
            if (!IsModel) return;
            string figureMaterial = Path.GetFileNameWithoutExtension(assetPath) + "PortraitInk";
            foreach (var renderer in root.GetComponentsInChildren<Renderer>(true))
            {
                if (IsCharacter && renderer is SkinnedMeshRenderer figure && figure.sharedMesh)
                    StampRestCoordinates(figure);
                var slots = renderer.sharedMaterials;
                for (int i = 0; i < slots.Length; ++i)
                {
                    if (!slots[i]) continue;
                    string slot = slots[i].name;
                    string path;
                    if (IsCharacter && slot == figureMaterial)
                    {
                        path = HeroPaint + slot + ".mat";
                        // Mobile quality defaults to two weights. Retain the painted body's
                        // authored four bone influences on WebGL as well as native players.
                        if (renderer is SkinnedMeshRenderer painted) painted.quality = SkinQuality.Bone4;
                    }
                    else if (slot.StartsWith("SLK_", StringComparison.Ordinal)) path = Materials + slot + ".mat";
                    else continue;
                    context.DependsOnArtifact(path);
                    var palette = AssetDatabase.LoadAssetAtPath<Material>(path);
                    if (palette) slots[i] = palette;
                }
                renderer.sharedMaterials = slots;
            }
        }
    }
}
