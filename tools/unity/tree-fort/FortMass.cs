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
        Land(10, 2, 0, 9, 14);
        TerrainModifier mud = T(10, 0, 2, nt);
        mud.m_paintCleared = true;
        mud.m_paintRadius = 2.79f;
        mud.m_square = false;
        for (int x = -3; x <= 11; x += 2)
            Land(x, -11, -.72f, 1, 2.5f, true);
        Land(9, -14, 0, 1, 0, true);
        Land(3, -8, 0, 1, 0, true);
        P("SwampTree1", -12, 0, 3, 72);
        P("SwampTree1", -9, 0, 13, 142);
        P("SwampTree1", 4, 0, 11, 210);
        P("SwampTree1_log", 6, .66f, -11, -45);
        P("gas_flame", 10, .5f, 2);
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
        float a = i == 1 ? -6 : i == 2 ? -2 : -9, b = i == 1 ? 5 : i == 2 ? 10 : 8, c = i == 1 ? -6 : i == 2 ? -11 : 0;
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
        Deck(-6, 4, 3, true);
        Deck(a, 8, b, true);
        Deck(c, 10, b - 1, false);
        Box((a + c) / 2, 9, b - 1, Mathf.Abs(c - a), .24f, 2, c > a ? 16 : -16);
        Box(-4, 6, 7, 9, .2f, 2, 26);
        P("wood_stepladder", -3.5f, 2, -1, 180);
        P("wood_stepladder", -2.5f, 2, -1, 180);
        Box(-3, .4f, -4, 2, .8f, 1);
        for (int j = 0; j < 4; j++)
            P("wood_stair", -9, j, -7 + j * 2, 180);
    }
    public static void Blocks()
    {
        Load();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        using (log = new StreamWriter(D + "check.txt"))
        {
            for (int i = 1; i <= 3; i++)
            {
                Site();
                Mass(i);
                Ground((x, z) => 0);
                Pictures("mass" + i);
                U.DestroyImmediate(root.gameObject);
            }
        }
    }
    static Vector3[] Probes() => new[] { V(6, 1.32f, -11), V(10, -.72f, -11), V(1, -.72f, -11), V(-9, 0, -8),
                                         V(-9, 4, 1),      V(-6, 4, 3),       V(-9, 4, 7),      V(1, 8, 7),
                                         V(-2, 8, 9),      V(-3, 8, 13),      V(-11, 10, 9),    V(8, 0, 7),
                                         V(14, 0, 0) };
}
