using System;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ShifterGame
{
    // Run with -batchmode -executeMethod ShifterGame.WorkshopGeometryCheck.Run.
    // The check opens the shipped scene and discards the generated runtime mechanisms afterwards.
    public static class WorkshopGeometryCheck
    {
        const float DeckHeight = 2.65f;

        static void Require(bool ok, string description)
        {
            if (!ok) throw new InvalidOperationException("Workshop geometry: " + description);
        }

        static bool Floor(float x, float above, float z, out RaycastHit hit)
        {
            return Physics.Raycast(new Vector3(x, above, z), Vector3.down, out hit, above + 1.2f,
                ~0, QueryTriggerInteraction.Ignore);
        }

        static void Standing(float x, float expected, float z, float tolerance = .06f)
        {
            Require(Floor(x, expected + .29f, z, out var hit) && Mathf.Abs(hit.point.y - expected) < tolerance,
                $"walkable surface at ({x:F2}, {expected:F2}, {z:F2}), measured {hit.point.y:F2}");
            // Leave clearance for the slope of the stairs under the capsule.
            var low = new Vector3(x, hit.point.y + .59f, z);
            var high = new Vector3(x, hit.point.y + 1.48f, z);
            Require(!Physics.CheckCapsule(low, high, .31f, ~0, QueryTriggerInteraction.Ignore),
                $"standing clearance at ({x:F2}, {z:F2})");
        }

        static Bounds PropBounds(Transform parent,string asset)
        {
            var anchor=parent.Find(asset+" placement");
            Require(anchor,asset+" has a placement anchor");
            var renderers=anchor.GetComponentsInChildren<Renderer>(true);
            Require(renderers.Length>0,asset+" contains its FBX mesh");
            var b=renderers[0].bounds;
            foreach(var r in renderers)b.Encapsulate(r.bounds);
            return b;
        }

        static void CheckPropOrientation(ShifterLevel level)
        {
            var architecture=level.transform.Find("Workshop Architecture");
            var mechanisms=level.transform.Find("Workshop Mechanisms");
            var beacon=PropBounds(architecture,"Beacon");
            var arch=PropBounds(architecture,"ForgeArch");
            var sigil=PropBounds(mechanisms,"Relief");
            var wheel=PropBounds(mechanisms,"CanalWheel");
            var keystoneRoot=mechanisms.Find("Sliding keystone");
            var cap=keystoneRoot.GetComponentInChildren<BoxCollider>().bounds;
            var stone=PropBounds(keystoneRoot,"Keystone");
            Require(beacon.size.y>beacon.size.x*1.95f && Mathf.Abs(beacon.min.y)<.035f,
                "upright beacon on its stone footing");
            Require(arch.size.y>3.9f && arch.size.z<1.2f && Mathf.Abs(arch.min.y)<.035f,
                "upright northern gateway with thin arch along world Z");
            Require(sigil.size.y>1.2f && sigil.size.z<.18f && Vector3.Dot(mechanisms.Find("Relief placement").forward,Vector3.back)>.94f,
                "upright seal shows the five-colour face to the new arrival");
            Require(wheel.size.y>1.65f && wheel.size.z<.5f,"canal wheel turns around world Z");
            Require(Mathf.Abs(stone.max.y-cap.max.y)<.045f && Mathf.Abs(stone.size.x-cap.size.x)<.05f && Mathf.Abs(stone.size.z-cap.size.z)<.09f,
                "stone art and walkable collision share the same top, width and length");
            Debug.Log($"WORKSHOP PROP PASS • beacon {beacon.size}, arch {arch.size}, seal {sigil.size}, wheel {wheel.size}, stone {stone.size}, cap {cap.size}.");
        }

        public static void Run()
        {
            if (!Application.isBatchMode) throw new InvalidOperationException("Run the geometry check in a separate batch editor.");
            EditorSceneManager.OpenScene(WorkshopBuild.ScenePath, OpenSceneMode.Single);
            var level = UnityEngine.Object.FindFirstObjectByType<ShifterLevel>();
            Require(level && level.transform.Find("Workshop Architecture"), "saved scene contains the authored workshop");
            try
            {
                level.Build();
                Physics.SyncTransforms();
                CheckPropOrientation(level);
                Standing(0,0,-12.5f); Standing(0,0,-10.48f); Standing(0,0,-8.82f); Standing(0,0,-6.45f);
                Require(!Floor(0, .4f, -9.65f, out _), "entry jump has a physical gap");
                Require(!Floor(-1.65f, .4f, 6.85f, out _), "empty canal slot before Stone");
                Standing(5.65f,0,2.79f); Standing(5.65f,DeckHeight,4.4f);
                Standing(5.75f,DeckHeight,10.4f); Standing(0,0,18.18f);
                // Both enemies are already defeated so geometry can be checked independently of AI.
                level.RestoreCheckpoint(63);
                Physics.SyncTransforms();
                for (int i = 0; i <= 50; i++) Standing(-1.65f, 0, 3 + i * .12f);
                for (int i = 0; i <= 46; i++)
                {
                    float z = 12.90f + i * .14f;
                    Standing(5.71f, DeckHeight * Mathf.Clamp01((18.75f-z)/5.30f), z, .095f);
                }
                Require(Physics.Raycast(new Vector3(-5.68f,1,-1.8f), Vector3.forward, out var gate, 2),
                    "solid grille on the service alcove");
                Require(level.InShadowBarrier(gate.point - Vector3.up * gate.point.y), "player inside grille bounds");
                var probe = new GameObject("Phase collision probe");
                probe.transform.position = new Vector3(-5.68f,1,-1.8f);
                var body = probe.AddComponent<CapsuleCollider>();
                level.SetShadowPass(true, body);
                Require(Physics.GetIgnoreCollision(body,gate.collider), "Trace opens the player's gate collision pair");
                level.SetShadowPass(false, body);
                Require(!Physics.GetIgnoreCollision(body,gate.collider), "grille collision returns after shadow ends");
                Require(level.ActiveLesson==-1 && level.CompletedLessons==0,"legacy canal saves enter the five trials through the north gate");
                Require(!Floor(0,.4f,70.5f,out _),"overgrown canal needs Flora to grow a bridge");
                level.RestoreCheckpoint(8191);
                Physics.SyncTransforms();
                Require(level.ActiveLesson==5 && level.CompletedLessons==5,"five finished lessons survive checkpoint restoration");
                for(int i=0;i<165;i++)
                {
                    float z=21f+i*.52f;
                    if(Mathf.Abs(z-82.7f)<.75f)continue;
                    Standing(0,0,z);
                }
                Require(Physics.Raycast(new Vector3(0,1.02f,81.5f),Vector3.forward,out var secondGrille,2),
                    "the final shadow gate has a real phaseable collider");
                level.SetShadowPass(true,body);
                Require(Physics.GetIgnoreCollision(body,secondGrille.collider),"Trace can phase the foundry gate");
                level.SetShadowPass(false,body);
                Require(!Physics.GetIgnoreCollision(body,secondGrille.collider),"foundry gate becomes solid again");
                Debug.Log("FOUNDRY GEOMETRY PASS • five halls, masterwork court, walkable vine span, both shadow gates and legacy restoration.");
                Debug.Log("WORKSHOP GEOMETRY PASS • 106 floor and clearance samples, entry jump, empty canal, embedded keystone, stair and ladder landings, shadow grille.");
            }
            finally { EditorSceneManager.OpenScene(WorkshopBuild.ScenePath, OpenSceneMode.Single); }
        }
    }
}
