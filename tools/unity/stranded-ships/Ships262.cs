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
            foreach (string part in new[] { "bow", "stern", "bottomboards", "sternpost", "dragonhead" })
            {
                GameObject g = P("shipwreck_karve_" + part, s * 12.5f, 1.45f, s * 2, s < 0 ? -20 : 160, 3, 3 * s);
                log.WriteLine(part + " " + B(g) + " " + Use(g));
            }
            for (int i = -2; i <= 2; i++)
            {
                float z = s * 2 + i * 2.5f;
                float x = s * 12.5f - i * .90f + (i * s == 2 ? s * .55f : 0);
                P("wood_pole2", x, .65f, z);
                P("wood_beam", x, 1.35f, z);
                if (i * s != -2)
                    foreach (int side in new[] { -1, 1 })
                        P("wood_pole2", x + side * 1.23f, .83f, z, 0, 0, side * 22);
            }
            P("wood_stair", s * 11.65f, 1.96f, s * 1.69f, s > 0 ? 70 : -110);
            for (int i = -3; i <= 3; i++)
                if (i * s > 0)
                    P("stake_wall", s * 16.5f, 0, s * 2 + i * 2, 90 * s);
            P("SwampTree1", s * 15, 0, s * 10, s * 42);
            P("Bush01", s * 11, 0, s * 9);

            P("Bush01", s * 10, 0, s * 8);
        }
        P("Spawner_imp_respawn", -.66f, 1, -3.39f);
        P("Spawner_imp_respawn", 2.70f, 1, -6.56f);
        P("Spawner_imp_respawn", -1.84f, 1, 4.16f);
        Land(12, -9, 0, 5);
        for (int i = 0; i < 8; i++)
        {
            P("wood_floor", 10, 0, -12 + 2 * i);
            if (i != 4)
                P("wood_floor", 12, 0, -12 + 2 * i);
        }
        P("shipwreck_karve_chest", 12, 0, -4, 270);
        for (int z = -11; z <= -5; z += 2)
        {
            P("wood_floor", 14, 1, z);
            P("wood_pole2", 14, 0, z);
            P("stake_wall", 15.3f, 0, z, 90);
        }
        P("wood_stair", 12, 0, -10.94f, -90);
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
            Collider[] lane =
                Physics.OverlapBox(V(s * 7, .94f, 0), V(1.999f, .939f, 13), Quaternion.identity, walkMask, ignore);
            log.WriteLine($"LANE {s} " + string.Join(",", lane.Where(c => c.gameObject != ground)
                                                              .Select(c => c.GetComponentInParent<ZNetView>()?.name)));
            foreach (int r in new[] { 5, 8 })
            {
                Collider[] hit =
                    Physics.OverlapCapsule(V(0, 0, s * 6), V(0, 14, s * 6), r, walkMask, ignore)
                        .Where(c => c.gameObject != ground && (r == 5 || c.GetComponentsInParent<Transform>().Any(
                                                                             t => t.name.Contains("shipwreck"))))
                        .ToArray();
                log.WriteLine($"Inside radius {r} jet {s} count {hit.Length} " +
                              string.Join(",", hit.Select(c => c.name)));
            }
            foreach (float d in new[] { -.65f, 0, .65f })
            {
                float x = s * 7 + d;
                Line("slip", x, new[] { V(x, 0, -13), V(x, 0, 13) });
            }
        }
        foreach (float d in new[] { -.55f, 0, .55f })
        {
            Line("switch", d, new[] { V(-7, 0, d), V(7, 0, d) });
            Line("dock", d,
                 new[] { V(7, 0, -11 + d), V(10, 0, -11 + d), V(11, 0, -11 + d), V(13, 1, -11 + d), V(14, 1, -11 + d),
                         V(14, 1, -7) });
            Line("cargo", d, new[] { V(10 + d, 0, -11), V(10 + d, 0, -4) });
        }
    }
    static void ShipShots(string prefix, Transform scene)
    {
        Shot(prefix + "main", V(-5, 1.58f, -20), V(-2.7f, 2.4f, -4), 61);
        scene.Find("preview player").gameObject.SetActive(false);
        Shot(prefix + "far", V(6, 2.4f, -39.55f), V(0, 2.4f, -2), 32);
        if (labelOnly)
            return;
        Shot(prefix + "dock", V(8, 2, -14), V(13, 1, -9), 64);
        Shot(prefix + "slip", V(-6, 1.65f, -8), V(1, 2, 0), 72);
        Shot(prefix + "prow", V(-7, 1.6f, -12), V(-11, 2, -6), 60);
        Shot(prefix + "cargo", V(10, 1.6f, -4), V(12, .7f, -4), 70);
        Shot(prefix + "plan", V(0, 46, -1), Vector3.zero, 48);
    }
}
