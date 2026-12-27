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
            for (int y = 2; y <= h; y += 4)
                P("wood_pole_log_4", x, y, z);
            if (h == 13)
                P("wood_pole", x, 12.5f, z);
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

        // Narrow shared bent. Keep the two stair lanes free of posts.
        Deck(-10, 4, 0, 8, 4);
        // Join the west sill to the trunk. Its support still comes from the main deck.
        P("wood_floor_1x1", -10.5f, 4, 2.5f);
        Deck(-8, 4, -2, 6, 2);
        Deck(-10, 4, 4, 2, 2);
        Deck(-10, 4, -4, 2, 4);
        Deck(-8, 8, 0, 10, 4);
        Deck(0, 8, -2, 2, 2);
        Deck(0, 8, 4, 2, 4);
        Deck(-14, 13, 6, 4, 2);
        foreach (int x in new[] { -8, -6, -2, 0 })
            foreach (int z in new[] { 0, 4 })
                Post(x, 8, z);
        foreach (int x in new[] { -14, -10 })
            foreach (int z in new[] { 6, 8 })
                Post(x, 13, z);
        Post(-4, 4, -2);
        Post(-4, 8, 6);
        Post(-4, 8, 4);
        Post(2, 8, -2);
        Post(2, 8, 8);
        Post(-4, 8, 8);
        Post(-8, 4, 6);
        Post(-10, 4, -4);
        Post(-8, 4, -4);
        Post(-8, 4, -2);
        // Log stairs and two returning flights.
        for (int i = 0; i < 4; i++)
        {
            P("wood_stair", -1 - 2 * i, i, -3, 90);
            P("wood_stair", -7 + 2 * i, 4 + i, 5, -90);
        }
        for (int i = 0; i < 5; i++)
            P("wood_stair", -1 - 2 * i, 8 + i, 7, 90);
        foreach (int s in new[] { -1, 1 })
        {
            // Keep the diagonal. Fixed log stringers carry both plank lanes.
            void Bridge(string name, float x, float y, float z, float yaw = 0)
            {
                Vector3 p = V(2, 0, -11) + Quaternion.Euler(0, -22.5f, 0) * V(x, y, z);
                P(name, p.x, p.y, p.z, yaw - 22.5f);
            }
            foreach (int x in new[] { -1, 1 })
            {
                Bridge("wood_stair", x, -.22f, s * 4, s > 0 ? 0 : 180);
                Bridge("wood_floor", x, .78f, s * 2);
                if (s == 1)
                    Bridge("wood_wall_log_4x0.5", x, .49f, 0, 90);
                Bridge("wood_pole2", x, -.5f, s * 2);
                if (s == 1)
                    Bridge("wood_floor", x, .78f, 0);
            }
            // The front half of the lower roof projects past the upper deck.
            foreach (int j in new[] { 1, 3 })
            {
                P("wood_roof_45", -6 + s, 7, j - 2, s * 90);
                P("wood_roof_45", -4 + s, 11, j, s * 90);
                if (s == 1 || j == 1)
                    P("woodwall", -6 + 2 * s, 5, j - 2, 90 * s);
                if (j == 3)
                    P("woodwall", -4 + 2 * s, 9, j, 90 * s);
            }
            foreach (int z in new[] { 0, 4 })
            {
                P("woodwall", -6 + s, 5, z - 2, z == 0 ? 180 : 0);
                if (z == 0)
                    P("wood_wall_roof_45", -6 + s, 6, -2, s > 0 ? 180 : 0);
                if (z == 4 || s == -1)
                    P("woodwall", -4 + s, 9, z, z == 0 ? 180 : 0);
                else
                    P("wood_wall_half", -4 + s, 8.5f, z, 180);
                if (z == 0 || s == 1)
                    P("wood_wall_roof_45", -4 + s, 10, z, s > 0 ? 180 : 0);
            }
        }
        // The stair on the fire side ends above the snapped timbers.
        P("wood_stair", -1, 3, -1, 90);
        P("wood_pole2", .6f, .75f, -2, 0, 9, 14);
        P("wood_pole2", 1.1f, .52f, 0, 0, -9, -12);
        P("wood_beam", 1.45f, .25f, -1, 87, 0, 23);
        foreach (int z in new[] { 0, 4 })
        {
            P("wood_log_45", -7, 3, z, 0);
            P("wood_log_45", -3, 3, z, 180);
            P("wood_log_45", -7, 7, z, 0);
            P("wood_log_45", -1, 7, z, 180);
        }
        foreach (int z in new[] { 6, 8 })
        {
            P("wood_log_45", -13, 12, z);
            P("wood_log_45", -11, 12, z, 180);
        }
        P("wood_log_45", 1, 7, -2, 180);
        Rail(-13, 13, 6);
        Rail(-11, 13, 6);
        Rail(-14, 13, 7, 90);
        Rail(-13, 13, 8);
        P("wood_pole", -10, 13.5f, 8);
        P("wood_pole", -14, 14.5f, 6);
        Rail(-10, 4, -3, 90);
        Rail(-9, 4, -4);
        Rail(-10, 4, 1, 90);
        Rail(1, 8, -2);
        Rail(2, 8, -1, 90);
        Rail(2, 8, 1, 90);
        Rail(-7, 8, 0);
        Rail(-3, 4, -2);
        P("TreasureChest_swamp", -7, 8.1f, 3.4f, 180);
        P("Spawner_Wraith", -9, 4.3f, 3);
        P("Spawner_imp_respawn", 8.84f, 1, 15.11f);
        P("Spawner_imp_respawn", 12.2f, 1, 11.94f);
        P("Spawner_imp_respawn", 7.66f, 1, 10.66f);
    }
}
