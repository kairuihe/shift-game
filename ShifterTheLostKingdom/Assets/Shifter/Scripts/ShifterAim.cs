using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShifterGame
{
    // A ground-projected print of the current attack. Its geometry uses the combat hit queries.
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class ShifterAim : MonoBehaviour
    {
        const float Lift = .055f;
        readonly List<Vector3> vertices = new List<Vector3>(512);
        readonly List<Vector2> edges = new List<Vector2>(512);
        readonly List<bool> supported = new List<bool>(512);
        readonly List<int> indices = new List<int>(2048);
        static readonly int InkColor = Shader.PropertyToID("_Tint");
        Mesh mesh;
        MeshRenderer ink;
        Material material;
        Matrix4x4 toLocal;
        int lastForm = -1;

        void Awake()
        {
            mesh = new Mesh { name = "Projected weapon range" };
            mesh.MarkDynamic();
            GetComponent<MeshFilter>().sharedMesh = mesh;
            ink = GetComponent<MeshRenderer>();
            material = new Material(Resources.Load<Shader>("Shifter/Effects/AimFootprint"));
            ink.sharedMaterial = material;
            ink.shadowCastingMode = ShadowCastingMode.Off;
            ink.receiveShadows = false;
            ink.enabled = false;
        }

        void OnDestroy()
        {
            if (mesh) Destroy(mesh);
            if (material) Destroy(material);
        }

        internal void Hide() { ink.enabled = false; }

        internal void Draw(ShifterPlayer player, Vector3 launch, Vector3 heading, Vector3 target, bool twin)
        {
            vertices.Clear(); edges.Clear(); supported.Clear(); indices.Clear();
            Vector3 feet = player.transform.position;
            toLocal = transform.worldToLocalMatrix;
            int form = player.Form;
            if (lastForm != form) { material.SetColor(InkColor, ShifterPlayer.Colors[form]); lastForm = form; }
            bool charged = player.Charging;
            float power = player.Charge01;
            switch (form)
            {
                case 0 when charged:
                    Sector(feet, player.Aim, ShifterCombat.WaveRadius(power), 360, feet.y + .83f);
                    break;
                case 0:
                case 2:
                    Sector(feet, player.Aim, ShifterCombat.MeleeRange(form, charged), ShifterCombat.MeleeAngle(form, charged), feet.y + .87f);
                    break;
                case 1:
                    var offset = twin && !charged ? Vector3.Cross(Vector3.up,heading).normalized * ShifterCombat.TwinOffset : Vector3.zero;
                    var end = Bolt(player, launch + offset, heading, charged);
                    if (offset.sqrMagnitude > 0) Bolt(player, launch - offset, heading, false);
                    if (charged) Sector(end, player.Aim, ShifterCombat.NovaRadius(power), 360, end.y);
                    break;
                case 3:
                    Vector3 landing = Lob(launch, target);
                    Sector(landing, player.Aim, ShifterCombat.SeedRadius(charged ? power : -1), 360, landing.y + .23f);
                    break;
                case 4:
                    float reach = ShifterCombat.StaticReach(launch, heading, ShifterCombat.BladeRange);
                    Lane(launch, launch + heading * reach, ShifterCombat.BladeRadius);
                    break;
            }
            mesh.Clear();
            mesh.SetVertices(vertices);
            mesh.SetUVs(0, edges);
            mesh.SetTriangles(indices, 0);
            ink.enabled = indices.Count > 0;
        }

        Vector3 Bolt(ShifterPlayer player, Vector3 start, Vector3 heading, bool charged)
        {
            float radius = ShifterCombat.BoltRadius(charged);
            float reach = ShifterCombat.BoltRange;
            if (ShifterCombat.FirstHit(start, heading, reach, player.transform, radius, out var hit)) reach = hit.distance;
            Vector3 end = start + heading * reach;
            Lane(start, end, radius);
            return end - heading * .06f;
        }

        // Distances from each contour edge, in world metres, let the shader print a clean double rim.
        int Vertex(Vector3 position, float sideEdge, float endEdge, bool ground)
        {
            bool valid = true;
            if (ground)
            {
                var probe = new Vector3(position.x, position.y + 1.05f, position.z);
                valid = ShifterCombat.Ground(probe, 5.6f, out var floor);
                if (valid) position.y = floor.y + Lift;
            }
            vertices.Add(toLocal.MultiplyPoint3x4(position));
            supported.Add(valid);
            edges.Add(new Vector2(sideEdge, endEdge));
            return vertices.Count - 1;
        }

        void Triangle(int a, int b, int c)
        {
            if (!supported[a] || !supported[b] || !supported[c]) return;
            float lo = Mathf.Min(vertices[a].y, Mathf.Min(vertices[b].y, vertices[c].y));
            float hi = Mathf.Max(vertices[a].y, Mathf.Max(vertices[b].y, vertices[c].y));
            if (hi - lo > .75f) return; // Break the footprint at a ledge.
            indices.Add(a); indices.Add(b); indices.Add(c);
        }

        void Quad(int a, int b, int c, int d)
        {
            Triangle(a, c, b);
            Triangle(b, c, d);
        }

        void Lane(Vector3 start, Vector3 end, float radius)
        {
            Vector3 delta = Vector3.ProjectOnPlane(end - start, Vector3.up);
            float length = delta.magnitude;
            if (length < .025f) return;
            Vector3 side = Vector3.Cross(Vector3.up, delta / length);
            int rows = Mathf.Max(2, Mathf.CeilToInt(length / .48f));
            int first = vertices.Count;
            for (int i = 0; i <= rows; i++)
            {
                float t = (float)i/rows;
                Vector3 center = Vector3.Lerp(start, end, t) - Vector3.up * .85f;
                float cap = Mathf.Min(t, 1-t) * length;
                Vertex(center-side*radius, 0, cap, true);
                Vertex(center, radius, cap, true);
                Vertex(center+side*radius, 0, cap, true);
                int at = first + i*3;
                if (i > 0) for (int j = 0; j < 2; j++) Quad(at-3+j, at-2+j, at+j, at+1+j);
            }
        }

        void Sector(Vector3 center, Vector3 forward, float radius, float angle, float visibilityHeight)
        {
            bool full = angle >= 359.99f;
            int rays = full ? 48 : 20;
            int rings = Mathf.Max(3, Mathf.CeilToInt(radius/.54f));
            Vector3 sight = new Vector3(center.x, visibilityHeight, center.z);
            for (int i = 0; i <= rays; i++)
            {
                float degrees = angle * ((float)i/rays - .5f);
                Vector3 ray = Quaternion.AngleAxis(degrees,Vector3.up) * forward;
                float reach = ShifterCombat.StaticReach(sight,ray,radius);
                float sideSine = Mathf.Sin(Mathf.Min(90, angle*.5f - Mathf.Abs(degrees))*Mathf.Deg2Rad);
                for (int j = 0; j <= rings; j++)
                {
                    float distance = reach*j/rings;
                    int at = Vertex(center + ray*distance, full ? radius : distance*sideSine, reach-distance, true);
                    if (i>0 && j>0) Quad(at-rings-2, at-rings-1, at-1, at);
                }
            }
        }

        Vector3 Lob(Vector3 start, Vector3 target)
        {
            Vector3 prev = start;
            Vector3 side = Vector3.Cross(Vector3.up, target-start).normalized;
            int first = vertices.Count;
            const int steps = 24;
            for(int i = 0; i <= steps; i++)
            {
                Vector3 next = ShifterCombat.ArcPoint(start, target, (float)i/steps);
                Vector3 delta = next - prev;
                float len = delta.magnitude;
                float available = len > 0 ? ShifterCombat.StaticReach(prev,delta/len,len) : 0;
                bool blocked = available < len-.015f;
                if (blocked) next = prev + delta.normalized*available;
                const float half = .064f;
                Vertex(next-side*half,0,1,false);
                Vertex(next,half,1,false);
                Vertex(next+side*half,0,1,false);
                int at = first+i*3;
                if(i>0) for(int j = 0; j<2; j++) Quad(at-3+j,at-2+j,at+j,at+1+j);
                if(blocked)
                {
                    if(ShifterCombat.Ground(next+Vector3.up*.1f,5,out var floor)) return floor+Vector3.up*.07f;
                    return next;
                }
                prev=next;
            }
            return target;
        }
    }
}
