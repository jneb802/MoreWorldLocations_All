using UnityEngine;
using UnityEditor;
using System.IO;
using System.Linq;
using U = UnityEngine.Object;
public static partial class Watch255
{
    public static void Measure()
    {
        Load();
        using (log = new StreamWriter(D + "check.txt"))
        {
            foreach (string n in new[] { "cliff_mistlands1", "cliff_mistlands2", "barrell_static", "barrell",
                                         "YggaShoot1", "YggaShoot2", "YggaShoot3" })
            {
                GameObject g = U.Instantiate(Asset(n), Vector3.zero, Quaternion.identity);
                Physics.SyncTransforms();
                log.WriteLine(n + " " + Sync(g) + " " + B(g) + " " + Use(g));
                int i = 0;
                foreach (Collider c in g.GetComponentsInChildren<Collider>())
                {
                    log.WriteLine(c + " " + c.bounds);
                    if (c is MeshCollider mc)
                        using (StreamWriter w = new StreamWriter(D + n + (i++) + ".obj"))
                        {
                            foreach (Vector3 v in mc.sharedMesh.vertices)
                            {
                                Vector3 p = mc.transform.TransformPoint(v);
                                w.WriteLine($"v {p.x} {p.y} {p.z}");
                            }
                            int[] t = mc.sharedMesh.triangles;
                            for (int j = 0; j < t.Length; j += 3)
                                w.WriteLine($"f {t[j]+1} {t[j+1]+1} {t[j+2]+1}");
                        }
                }
                U.DestroyImmediate(g);
            }
        }
    }
}
