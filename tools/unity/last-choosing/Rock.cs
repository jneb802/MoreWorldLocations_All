using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.Rendering;
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using U = UnityEngine.Object;
public static partial class Choosing258
{
    const string Folder = Dir + "/" + Id + "_Parts";
    static Transform Child(Transform parent, string name, Vector3 p)
    {
        Transform t = new GameObject(name).transform;
        t.SetParent(parent, false);
        t.localPosition = p;
        return t;
    }
    static T Keep<T>(T obj, string path)
        where T : U
    {
        T old = AssetDatabase.LoadAssetAtPath<T>(path);
        if (!old)
        {
            AssetDatabase.CreateAsset(obj, path);
            return obj;
        }
        EditorUtility.CopySerialized(obj, old);
        EditorUtility.SetDirty(old);
        U.DestroyImmediate(obj);
        return old;
    }
    // Use continuous surfaces for the broken basalt. Split vertices for sharp edges and project stone in metres.
    class Rock
    {
        readonly List<Vector3[]> hulls = new List<Vector3[]>();
        readonly List<Vector3> points = new List<Vector3>();
        readonly List<Vector2> uv = new List<Vector2>();
        public void Tri(Vector3 a, Vector3 b, Vector3 c)
        {
            Vector3 n = Vector3.Cross(b - a, c - a).normalized;
            if (n.sqrMagnitude < .1f)
                return;
            Vector3 u = Mathf.Abs(n.y) > .8f ? Vector3.right : Vector3.Cross(Vector3.up, n).normalized;
            u = Vector3.ProjectOnPlane(u, n).normalized;
            Vector3 w = Vector3.Cross(n, u);
            foreach (Vector3 v in new[] { a, b, c })
            {
                points.Add(v);
                uv.Add(new Vector2(Vector3.Dot(v, u), Vector3.Dot(v, w)) / 6);
            }
        }
        public void HeatUV()
        {
            for (int i = 0; i < points.Count; i += 3)
            {
                Vector3 n = Vector3.Cross(points[i + 1] - points[i], points[i + 2] - points[i]).normalized;
                // Inward-facing sides and narrow recesses catch more reflected lava light.
                for (int j = i; j < i + 3; j++)
                {
                    Vector3 p = points[j];
                    Vector2 radial = new Vector2(p.x, p.z);
                    float facing = Vector2.Dot(radial.normalized, new Vector2(n.x, n.z));
                    float recess = Mathf.Clamp01((21.45f - radial.magnitude) * .25f + .85f * (.69f - facing));
                    uv[j] = new Vector2(.025f + .95f * recess, p.y / 4);
                }
            }
        }
        public void Quad(Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            Tri(a, b, c);
            Tri(c, d, a);
        }
        public Transform Make(Transform parent, string name, Material mat, bool solid = true)
        {
            string path = Folder + "/" + name + ".asset";
            Mesh m = save ? AssetDatabase.LoadAssetAtPath<Mesh>(path) : null;
            if (m)
                m.Clear();
            else
                m = new Mesh { name = name };
            m.SetVertices(points);
            m.SetUVs(0, uv);
            m.SetTriangles(Enumerable.Range(0, points.Count).ToArray(), 0);
            m.RecalculateNormals();
            m.RecalculateTangents();
            m.RecalculateBounds();
            if (save)
            {
                if (!EditorUtility.IsPersistent(m))
                    AssetDatabase.CreateAsset(m, path);
                else
                    EditorUtility.SetDirty(m);
                m.UploadMeshData(false);
            }
            Transform t = Child(parent, name, Vector3.zero);
            t.gameObject.AddComponent<MeshFilter>().sharedMesh = m;
            t.gameObject.AddComponent<MeshRenderer>().sharedMaterial = mat;
            if (solid)
            {
                Mesh[] old = save ? AssetDatabase.LoadAllAssetsAtPath(path).OfType<Mesh>().Where(o => o != m).ToArray()
                                  : Array.Empty<Mesh>();
                for (int i = 0; i < hulls.Count; i++)
                {
                    string id = name + "Hull" + i;
                    Mesh hull = old.FirstOrDefault(o => o.name == id);
                    if (!hull)
                    {
                        hull = new Mesh { name = id };
                        if (save)
                            AssetDatabase.AddObjectToAsset(hull, m);
                    }
                    hull.Clear();
                    hull.vertices = hulls[i];
                    int count = hulls[i].Length / 2;
                    List<int> faces = new List<int>();
                    for (int j = 0; j < count; j++)
                    {
                        int k = (j + 1) % count;
                        faces.AddRange(new[] { j, k, k + count, j, k + count, j + count });
                    }
                    hull.triangles = faces.ToArray();
                    if (save)
                        EditorUtility.SetDirty(hull);
                    MeshCollider col = t.gameObject.AddComponent<MeshCollider>();
                    col.convex = true;
                    col.sharedMesh = hull;
                }
            }
            return t;
        }
        // Rings are counterclockwise in XZ. The outer face normal is tangent cross up.
        public void Column(Vector3[] upper, Vector3[] lower)
        {
            hulls.Add(upper.Concat(lower).ToArray());
            Vector3 hi = upper.Aggregate(Vector3.zero, (a, b) => a + b) / upper.Length;
            Vector3 lo = lower.Aggregate(Vector3.zero, (a, b) => a + b) / lower.Length;
            for (int i = 0; i < upper.Length; i++)
            {
                int j = (i + 1) % upper.Length;
                Tri(hi, upper[j], upper[i]);
                Tri(lo, lower[i], lower[j]);
                Quad(lower[i], upper[i], upper[j], lower[j]);
            }
        }
    }
    static Vector3 RayAt(float deg, float r, float y)
    {
        float a = deg * Mathf.Deg2Rad;
        return V(Mathf.Sin(a) * r, y, -Mathf.Cos(a) * r);
    }
    static float Rand(float a, float b) => UnityEngine.Random.Range(a, b);
    static bool save;
}
