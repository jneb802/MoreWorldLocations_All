using System.Linq;
using UnityEngine;
using UnityEditor.SceneManagement;
using System.IO;
public static partial class Fort259
{
    static bool Ships => Id == "MWL_StrandedShips1";
    static void Slip()
    {
        root = new GameObject(Id).transform;
        bp = new GameObject("Blueprint").transform;
        bp.SetParent(root, false);
        Location l = root.gameObject.AddComponent<Location>();
        l.m_exteriorRadius = 20;
        l.m_clearArea = true;
        l.m_noBuild = l.m_hasInterior = false;
        l.m_discoverLabel = "";
        l.m_enemyMinLevelOverride = l.m_enemyMaxLevelOverride = -1;
        nt = 0;
        void Land(int x, int z, float y, int r, int blend = 0)
        {
            TerrainModifier m = T(x, y, z, nt);
            m.m_square = r != 5 || x != 0;
            m.m_level = true;
            m.m_levelRadius = r;
            m.m_smooth = blend > 0;
            m.m_smoothPower = 2;
            m.m_smoothRadius = blend;
        }
        Land(0, 0, -.38f, 17, 24);
        foreach (int s in new[] { -1, 1 })
        {
            Land(0, 6 * s, 0, 5);
            if (s < 0)
                Land(0, 0, 0, 3);
            Land(s * 5, 0, -.2f, 2);
            Land(s * 13, 0, 0, 5);
            Land(s * 13, s * 7, 0, 4);
            P("gas_flame", 0, .5f, 6 * s);
            TerrainModifier mud = T(0, 0, 6 * s, nt);
            mud.m_paintCleared = true;
            mud.m_square = false;
            mud.m_paintRadius = 2.79f;
            float cx = s < 0 ? -9.38f : 9.1f, cz = s < 0 ? -1 : 7.85f, yaw = s * 42;
            Land((int)cx, (int)cz, 0, 5);
            foreach (string part in new[] { "bow", "stern", "bottomboards", "dragonhead", "sternpost" })
            {
                if (s > 0 && (part == "stern" || part == "sternpost"))
                    continue;
                GameObject g = P("shipwreck_karve_" + part, cx, 1.35f, cz, yaw, s < 0 ? 13 : 9, s * 5);
                log.WriteLine(part + " " + B(g));
            }
            for (int i = -2; i <= (s < 0 ? 1 : 2); i++)
            {
                float z = cz + i * 1.7f, x = cx + s * i * 1.41f + (i == -2 ? s * .62f : 0);
                float h = Mathf.Max(.3f, 1.28f - i * (s < 0 ? .41f : .25f));
                P("wood_pole2", x, h - 1, z);
                if (h > 1.8f)
                    P("wood_pole2", x, .7f, z);
                P("wood_beam", x, h, z, yaw);
                foreach (int side in new[] { -1, 1 })
                {
                    if (i <= 0 && (i != -1 || s > 0))
                        P("wood_pole2", x + side * 1.24f, .85f, z, 0, 0, side * 23);
                    if (s > 0 && i >= -1)
                    {
                        if (i == 2)
                            P("wood_pole2", x + side * .8f, .45f, z);
                        P("wood_pole2", x + side * 1.05f, h + .72f, z, yaw, 0, -24 * side);
                        P("wood_pole2", x + side * 1.74f, h + 2.35f - i * .14f, z, yaw, 0, -(10 + 5 * i) * side);
                    }
                }
            }
            for (int i = -5; i <= 4; i++)
                P("stake_wall", s * 15.4f, s < 0 || i >= -2 ? 0 : -.38f, i * 2, 90 * s);
            for (int j = 1; j < 5; j++)
                P("stake_wall", s * (j * 2 + 1), j < 5 ? -.38f : 0, 13, 180);
            Land(s * 13, 10, 0, 3);
            if (s < 0)
                P("Bush01", s * 8, 0, -11);
            if (s < 0)
                P("wood_stair", cx - 1.04f, 1.23f, cz + 2.58f, yaw - 90);
            P("wood_stair", cx - s * .7f, 1.85f, cz + .64f, yaw + s * 90);
        }
        P("Spawner_imp_respawn", -.66f, 1, -3.39f);
        P("Spawner_imp_respawn", 2.70f, 1, -6.56f);
        P("Spawner_imp_respawn", -1.84f, 1, 4.16f);
        Land(-10, -10, 0, 5);
        Land(9, -10, 0, 5);
        for (int i = -7; i <= 5; i++)
        {
            if (i != -1 && i <= 1)
                P("wood_floor", 9, 0, i * 2);
            if (i < -1)
                P("wood_floor", 7, 0, i * 2);
            if (i < -2)
            {
                P("wood_floor", 10, 1, i * 2);
                P("wood_pole2", 10, 0, i * 2);
            }
        }
        P("shipwreck_karve_chest", 8.7f, 0, 10.7f, 270);
        P("wood_stair", 8, 0, -10, -90);
    }
    public static void PreviewShips()
    {
        Id = "MWL_StrandedShips1";
        Load();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        using (log = new StreamWriter(D + "preview.txt"))
        {
            labelOnly = true;
            Water = -.16f;
            Slip();
            Ground((x, z) => -.55f + .25f * Mathf.PerlinNoise(x * .3f, z * .3f));
            Pictures("main");
        }
    }
    static void ShipRoutes()
    {
        foreach (int s in new[] { -1, 1 })
        {
            Vector3 lo = V(0, 0, s * 6), hi = V(0, 14, s * 6);
            Collider[] hit =
                Physics.OverlapCapsule(lo, hi, 5, walkMask, ignore).Where(c => c.gameObject != ground).ToArray();
            log.WriteLine($"Inside radius 5 jet {s} count {hit.Length} " +
                          string.Join(",", hit.Select(c => c.GetComponentInParent<ZNetView>()?.name)));
            float distance = 4;
            while (distance < 9 &&
                   !Physics.OverlapCapsule(lo, hi, distance, walkMask, ignore)
                        .Any(c => c.GetComponentsInParent<Transform>().Any(t => t.name.Contains("shipwreck"))))
                distance += .02f;
            log.WriteLine($"Hull radius {s} {distance:F2}");
            foreach (float d in new[] { -.65f, 0, .65f })
            {
                float x = s * 3.55f + d;
                Line("slip", x, new[] { V(x, 0, -13), V(x, 0, 11), V(0, 0, 11.6f), V(0, 0, 14) });
            }
        }
        foreach (float d in new[] { -.55f, 0, .55f })
        {
            Line("switch", d, new[] { V(-4, 0, d), V(3.5f, 0, d) });
            Line("dock", d,
                 new[] { V(4, 0, -10 + d), V(7, 0, -10 + d), V(9, 1, -10 + d), V(10, 1, -10 + d), V(10, 1, -7) });
            Line("cargo", d, new[] { V(3.65f, 0, 10.7f + d), V(7.15f, 0, 10.7f + d) });
        }
    }
    static void ShipShots(string prefix, Transform scene)
    {
        Shot(prefix + "main", V(2.8f, 1.6f, -17), V(-.25f, 2.7f, -3), 46);
        scene.Find("preview player").gameObject.SetActive(false);
        Shot(prefix + "far", V(12, 2, -38.16f), V(0, 2.4f, -2), 30);
        if (labelOnly)
            return;
        Shot(prefix + "dock", V(5, 2, -14), V(9, 1, -9), 64);
        Shot(prefix + "slip", V(-3, 1.65f, -9), V(1, 2, 0), 72);
        Shot(prefix + "prow", V(-2, 1.6f, -9), V(-6, 3, -5), 60);
        Shot(prefix + "cargo", V(6.4f, 1.6f, 10), V(8.7f, .6f, 10.7f), 70);
        Shot(prefix + "plan", V(0, 46, -1), Vector3.zero, 48);
    }
}
