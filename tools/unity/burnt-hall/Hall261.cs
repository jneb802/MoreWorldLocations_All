using System;
using UnityEngine;
using UnityEditor;
using System.IO;
using UnityEditor.SceneManagement;
public static partial class Fort259
{
    static bool Hall => Id == "MWL_BurntHall1";
    static void Feast()
    {
        root = new GameObject(Id).transform;
        bp = new GameObject("Blueprint").transform;
        bp.SetParent(root, false);
        Location location = root.gameObject.AddComponent<Location>();
        location.m_exteriorRadius = 20;
        location.m_clearArea = true;
        location.m_discoverLabel = "";
        location.m_noBuild = location.m_hasInterior = false;
        location.m_enemyMinLevelOverride = location.m_enemyMaxLevelOverride = -1;
        nt = 0;
        void Mud(int x, int z, float y, int radius, int smooth = 0)
        {
            TerrainModifier m = T(x, y, z, nt);
            m.m_level = true;
            m.m_levelRadius = radius;
            m.m_smooth = smooth > 0;
            m.m_smoothRadius = smooth;
            m.m_smoothPower = 2;
        }
        Mud(0, 0, -.38f, 15, 22);
        Mud(0, 0, 0, 9);
        foreach (int s in new[] { -1, 1 })
        {
            Mud(0, s * 10, 0, 6);
            for (int z = -12; z <= 12; z += 4)
                Mud(s * 11, z, -.38f, 2);
            Mud(s * 8, 0, -.38f, 2);
            Mud(s * 8, -17, -.38f, 2);
            Mud(s * 3, -17, -.33f, 1);
        }
        Mud(0, -18, 0, 2);
        Mud(0, -19, 0, 1);
        TerrainModifier dirt = T(0, 0, 0, nt);
        dirt.m_paintCleared = true;
        dirt.m_square = false;
        dirt.m_paintRadius = 2.79f;
        P("gas_flame", 0, .5f, 0);
        P("Spawner_imp_respawn", -.66f, 1, 2.61f);
        P("Spawner_imp_respawn", 2.70f, 1, -.56f);
        P("Spawner_imp_respawn", -1.84f, 1, -1.84f);
        P("Spawner_Draugr", 2.9f, .4f, 12.55f);
        for (int i = 0; i < 3; i++)
            P("wood_floor", 0, 0, -15 - 2 * i);
        foreach (int s in new[] { -1, 1 })
        {
            foreach (int x in new[] { -5, -3, -1, 1, 3, 5 })
                for (int z = 7; z <= 13; z += 2)
                {
                    P("wood_floor", x, 0, s * z);
                    P("wood_roof_45", x, 8.25f - Math.Abs(x), s * z, Math.Sign(x) * 90);
                }
            foreach (int side in new[] { -1, 1 })
            {
                foreach (int z in new[] { 7, 10, 14 })
                {
                    P("wood_pole2", side * 5.85f, 1, s * z);
                    P("wood_beam", side * 5.85f, 2.12f, s * (z == 14 ? 13 : z), 90);
                }
                foreach (int z in new[] { 9, 14 })
                {
                    P("wood_pole_log_4", side * 4, 2, s * z);
                    P("wood_pole_log_4", side * 2, 2, s * z);
                    P("wood_pole2", side * 2, 5, s * z);
                    P("wood_beam_45", side * 3, 5, s * z, side < 0 ? 0 : 180);
                    P("wood_beam_45", side, 7, s * z, side < 0 ? 0 : 180);
                }
                for (int z = 9; z <= 13; z += 2)
                {
                    P("wood_beam", side * 4, 4, s * z, 90);
                    P("wood_beam", side * 2, 6, s * z, 90);
                    if (side > 0 || s == 1 && z >= 11)
                        P("woodwall", side * 5.85f, 1, s * z, 90 * side);
                }
                for (int x = 1; x <= 5; x += 2)
                    P("wood_beam", side * x, 2.2f, s * 14);
                P("wood_log_45", side * .42f, 8.5f, s * 14, side < 0 ? 0 : 180);
                P("woodwall", side * 5, 1, s * 14);
                if (s == 1)
                    P("woodwall", side * 3, 1, 14);
                P("wood_beam", side * 1, 4, s * 14);
                P("woodwall", side * 1, 3, s * 14);
                P("woodwall", side * 1, 5, s * 14);
                P("wood_wall_roof_45", side * 3, 5, s * 14, side < 0 ? 0 : 180);
                P("wood_wall_roof_45", side, 7, s * 14, side < 0 ? 0 : 180);
                P("piece_table", side * 3, .1f, s > 0 ? 9.65f : -10, 90);
                P("piece_bench01", side * 4.85f, .1f, s * 10, 90);
                P("wood_pole2", side * 5.8f, 1, s * 7.4f);
                P("wood_pole", side * 5.8f, 2.42f, s * 7.4f, 0, 0, s * 12);
                if (side > 0 || s == 1)
                    P("vines", side * 5.98f, 1.7f, s * 11, -side * 90);
            }
            for (int z = 7; z <= 13; z += 2)
                P("wood_beam", 0, 8, s * z, 90);
            for (int n = 0; n < 3; n++)
            {
                P("wood_log_45", -5 + n * 2, 3.15f + n * 2, s * 5.8f, 0, 0, 5 * s);
                if (n < 2)
                    P("wood_beam", -4 + 2 * n, 4 + n * 2, s * (n == 0 ? 5 : 5.9f), 90, 8 * s);
            }
            P("wood_beam", -5.8f, 2.1f, s * 5, 90, 18 * s);
            P("wood_pole2", -4, 4.7f, s * 5.75f, 0, 0, 11 * s);

            P("wood_wall_half", 3, .55f, s * 9);
            P("Bush01", -6, 0, s * 12);
            P("wood_pole_log_4", -5.7f, 2, s * 7.75f, 19, 0, 14 * s);
            P("wood_log_45", -4.1f, 4.7f, s * 6.6f, 0, 0, 15 * s);
            P("Bush01", 5.9f, 0, s * 12);
            P("SwampTree1", s * 11, -.44f, 9, s * 77);
            P("SwampTree1", s * 12, -.44f, s > 0 ? -7 : 5, s * 101);
        }
        P("woodwall", -1, 1, 14);
        P("woodwall", 1, 1, 14);
        P("piece_throne01", 0, .1f, 10.83f, 180);
        P("piece_bench01", 0, .1f, 13.58f);
        P("Tankard", -.84f, .79f, 13.58f);
        P("CookedMeat", 0, .76f, 13.58f);
        P("CookedMeat", .83f, .76f, 13.58f);
    }
    static void HallRoutes()
    {
        foreach (float z in new[] { 12.54f, 12.64f, 12.74f })
            Line("behind", z, new[] { V(-4.3f, .1f, z), V(-3.34f, .1f, z), V(4.3f, .1f, z) });
        foreach (float x in new[] { -.44f, 0, .44f })
        {
            Line("porch", x, new[] { V(x, .1f, -19), V(x, 0, -6), V(x, 0, -3) });
            foreach (int s in new[] { -1, 1 })
            {
                Line("bench", s,
                     new[] { V(x, 0, 4), V(x, 0, 8.5f), V(1.32f * s, 0, 9.63f), V(1.45f * s, 0, 10),
                             V(1.45f * s, 0, 12) });
                Line("breach", s, new[] { V(s * 12, 0, x), V(s * 4, 0, x) });
            }
        }
        Line("ring", 0,
             System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(
                 System.Linq.Enumerable.Range(0, 361), i => Quaternion.Euler(0, i, 0) * V(0, 0, 6.7f))));
    }
    public static void PreviewHall()
    {
        Id = "MWL_BurntHall1";
        Load();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        using (log = new StreamWriter(D + "preview.txt"))
        {
            labelOnly = true;
            Water = -.14f;
            Feast();
            Ground((x, z) => -.58f + .24f * Mathf.PerlinNoise(x * .3f, z * .3f));
            Pictures("main");
        }
    }
    static void HallShots(string prefix, Transform scene)
    {
        Shot(prefix + "main", V(-25, 2.55f, -20), V(-2, 3.8f, -6), 39);
        scene.Find("preview player").gameObject.SetActive(false);
        if (labelOnly)
            return;
        Shot(prefix + "stairs", V(0, 1.65f, -18), V(0, 1.6f, 0), 62);
        Shot(prefix + "court", V(-9, 1.6f, -2), V(0, 2, 0), 76);
        Shot(prefix + "passage", V(0, 1.65f, -9), V(0, 1.6f, 8), 73);
        Shot(prefix + "chest", V(-1.15f, 1.72f, 11.8f), V(0, .7f, 13), 61);
        Shot(prefix + "far", V(-32, 2, -24), V(0, 3, 0), 34);
        Shot(prefix + "plan", V(0, 43, -1), Vector3.zero, 52);
    }
}
