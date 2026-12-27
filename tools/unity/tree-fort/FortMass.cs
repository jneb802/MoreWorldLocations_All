using UnityEditor;
using UnityEngine;
using UnityEditor.SceneManagement;
using System.IO;
using U = UnityEngine.Object;
public static partial class Fort259
{
    const float Water = -.22f;
    static void Site()
    {
        root = new GameObject(Id).transform;
        bp = new GameObject("Blueprint").transform;
        bp.SetParent(root, false);
        Location l = root.gameObject.AddComponent<Location>();
        l.m_exteriorRadius = 18;
        l.m_clearArea = true;
        l.m_hasInterior = l.m_noBuild = false;
        l.m_discoverLabel = "";
        l.m_enemyMinLevelOverride = l.m_enemyMaxLevelOverride = -1;
        nt = 0;
        void Land(float x, float z, float y, float r, float smooth, bool square = false)
        {
            TerrainModifier m = T(x, y, z, nt);
            m.m_square = square;
            m.m_level = true;
            m.m_levelRadius = r;
            m.m_smooth = smooth > 0;
            m.m_smoothRadius = smooth;
            m.m_smoothPower = 2;
        }
        // Blend into the southwest bank before the original slope reaches swimming depth.
        Land(-10, -12, -.72f, 9, 16);
        root.GetComponentInChildren<TerrainModifier>().m_smoothPower = 4;
        Land(3, -13, -.72f, 7, 13);
        Land(13, -12, -.72f, 8, 14);
        Land(-6, 5, 0, 10, 16);
        Land(-12, 9, 0, 4, 9);
        Land(0, 12, 0, 4, 8);
        Land(-9, -6, 0, 4, 8);
        Land(-3, -4, 0, 3, 6);
        Land(4, 11, 0, 2, 5);
        Land(6, -11, 0, 5, 10, true);
        Land(10, -15, 0, 2, 6);
        Land(0, -4, 0, 2, 4);
        Land(9.5f, 12.5f, 0, 10, 15);
        Land(-11, -3, 0, 4, 7);
        TerrainModifier mud = T(9.5f, 0, 12.5f, nt);
        mud.m_paintCleared = true;
        mud.m_paintRadius = 2.79f;
        mud.m_square = false;
        for (int x = -3; x <= 11; x += 2)
            Land(x, -11, -.72f, 1, 2.5f, true);
        Land(3, -15, -.32f, 2, 0, true);
        Land(1, -7, -.32f, 2, 0, true);
        Land(4, -17, -.10f, 1, 0, true);
        Land(6, -16, -.10f, 1, 0, true);
        Land(2, -2, 0, 2, 0);
        Land(0, -5, -.10f, 1, 0, true);
        P("SwampTree1", -6, 0, 10.2f, 72);
        P("SwampTree1", -10.8f, 0, 2.4f, 72);
        P("SwampTree1", -1.2f, 0, 10.4f, 174);
        P("SwampTree1_log", 2, .34f, -11, -22.5f);
        P("gas_flame", 9.5f, .5f, 12.5f);
    }
    static void Box(float x, float y, float z, float w, float h, float d, float angle = 0)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cube);
        g.transform.SetParent(bp);
        g.transform.position = V(x, y, z);
        g.transform.localScale = V(w, h, d);
        g.transform.rotation = Quaternion.Euler(0, 0, angle);
        g.GetComponent<Renderer>().sharedMaterial =
            new Material(Shader.Find("Standard")) { name = "preview timber", color = new Color(.44f, .31f, .22f) };
    }
    static void Mass(int i)
    {
        void Deck(float x, float y, float z, bool hut)
        {
            Box(x, y, z, hut ? 8 : 4, .25f, hut ? 6 : 2);
            foreach (int sign in new[] { -1, 1 })
                foreach (int side in new[] { -1, 1 })
                    Box(x + sign * (hut ? 3.8f : 1.8f), y / 2, z + side * (hut ? 2.8f : .9f), .38f, y, .38f);
            if (hut)
            {
                Box(x, y + 1, z, 4, 2, 4);
                foreach (int s in new[] { -1, 1 })
                    Box(x + s, y + 3, z, 3, .25f, 4.6f, -45 * s);
            }
            else
                Box(x, y + .6f, z - 1, 4, .9f, .16f);
        }
        Deck(-5, 4, 2, true);
        Deck(i == 1 ? -3 : -5, i == 1 ? 8 : 10, 2, true);
        Deck(i == 1 ? -12 : -11, i == 1 ? 13 : 14, -3, false);
        Box(-4, 2, -3, 9, .2f, 2, -26.565f);
        Box(-4, 6, -1, 9, .2f, 2, 26.565f);
        Box(-5, i == 1 ? 10.5f : 12, -3, 11, .2f, 2, -26.565f);
    }
    public static void Blocks()
    {
        Load();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        using (log = new StreamWriter(D + "check.txt"))
        {
            for (int i = 1; i <= 2; i++)
            {
                Site();
                Mass(i);
                Ground((x, z) => -.45f);
                Pictures("mass" + i);
                U.DestroyImmediate(root.gameObject);
            }
        }
    }
    static Vector3[] Probes() => new[] { V(2, 1, -11),  V(-2, -.72f, -11), V(8, -.72f, -11), V(1, 0, -3), V(-9, 4, -3),
                                         V(-6, 4, 1),   V(-9, 4, 5),       V(1, 8, -1),      V(-4, 8, 1), V(-7, 8, 1),
                                         V(-12, 13, 7), V(1, 0, 13),       V(13, 0, 13) };
}
