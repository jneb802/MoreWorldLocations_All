using System.Collections.Generic;
using System.Reflection.Emit;
using HarmonyLib;
using UnityEngine;

namespace More_World_Locations_AIO;

// Clear areas test the pivot. An arch can have both feet outside its origin zone.
[HarmonyPatch(typeof(ZoneSystem), "PlaceVegetation")]
internal static class StandardApproach
{
    // Count a skipped rock toward the group so vanilla does not retry it.
    // Later ground and obstruction tests can still change when a rock is absent.
    private static IEnumerable<CodeInstruction> Transpiler(IEnumerable<CodeInstruction> instructions)
    {
        List<CodeInstruction> code = new(instructions);
        int ghost = code.FindIndex(i => i.Calls(AccessTools.Method(typeof(ZNetView), "StartGhostInit")));
        int scale = code.FindIndex(i => i.Calls(AccessTools.Method(typeof(ZNetView), "SetLocalScale", new[] { typeof(Vector3) })));
        if (ghost < 7 || scale <= ghost + 5 || !code[ghost - 4].Branches(out Label? skip) || !skip.HasValue ||
            !code[ghost - 3].IsLdarg() || !code[ghost - 7].Branches(out Label? full) ||
            !full.HasValue || !code[ghost - 3].labels.Contains(full.Value) ||
            code[ghost + 3].operand is not System.Reflection.FieldInfo field || field.Name != "m_prefab" ||
            !code[scale - 3].IsLdloc())
        {
            Debug.LogError("MWL could not check rocks on The Last Standard ramp.");
            return code;
        }
        List<CodeInstruction> test = new() { new CodeInstruction(OpCodes.Ldarg_0) };
        for (int i = ghost + 1; i <= ghost + 5; i++) test.Add(code[i].Clone());
        test.Add(code[scale - 3].Clone());
        test.Add(CodeInstruction.Call(typeof(StandardApproach), nameof(BlocksRamp)));
        test.Add(new CodeInstruction(OpCodes.Brtrue, skip.Value));
        test[0].MoveLabelsFrom(code[ghost - 3]);
        code.InsertRange(ghost - 3, test);
        return code;
    }

    private static bool BlocksRamp(ZoneSystem zones, GameObject prefab, Vector3 point, Quaternion rotation, float scale)
    {
        if (point.z > -6100) return false;
        string name = prefab.name;
        if (!name.StartsWith("cliff_ashlands") && !name.StartsWith("Ashlands_rock") &&
            !name.StartsWith("rock_ashlands") && !name.StartsWith("lavarock_ashlands")) return false;
        Vector2s id = ZoneSystem.GetZone(point);
        for (int x = -2; x <= 2; x++)
        for (int z = -2; z <= 2; z++)
        {
            if (!zones.m_locationInstances.TryGetValue(new Vector2s(id.x + x, id.y + z), out ZoneSystem.LocationInstance site) ||
                site.m_location.m_prefabName != ChoosingSite.Standard ||
                !ChoosingSite.StandardHeading(site.m_position, out Quaternion heading)) continue;
            Vector3 center = site.m_position + heading * new Vector3(-12, 1, -36.5f);
            Intersection result = CheckRock(prefab, point, rotation, scale, center, heading);
            More_World_Locations_AIOPlugin.More_World_Locations_AIOLogger.LogDebug(
                $"Standard approach {site.m_position:F2} {name} {point:F2} {result}");
            if (result != Intersection.Free) return true;
        }
        return false;
    }

    private enum Intersection { Free, Touches, Covers }

    private static Intersection CheckRock(GameObject prefab, Vector3 point, Quaternion rotation, float scale,
        Vector3 center, Quaternion heading)
    {
        GameObject probe = new("MWL ramp query");
        try
        {
            BoxCollider path = probe.AddComponent<BoxCollider>();
            path.size = new Vector3(16, 6, 17);
            GameObject shape = new("rock");
            shape.transform.SetParent(probe.transform, false);
            MeshCollider rock = shape.AddComponent<MeshCollider>();
            Transform root = prefab.transform;
            foreach (MeshCollider part in prefab.GetComponentsInChildren<MeshCollider>())
            {
                if (!part.enabled || part.isTrigger || !part.sharedMesh) continue;
                Vector3 offset = root.InverseTransformPoint(part.transform.position) * scale;
                Quaternion turn = Quaternion.Inverse(root.rotation) * part.transform.rotation;
                shape.transform.localScale = part.transform.lossyScale * (scale / root.lossyScale.x);
                rock.sharedMesh = part.sharedMesh;
                Vector3 origin = point + rotation * offset;
                Quaternion pose = rotation * turn;
                Bounds bounds = rock.bounds;
                Vector3 delta = Quaternion.Inverse(heading) * (origin + pose * bounds.center - center);
                float radius = bounds.extents.magnitude;
                if (Mathf.Abs(delta.x) > radius + path.size.x / 2 ||
                    Mathf.Abs(delta.z) > radius + path.size.z / 2) continue;
                if (Physics.ComputePenetration(path, center, heading, rock, origin,
                    pose, out _, out _)) return Intersection.Touches;

                // A hollow cliff can enclose the entire path. Cast from above its
                // outward faces, in the query collider's frame, down to the path base.
                Quaternion inverse = Quaternion.Inverse(pose);
                Vector3 down = inverse * Vector3.down;
                float top = center.y + delta.y + radius + 1;
                float reach = top - (center.y - path.size.y / 2);
                if (reach <= 0) continue;
                for (int x = -8; x <= 8; x++)
                for (float z = -8.5f; z <= 8.5f; z++)
                {
                    Vector3 start = center + heading * new Vector3(x, top - center.y, z);
                    if (rock.Raycast(new Ray(inverse * (start - origin), down), out _, reach))
                        return Intersection.Covers;
                }
            }
            return Intersection.Free;
        }
        finally
        {
            probe.SetActive(false);
            Object.Destroy(probe);
        }
    }
}
