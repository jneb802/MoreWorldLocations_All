using UnityEngine;
using System;
public static partial class Sap256
{
    static void Finish()
    {
        const string peak = "rock_mistlands2", ridge = "rock_mistlands1", floor = "wood_floor",
                     light = "dvergrprops_lantern_standing";
        // The two spurs carry the stair landings. Keep their tops below the stair.
        Stone(peak, -11, 0, -8, 3, 3.3f, 4, 30);
        Stone(peak, -10, 1, 1, 3, 4, 4, 140);
        Stone(peak, -16.7f, 1, -5, 3.3f, 4.9f, 4, 25, 8);
        Stone(peak, -12, 0, 6, 3, 3.7f, 3, 100);
        Stone(ridge, -12, 8, 1, 2, 5, 1.5f);
        Stone(peak, -9, 0, -8, 2, 3.25f, 3, 0);
        Stone(peak, -9, 0, -1, 2.2f, 4.45f, 3, 60);
        // Upright facets at the corners. Seat each summit in the floor.
        void Buttress(float x, float z, float yaw, float w, float d, float top)
        {
            GameObject g = P("cliff_mistlands2", x, 0, z, yaw);
            if (!Sync(g))
                throw new Exception("cliff scale");
            g.transform.localScale = V(w, .52f, d);
            MeshCollider mesh = g.GetComponentInChildren<MeshCollider>();
            Vector3 summit = Vector3.down * 100;
            foreach (Vector3 v in mesh.sharedMesh.vertices)
            {
                Vector3 p = mesh.transform.TransformPoint(v);
                if (p.y > summit.y)
                    summit = p;
            }
            g.transform.position += V(x, top, z) - summit;
        }
        Buttress(8.6f, -1.4f, 130, .22f, .23f, 11.7f);
        Buttress(15.4f, -1.4f, 40, .22f, .23f, 11.7f);
        Buttress(8.6f, 5.4f, 225, .22f, .23f, 11.7f);
        Buttress(15.4f, 5.4f, 310, .22f, .23f, 11.7f);
        Buttress(11.6f, -1.15f, 0, .32f, .16f, 11.73f);
        Buttress(12.25f, 5.3f, 180, .32f, .17f, 11.8f);
        Buttress(8.55f, 2, 90, .26f, .17f, 11.78f);
        Buttress(15.55f, 2, 270, .26f, .17f, 11.8f);
        Buttress(12, -5, 90, .32f, .17f, 8.85f);
        // Upright faces hide the exposed soil below the grass.
        Buttress(-7.45f, -.75f, 180, .23f, .26f, 11.8f);
        Buttress(17.35f, -.7f, 35, .25f, .30f, 11.8f);
        // Grass is generated on exposed, level terrain. Birch checks terrain only.
        void Ledge(float x, float y, float z, float radius, int order)
        {
            TerrainModifier m = T(x, y, z, order);
            m.m_square = false;
            m.m_level = true;
            m.m_levelRadius = radius;
        }
        Ledge(12, 11.25f, 2, 4, 3);
        Ledge(-12, 11.6f, 1, 2.25f, 4);
        Ledge(-10, 11.6f, 1, 2.3f, 4);
        Ledge(-8, 11.91f, 0, 1.65f, 5);
        Ledge(8, 11.91f, 0, 1.65f, 6);
        Ledge(17, 11.9f, 0, 1.7f, 7);
        void Post(float x, float y, float z)
        {
            Physics.SyncTransforms();
            float foot = -3;
            foreach (RaycastHit hit in Physics.RaycastAll(V(x, y, z), Vector3.down, 25, -1,
                                                          QueryTriggerInteraction.Ignore))
                if (hit.collider.GetComponentInParent<Destructible>())
                    foot = Mathf.Max(foot, hit.point.y - .12f);
            for (float top = y; top > foot; top -= 4)
                P("wood_pole_log_4", x, top - 2, z);
        }
        // A return flight along the back of the cliff.
        for (int i = 0; i < 6; i++)
        {
            Stair("wood_stair", -17, i, 5 + 2 * i, 0);
            Stair("wood_stair", -11, 6 + i, 15 - 2 * i, 180);
        }
        for (int x = -17; x <= -11; x += 2)
            P(floor, x, 6, 17);
        foreach (int x in new[] { -17, -11 })
        {
            for (int i = 0; i < 3; i++)
                Post(x, (x == -17 ? 2 + 2 * i : 10 - 2 * i) - .2f, 8 + i * 4);
            Post(x, 5.8f, 17.7f);
        }
        Post(-14, 5.8f, 17);
        foreach (int x in new[] { -11, 13 })
        {
            int dir = x < 0 ? 1 : -1;
            for (int i = 0; i < 3; i++)
                Stair("wood_stair", x, 9 + i, -7 + i * 2, 0);
            for (int j = 0; j < 2; j++)
                P(floor, x + dir * 2 * j, 9, -9);
            for (int j = 0; j < 7; j++)
                P("wood_floor_1x1", x + dir * (3.5f + j), j == 6 ? 8.91f : 9, -9, j == 6 ? dir * 9 : 0, 0,
                  j == 6 ? -dir * 10 : 0);
            for (int j = 0; j < 5; j++)
                P("wood_beam", x + dir * (2 * j), 8.8f, -9);
            P("wood_beam_45", x + dir * 3, 7.8f, -9, dir > 0 ? 0 : 180);
            P("wood_beam_45", x + dir * 7, 7.8f, -9, dir > 0 ? 0 : 180);
            P("wood_pole2", x + dir * 6, 7.8f, -9);
            P("wood_pole_log_4", x + dir * 5, 8.58f, -9, 0, 0, 90);
            P(light, x + dir * 2, 9.1f, -9.6f);
            if (x > 0)
            {
                foreach (float px in new[] { 11f, 13f })
                {
                    P("wood_pole_log_4", px, 7.3f, -7.6f, 0, -45);
                    P("wood_pole_log_4", px, 4.472f, -4.772f, 0, -45);
                    P("wood_pole_log_4", px, 8.65f, -7, 0, 90);
                }
                continue;
            }
            Post(x, 8.7f, -9);
            Post(x + dir * 2, 8.7f, -9);
            Post(x, 10.8f, -4);
        }
        P(light, -8.5f, 12.1f, -1.5f);
        P("dvergrprops_crate", -13, 12.1f, -1);
        P("dvergrprops_crate", -12, 12.1f, -1);
        P("dvergrprops_crate", -13, 13.1f, -1);
        // The northeast arch opens to the cleft. Its left pier meets the wall.
        const string unit = "blackmarble_1x1", pair = "blackmarble_2x1x1";
        for (int j = 0; j < 3; j++)
            for (int i = 0; i < 2; i++)
                if (i != 0 || j < 2)
                    P(pair, 9 + i * 2, 12.5f + j, 5.5f);
        for (int j = 0; j < 3; j++)
            foreach (float x in new[] { 12.5f, 15.5f })
                P(unit, x, 12.5f + j, 5.5f);
        P("blackmarble_arch", 13, 16, 5.5f);
        P("blackmarble_arch", 15, 16, 5.5f, 180);
        for (int j = 0; j < 4; j++)
            P(unit, 11.5f, 12.5f + j, 4.5f);
        P(unit, 8.5f, 12.5f, 4.5f);
        P(unit, 8.5f, 13.5f, 4.5f);
        P(unit, 15.5f, 13.5f, -1.5f);
        foreach (float x in new[] { 8.5f, 15.5f })
            P(unit, x, 12.5f, -1.5f);
        P(unit, 9.5f, 12.5f, -1.5f);
        for (int j = 0; j < 3; j++)
            P(pair, 15.5f, 12.5f + j, 4, 90);
        P(pair, 15.5f, 12.5f, 2, 90);
        P(unit, 15.5f, 13.5f, 2.5f);
        P(unit, 15.5f, 12.5f, .5f);
        P(unit, 8.5f, 14.5f, 4.5f);
        P(unit, 9.5f, 13.5f, -1.5f);
        P(unit, 10.5f, 12.5f, -1.5f);
        P("TreasureChest_dvergrtower", 10, 12, 4.48f, 180);
        Physics.SyncTransforms();
        void Tree(float x, float z, float yaw, float size)
        {
            if (Physics.Raycast(V(x, 24, z), Vector3.down, out RaycastHit h, 17, -1,
                                QueryTriggerInteraction.Ignore))
            {
                log.WriteLine("tree " + h.point + " on " + h.collider.transform.root.name);
                P("YggaShoot2", x, h.point.y, z, yaw, 0, -16, size);
            }
        }
        P("Birch2_aut", 16.85f, 11.9f, -.2f, 25, 0, -18, .275f);
        Tree(-14.2f, 1.6f, 190, .16f);
        P("Spawner_Seeker", 10, 12.2f, 1);
        P("Spawner_Seeker", 10.6f, 15.2f, 5.5f);
    }
}
