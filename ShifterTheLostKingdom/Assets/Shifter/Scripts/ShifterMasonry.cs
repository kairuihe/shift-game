using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace ShifterGame
{
    // Batch the repair yard's hand-laid stone courses, brass inlays and water marks by material.
    internal sealed class ShifterMasonry
    {
        sealed class Faces
        {
            public readonly List<Vector3> Vertices = new List<Vector3>();
            public readonly List<Vector2> UV = new List<Vector2>();
            public readonly List<int> Indices = new List<int>();
        }
        readonly Dictionary<Material, Faces> faces = new Dictionary<Material, Faces>();
        Faces For(Material m)
        {
            if (!faces.TryGetValue(m, out var group))
                faces.Add(m, group = new Faces());
            return group;
        }
        static void MapFace(Faces face, int first, bool paving)
        {
            var v = face.Vertices;
            var origin = v[first];
            var n = Vector3.Cross(v[first+1]-origin,v[first+2]-origin).normalized;
            bool top = Mathf.Abs(n.y)>=Mathf.Max(Mathf.Abs(n.x),Mathf.Abs(n.z));
            bool side = Mathf.Abs(n.x)>Mathf.Abs(n.z);
            // Break up the repeated quarry grain between separate paving slabs.
            var shift = Vector2.zero;
            float flip = 1;
            if (top && paving)
            {
                int hash = Mathf.RoundToInt(origin.x*97) ^ Mathf.RoundToInt(origin.z*397);
                shift = new Vector2((hash & 31)*.289f,((hash >> 5)&31)*.357f);
                flip = (hash & 2)==0 ? 1f : -1f;
            }
            for (int i=first; i<v.Count; i++)
            {
                var p=v[i];
                var uv = top ? new Vector2(p.x*flip,p.z) :
                    side ? new Vector2(p.z,p.y) : new Vector2(p.x,p.y);
                face.UV.Add(uv+shift);
            }
        }
        public void Triangle(Material m, Vector3 a, Vector3 b, Vector3 c)
        {
            var f = For(m);
            int i = f.Vertices.Count;
            f.Vertices.Add(a); f.Vertices.Add(b); f.Vertices.Add(c);
            MapFace(f,i,false);
            f.Indices.Add(i); f.Indices.Add(i + 1); f.Indices.Add(i + 2);
        }
        public void Quad(Material m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var f = For(m);
            int i = f.Vertices.Count;
            f.Vertices.Add(a); f.Vertices.Add(b); f.Vertices.Add(c); f.Vertices.Add(d);
            MapFace(f,i,m.name.StartsWith("Paving",System.StringComparison.Ordinal));
            f.Indices.Add(i); f.Indices.Add(i + 1); f.Indices.Add(i + 2);
            f.Indices.Add(i); f.Indices.Add(i + 2); f.Indices.Add(i + 3);
        }
        public void Box(Material m, Vector3 center, Vector3 size, Quaternion rotation)
        {
            Vector3 h = size * .5f;
            Vector3 P(float x, float y, float z) => center + rotation * new Vector3(x * h.x, y * h.y, z * h.z);
            var a=P(-1,-1,-1); var b=P(1,-1,-1); var c=P(1,1,-1); var d=P(-1,1,-1);
            var e=P(-1,-1,1); var f=P(1,-1,1); var g=P(1,1,1); var h2=P(-1,1,1);
            Quad(m,a,d,c,b); Quad(m,e,f,g,h2); Quad(m,a,e,h2,d);
            Quad(m,b,c,g,f); Quad(m,d,h2,g,c); Quad(m,a,b,f,e);
        }
        public void Box(Material m, float x,float y,float z,float w,float h,float d)
            => Box(m,new Vector3(x,y,z),new Vector3(w,h,d),Quaternion.identity);

        public void Column(Material m, Vector3 bottom,float radius,float capRadius,float height,int sides=8)
        {
            var top = bottom + Vector3.up * height;
            for(int i = 0; i < sides; i++)
            {
                float a = (i+.5f)*Mathf.PI*2/sides, b=(i+1.5f)*Mathf.PI*2/sides;
                var da = new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                var db = new Vector3(Mathf.Sin(b),0,Mathf.Cos(b));
                var p=bottom+da*radius; var q=bottom+db*radius;
                var r=top+db*capRadius; var s=top+da*capRadius;
                Quad(m,p,q,r,s); Triangle(m,s,r,top); Triangle(m,q,p,bottom);
            }
        }
        public void Beam(Material m, Vector3 a,Vector3 b,float width,float depth)
        {
            var diff=b-a;
            Box(m,(a+b)*.5f,new Vector3(width,depth,diff.magnitude),Quaternion.LookRotation(diff));
        }
        public void Ring(Material m,Vector3 center,float radius,float width,int segments=16)
        {
            for(int i=0;i<segments;i++)
            {
                float a=i*Mathf.PI*2/segments,b=(i+1)*Mathf.PI*2/segments;
                var p=new Vector3(Mathf.Sin(a),0,Mathf.Cos(a));
                var q=new Vector3(Mathf.Sin(b),0,Mathf.Cos(b));
                Quad(m, center+p*(radius-width),center+p*radius,center+q*radius,center+q*(radius-width));
            }
        }
        public void Bake(Transform parent,List<Object> owned)
        {
            foreach(var pair in faces)
            {
                var f=pair.Value;
                var mesh=new Mesh {name="Workshop • "+pair.Key.name, indexFormat=f.Vertices.Count>65535?IndexFormat.UInt32:IndexFormat.UInt16};
                mesh.SetVertices(f.Vertices); mesh.SetTriangles(f.Indices,0);
                mesh.RecalculateNormals();
                mesh.SetUVs(0,f.UV);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                var go=new GameObject(pair.Key.name,typeof(MeshFilter),typeof(MeshRenderer));
                go.transform.SetParent(parent,false);
                go.GetComponent<MeshFilter>().sharedMesh=mesh;
                go.GetComponent<MeshRenderer>().sharedMaterial=pair.Key;
                owned.Add(mesh);
            }
            faces.Clear();
        }
    }
}
