using UnityEngine;
public static partial class Fort259
{
    static void Build()
    {
        void Deck(int x, int y, int z, int w, int d)
        {
            for (int i = 1; i < w; i += 2)
                for (int j = 1; j < d; j += 2)
                    P("wood_floor", x + i, y, z + j);
        }
        void Post(int x, int h, int z)
        {
            for (int y = 2; y < h; y += 4)
                P("wood_pole_log_4", x, y, z);
            if (h == 10)
                P("wood_pole2", x, 9, z);
        }
        System.Collections.Generic.HashSet<Vector3> posts = new System.Collections.Generic.HashSet<Vector3>();
        void Rail(int x, int y, int z, int yaw = 0)
        {
            P("wood_beam", x, y + 1, z, yaw);
            foreach (int s in new[] { -1, 1 })
            {
                Vector3 p = V(x + (yaw == 0 ? s : 0), y + .5f, z + (yaw == 0 ? 0 : s));
                if (posts.Add(p))
                    P("wood_pole", p.x, p.y, p.z);
            }
        }
        void Hut(int x, int y, int z, bool upper)
        {
            foreach (int s in new[] { -1, 1 })
            {
                for (int j = -1; j <= 1; j += 2)
                {
                    if (j == 1 || !upper)
                        P("woodwall", x + 2 * s, y + 1, z + j, s * 90);
                    P("wood_roof_45", x + s, y + 3, z + j, s * 90);
                    P("wood_wall_roof_45", x + s, y + 2, z + j * 2, s == 1 ? 180 : 0);
                    if (upper && j == -1 && s == 1)
                        P("wood_wall_half", x + s, y + .5f, z - 2, 180);
                    else if (upper || j == 1 || s == 1)
                        P("woodwall", x + s, y + 1, z + j * 2, j < 0 ? 180 : 0);
                }
            }
        }
        Deck(-10, 4, 0, 8, 6);
        Deck(-10, 4, 6, 2, 2);
        Deck(-6, 8, 8, 8, 6);
        Deck(0, 8, 6, 2, 2);
        Deck(-14, 10, 8, 4, 2);
        Hut(-6, 4, 4, false);
        Hut(-2, 8, 10, true);
        foreach (int x in new[] { -10, -8, -4, -2 })
            foreach (int z in new[] { 0, 6 })
                Post(x, 4, z);
        foreach (int x in new[] { -6, -4, 0, 2 })
            foreach (int z in new[] { 8, 14 })
                Post(x, 8, z);
        foreach (int x in new[] { -14, -10 })
            foreach (int z in new[] { 8, 10 })
                Post(x, 10, z);
        P("wood_pole2", -10, 1, -4);
        P("wood_pole2", -8, 1, -4);
        Post(-6, 4, 6);
        Post(2, 8, 6);
        Post(-8, 4, 8);
        for (int i = 0; i < 4; i++)
        {
            P("wood_stair", -9, i, -7 + i * 2, 180);
            P("wood_stair", -7 + i * 2, 4 + i, 7, -90);
        }
        for (int i = 0; i < 2; i++)
            P("wood_stair", -7 - i * 2, 8 + i, 9, 90);
        foreach (int s in new[] { -1, 1 })
        {
            P("wood_stair", 6 - s * 2.885f, 0, -11 + s * 2.885f, s > 0 ? -45 : 135);
            P("wood_stepladder", -3 + .5f * s, 2, -1, 180);
            P("wood_pole2", -3 + s, .73f, -3.7f, 0, 12 * s, 9 * s);
            P("wood_beam", -3 + s, .4f, -4.6f, 90, 0, 24 * s);
        }
        foreach (int z in new[] { 0, 6 })
            foreach (int x in new[] { -10, -2 })
                P("wood_log_45", x + (x == -10 ? 1 : -1), 3, z, x == -10 ? 0 : 180);
        foreach (int z in new[] { 8, 14 })
            foreach (int x in new[] { -6, 2 })
                P("wood_log_45", x + (x == -6 ? 1 : -1), 7, z, x == -6 ? 0 : 180);
        foreach (int z in new[] { 8, 10 })
            P("wood_log_45", -13, 9, z);
        Rail(-13, 10, 8);
        Rail(-13, 10, 10);
        Rail(-11, 10, 10);
        Rail(-14, 10, 9, 90);
        Rail(-10, 4, 3, 90);
        Rail(-5, 4, 0);
        Rail(-2, 4, 3, 90);
        Rail(2, 8, 9, 90);
        Rail(1, 8, 6);
        Rail(2, 8, 7, 90);
        Rail(-10, 4, 5, 90);
        P("wood_log_45", -11, 9, 8, 180);
        P("wood_log_45", -11, 9, 10, 180);
        Rail(-3, 8, 14);
        Rail(-6, 8, 13, 90);
        P("TreasureChest_swamp", -4.9f, 8.1f, 13, 90);
        P("Spawner_Wraith", -9, 4.3f, 1);
        P("Spawner_imp_respawn", 9.34f, 1, 4.61f);
        P("Spawner_imp_respawn", 12.70f, 1, 1.44f);
        P("Spawner_imp_respawn", 8.16f, 1, .16f);
    }
}
