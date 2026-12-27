using System;
using System.IO;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using U = UnityEngine.Object;
public static partial class Fort259
{
    const string Small = "stone_wall_1x1", Pair = "stone_wall_2x1", Block4 = "stone_wall_4x2";
    static void Pit()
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
        void Land(int x, int z, float y, float r, float s = 0, bool square = true)
        {
            TerrainModifier m = T(x, y, z, nt);
            m.m_square = square;
            m.m_level = true;
            m.m_levelRadius = r;
            m.m_smooth = s > 0;
            m.m_smoothRadius = s;
            m.m_smoothPower = 2;
        }
        Land(0, 0, 0, 11, 18, false);
        for (int z = -6; z <= 9; z += 5)
            Land(-14, z, 5, 2, 10, false);
        Land(6, -13, 4, 3, 11, false);
        Land(-1, -17, 1, 1, 6, false);
        Land(4, -17, 3, 1, 6, false);
        Land(0, 0, 0, 9);
        Land(-9, -10, 0, 5);
        Land(-6, -12, 0, 4);
        Land(-7, 12, 0, 4);
        Land(-4, 12, 0, 3);
        for (int z = -5; z <= 10; z += 3)
            Land(-10, z, 0, 2);
        for (int z = -5; z <= 7; z += 4)
            Land(-14, z, 5, 2);
        Land(-14, 10, 4, 2);
        Land(-14, 14, 2, 2);
        Land(-11, 16, 1, 1, 3, false);
        Land(-14, -7, 5, 1);
        Land(-13, -7, 5, 1);
        for (int z = -14; z <= -10; z += 2)
        {
            Land(5, z, 3.86f, 1);
            Land(7, z, 3.86f, 1);
            for (int i = 3; i >= 0; i--)
                Land(-3 + 2 * i, z, i, 1);
        }
        // Continue the grade past the south edge. Leave no trough between the bank and the steps.
        Land(7, -16, 3.86f, 1);
        Land(6, -16, 3.86f, 1);
        Land(3, -16, 3, 1);
        Land(2, -16, 2, 1);
        Land(0, -16, 1, 1);
        Land(-2, -16, 0, 1);
        Land(-4, -16, 0, 1);
        Land(6, -7, 0, 1);
        TerrainModifier dirt = T(0, 0, 0, nt);
        dirt.m_square = false;
        dirt.m_paintCleared = true;
        dirt.m_paintRadius = 2.79f;
        P("gas_flame", 0, .5f, 0);
        P("Spawner_imp_respawn", -.66f, 1, 2.61f);
        P("Spawner_imp_respawn", 2.70f, 1, -.56f);
        P("Spawner_imp_respawn", -1.84f, 1, -1.84f);
        for (int i = 0; i < 4; i++)
            for (int z = -14; z <= -10; z += 2)
            {
                P("stone_stair", -3 + 2 * i, i - .034f * (1 + i), z - .2f, -90);
                if (i == 3)
                {
                    P(Pair, 4.5f, 3.36f, z - .2f, 90);
                    P(Pair, 5.5f, 3.36f, z - .2f, 90);
                }
            }
        for (int j = 0; j <= 6; j++)
        {
            int z = 4 * j - 12;
            for (int i = 0; i < 4; i++)
                P(Pair, -10, i + .5f, z);
            if (j < 5)
            {
                P(Pair, -10, 6.5f, z);
                if (j % 2 == 0)
                    P(Small, -9.5f, 7.5f, z);
                if (j < 4)
                {
                    P(Pair, -10, 6.5f, z + 1.5f, 90);
                    P(Small, -10, 6.5f, z + 3);
                }
            }
            if (j == 6)
                break;
            P("stone_arch", -9.5f, 3.5f, z + 1, -90);
            P("stone_arch", -9.5f, 3.5f, z + 3, 90);
            if (j < 5)
                P(Block4, -9.5f, 5, z + 2, 90);
            else
            {
                P(Pair, -9.5f, 4.5f, z + 1, 90);
                P(Small, -9.5f, 4.5f, z + 2.5f);
            }
            if (j == 0)
                continue;
            P(Block4, -10.5f, 5, z + 2, 90);
            for (int i = 0; i < (j < 5 ? 3 : 2); i++)
                P(Block4, -11.5f, 2 * i + 1, z + 2, 90);
            P(Pair, -9.5f, .5f, z + 1.5f, 90);
            P(Small, -9.5f, .5f, z + 3);
            P(Pair, -10.5f, .5f, z + 1.5f, 90);
            P(Small, -10.5f, .5f, z + 3);
            P("Pickable_ForestCryptRemains01", -9.24f, 1, z + 1.3f, j * 77);
            P("Pickable_ForestCryptRemains02", -9.36f, 1, z + 2.5f, j * 91);
        }
        for (int i = 0; i < 2; i++)
        {
            foreach (int z in new[] { -12, -8 })
                P(Block4, -13, 2 * i + 1, z);
            P(Block4, -14.5f, 2 * i + 1, -10, 90);
            P(Block4, -12.5f - 2 * i, 5, -10, 90);
            P(Block4, -11.5f - 2 * i, 5, -10, 90);
        }
        P(Block4, -10.5f, 5, -10, 90);
        P("Spawner_Skeleton", -11.2f, .3f, -10.4f);
        P("Spawner_Skeleton", -8, .3f, -8.9f);
        for (int i = 0; i < 3; i++)
            P(Pair, -8 + 2 * i, .52f, 12.8f, 12 * i, 0, i * 7);
        P("SwampTree1", -14, 5, -3, 76);
        P("SwampTree1", -14, 5, 6, 100);
        // The ground can shift half a metre under the outer stones.
        // Carry both middle stones down one more course at the low edge.
        P(Pair, -3, .32f, -15.7f);
        P(Pair, -1, .32f, -15.7f);
        P(Pair, -1, 1.32f, -15.7f);
        P(Pair, 1, 1.32f, -15.7f);
        P(Pair, 1, 2.32f, -15.7f);
        P(Pair, 3, 3.32f, -15.7f);
        foreach (int z in new[] { -5, 0, 4 })
            P("Bush01", -13.5f, 5, z, z * 37);
        P("Bush01", -8.25f, 0, 6.9f);
        P("Bush01", -8.5f, 0, -5.4f);
        P("Bush01", -8, 0, -12.8f);
        P("Bush01", 7, 3.86f, -15.8f);
        // Face the high edge of the landing with two courses of stone.
        P(Block4, 6.7f, .86f, -8.4f);
        P(Block4, 6.7f, 2.86f, -8.4f);
        P("Bush01", 7.7f, 0, -6.6f);
        P("Bush01", -6, 0, 13.3f);
        P("TreasureChest_swamp", -8.1f, 0, 10, 90);
    }
    public static void PreviewPit()
    {
        Id = "MWL_BonePit1";
        Load();
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        using (log = new StreamWriter(D + "preview.txt"))
        {
            log.AutoFlush = true;
            Pit();
            Ground((x, z) => -.58f + .24f * Mathf.PerlinNoise(x * .3f, z * .3f));
            Pictures("main");
        }
    }
    static void BoneShots(Transform scene, Light sun)
    {
        for (int i = 0; i < 2; i++)
        {
            string prefix = i == 0 ? "" : "night-";
            scene.Find("preview player").gameObject.SetActive(true);
            Shot(prefix + "main", V(5.7f, 7.9f, -17.8f), V(-5.3f, 2.6f, -5), 44);
            scene.Find("preview player").gameObject.SetActive(false);
            Shot(prefix + "stairs", V(7, 12, -9), V(-2, 1, -11), 62);
            Shot(prefix + "court", V(5, 1.65f, -6), V(-6, 2.4f, 3), 65);
            Shot(prefix + "passage", V(-5.6f, 1.65f, -10.9f), V(-11, 1.9f, -9.6f), 64);
            Shot(prefix + "chest", V(-4, 1.65f, 7.5f), V(-8.9f, 1.6f, 9.9f), 58);
            Shot(prefix + "far", V(39, 1.6f, -9), V(-6, 3, 0), 32);
            Shot(prefix + "plan", V(0, 39, -1), Vector3.zero, 51);
            sun.intensity = .25f;
            sun.color = new Color(.39f, .53f, .84f);
            Shader.SetGlobalColor("_SunColor", sun.color * sun.intensity);
            cam.backgroundColor = RenderSettings.fogColor = new Color(.062f, .09f, .14f);
            Color night = new Color(.22f, .27f, .36f);
            RenderSettings.ambientLight = night;
            UnityEngine.Rendering.SphericalHarmonicsL2 probe = new UnityEngine.Rendering.SphericalHarmonicsL2();
            probe.AddAmbientLight(night.linear);
            RenderSettings.ambientProbe = probe;
        }
    }
}
