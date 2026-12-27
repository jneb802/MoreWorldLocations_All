using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using System.IO;
using System.Linq;
public class AstraStudy
{
    public static void Run()
    {
        string d = System.Environment.GetEnvironmentVariable("CAVE_OUT");
        using (StreamWriter w = new StreamWriter(d + "dolmen.txt"))
        {
            foreach (string n in new[] { "TrollCave02", "SunkenCrypt4", "SwampRuin1", "SwampRuin2", "SwampHut1",
                                         "SwampHut2", "SwampHut3", "SwampHut4", "SwampHut5", "Mistlands_Harbour1",
                                         "Dolmen01", "Dolmen02", "Dolmen03" })
            {
                string p = AssetDatabase.FindAssets(n + " t:Prefab")
                               .Select(AssetDatabase.GUIDToAssetPath)
                               .First(x => Path.GetFileNameWithoutExtension(x) == n);
                EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                GameObject g =
                    (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(p));
                g.transform.position = Vector3.zero;
                g.transform.rotation = Quaternion.identity;
                w.WriteLine("== " + n + " " + p);
                foreach (Transform t in g.GetComponentsInChildren<Transform>(true))
                {
                    if (t == g.transform)
                        continue;
                    GameObject src = PrefabUtility.GetCorrespondingObjectFromOriginalSource(t.gameObject);
                    bool rootOfNested = PrefabUtility.IsAnyPrefabInstanceRoot(t.gameObject);
                    if (!rootOfNested && t.parent != g.transform && !t.GetComponent("TerrainModifier") &&
                        !t.GetComponent("WearNTear"))
                        continue;
                    if (t.position.y > 60)
                        continue;
                    string extra = "";
                    foreach (Component c in t.GetComponents<MonoBehaviour>())
                    {
                        if (!c)
                            continue;
                        string kk = c.GetType().Name;
                        if (kk == "StaticPhysics" || kk == "TerrainModifier" || kk == "RandomSpawn" ||
                            kk == "Destructible")
                        {
                            SerializedObject so = new SerializedObject(c);
                            extra += " [" + kk;
                            foreach (string f in new[] { "m_pushUp", "m_fall", "m_checkSolids",
                                                         "m_fallCheckRadius", "m_level", "m_levelRadius",
                                                         "m_levelOffset", "m_smooth", "m_smoothRadius",
                                                         "m_smoothPower", "m_paintCleared", "m_paintType",
                                                         "m_paintRadius", "m_sortOrder", "m_square",
                                                         "m_chanceToSpawn", "m_health", "m_minToolTier" })
                            {
                                SerializedProperty q = so.FindProperty(f);
                                if (q != null)
                                    extra +=
                                        " " + f.Substring(2) + "=" +
                                        (q.propertyType == SerializedPropertyType.Boolean
                                             ? (q.boolValue ? "1" : "0")
                                         : q.propertyType == SerializedPropertyType.Float
                                             ? q.floatValue.ToString("0.##")
                                         : q.propertyType == SerializedPropertyType.Integer ? q.intValue.ToString()
                                         : q.propertyType == SerializedPropertyType.Enum
                                             ? q.enumValueIndex.ToString()
                                             : "?");
                            }
                            extra += "]";
                        }
                    }
                    w.WriteLine("  " + (src ? src.name : t.name) + " (" + t.name + ") active " +
                                t.gameObject.activeSelf + " pos " + t.position.ToString("F2") + " rot " +
                                t.localEulerAngles.ToString("F0") + " scale " + t.localScale.ToString("F2") +
                                " parent " + t.parent.name + extra + " " + Study217.B(t.gameObject));
                }
            }
        }
    }
}
