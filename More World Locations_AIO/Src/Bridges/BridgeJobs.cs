using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace More_World_Locations_AIO;

internal sealed class BridgeJob
{
    public string Id = "";
    public Vector3 From, To;
    public float Span;
    public bool Mine;
    internal Vector3 Center => (From + To) * .5f;
    internal int Pay => BridgeLedger.Pay(Span);
    internal Vector3 Sign => From + Vector3.Cross(Vector3.up, To - From).normalized * 2.5f;
}

internal sealed class BridgeTest
{
    internal bool Passed;
    internal string Message = "";
    internal int FailedRules;
    internal float Length
    {
        get
        {
            float length = 0;
            for (int i = 1; i < Missing.Length; i += 2)
                length += Vector3.Distance(Missing[i - 1], Missing[i]);
            return length;
        }
    }
    // Start and end of each contiguous failed section, in world space.
    internal Vector3[] Missing = Array.Empty<Vector3>();
}

internal class BridgeJobs
{
    private const string Owner = More_World_Locations_AIOPlugin.Author + "." + More_World_Locations_AIOPlugin.ModName;
    private readonly Type? api = AppDomain.CurrentDomain.GetAssemblies()
        .Select(a => a.GetType("ProceduralRoads.RoadBridgeJobsApi")).FirstOrDefault(t => t != null);

    private object Call(string method, params object?[] args) => api!.GetMethod(method)!.Invoke(null, args);

    internal virtual bool Ready => api?.GetField("ApiVersion")?.GetRawConstantValue() is 1 &&
        api.GetProperty("Ready")?.GetValue(null) is true;

    internal virtual IEnumerable<BridgeJob> List()
    {
        foreach (string id in (IList<string>)Call("GetJobIds"))
        {
            object?[] status = { id, null, null, null, null };
            if (!(bool)Call("TryGetJobStatus", status) ||
                !(status[1] is "open" || status[1] is "claimed" && status[2] is Owner)) continue;
            object?[] data = new object?[10];
            data[0] = id;
            if ((bool)Call("TryGetJob", data) && data[4] is float span && span > 0 && span <= 1000)
                yield return new BridgeJob { Id = id, From = (Vector3)data[2]!, To = (Vector3)data[3]!, Span = span };
        }
    }

    // Roads has one assignee per crossing. MWL owns the group and tracks its members.
    internal virtual bool Take(string id) => (bool)Call("TryClaimJob", id, Owner, Owner, null);
    internal virtual bool Leave(string id) => (bool)Call("TryAbandonJob", id, Owner, null);
    internal virtual bool Complete(string id, long player) => (bool)Call("TryCompleteJob", id, Owner, player.ToString(), null);

    internal virtual BridgeTest Test(BridgeJob job, List<ZDO> pieces)
    {
        bool detailed = api!.GetMethod("TryInspectBridge") != null;
        bool points = api!.GetMethod("TryEvaluatePlayerBridgeWithPoints") != null;
        object?[] data = new object?[detailed ? 9 : points ? 7 : 6];
        data[0] = job.Id;
        bool valid = (bool)Call(detailed ? "TryInspectBridge" : points ? "TryEvaluatePlayerBridgeWithPoints" : "TryEvaluatePlayerBridge", data);
        return new BridgeTest
        {
            Passed = valid && data[1] is true,
            Message = (string)data[5]!,
            FailedRules = detailed && valid ? (int)data[8]! : 0,
            Missing = detailed && valid ? (Vector3[])data[7]! : Array.Empty<Vector3>()
        };
    }

    // Count surviving construction in the crossing, including supports. Dedicated servers
    // have the network records even when there are no local Piece components.
    internal static List<ZDO> Pieces(BridgeJob job)
    {
        Vector3 margin = new(5, 0, 5);
        Vector2s min = ZoneSystem.GetZone(Vector3.Min(job.From, job.To) - margin);
        Vector2s max = ZoneSystem.GetZone(Vector3.Max(job.From, job.To) + margin);
        List<ZDO> found = new();
        HashSet<ZoneSystem.SectorIndex> visited = new();
        for (int x = min.x; x <= max.x; x++)
        for (int z = min.y; z <= max.y; z++)
            ZDOMan.instance.FindObjects(new Vector2s(x, z), found, visited);

        Vector3 axis = Vector3.ProjectOnPlane(job.To - job.From, Vector3.up);
        Vector3 side = Vector3.Cross(Vector3.up, axis.normalized);
        return found.Distinct().Where(piece =>
        {
            Vector3 delta = piece.GetPosition() - job.Center;
            return piece.GetLong(ZDOVars.s_creator) != 0 &&
                Mathf.Abs(Vector3.Dot(delta, axis.normalized)) <= axis.magnitude / 2 + 2 &&
                Mathf.Abs(Vector3.Dot(delta, side)) <= 4 && Mathf.Abs(delta.y) <= 12 &&
                ZNetScene.instance.GetPrefab(piece.GetPrefab())?.GetComponent<Piece>() != null;
        }).ToList();
    }
}

#if DEBUG
// Flat, north-facing practice lanes. Only a local developer can install this source.
internal sealed class PracticeBridges : BridgeJobs
{
    private readonly List<BridgeJob> jobs = new();
    internal PracticeBridges(Vector3 origin)
    {
        Vector3[] offsets = { new(0, 0, 6), new(100, 0, 60), new(-95, 0, 35), new(65, 0, -100) };
        for (int i = 0; i < offsets.Length; ++i)
        {
            Vector3 from = origin + offsets[i];
            if (i > 0) from.y = WorldGenerator.instance.GetHeight(from.x, from.z);
            int span = 8 + i * 6;
            jobs.Add(new BridgeJob { Id = "practice-" + i, From = from, To = from + Vector3.forward * span, Span = span });
        }
    }

    internal override bool Ready => true;
    internal override IEnumerable<BridgeJob> List() => jobs;
    internal override bool Take(string id) => true;
    internal override bool Leave(string id) => true;
    internal override bool Complete(string id, long player) => jobs.RemoveAll(j => j.Id == id) == 1;
    internal override BridgeTest Test(BridgeJob job, List<ZDO> pieces)
    {
        List<Vector3> gaps = new();
        for (int i = 1; i < job.Span; i += 2)
        {
            Vector3 point = job.From + Vector3.forward * i;
            bool covered = pieces.Any(piece =>
            {
                if (piece.GetPrefab() != "wood_floor".GetStableHashCode()) return false;
                Vector3 center = piece.GetPosition();
                Quaternion rotation = piece.GetRotation();
                if ((rotation * Vector3.up).y < .995f || Mathf.Abs(center.y - point.y) > 2) return false;
                if (!ZoneSystem.instance.GetGroundHeight(center, out float ground) || center.y + .06f <= ground) return false;
                foreach (float x in new[] { -.9f, .9f })
                foreach (float z in new[] { -.9f, .9f })
                {
                    Vector3 local = Quaternion.Inverse(rotation) * (point + new Vector3(x, center.y - point.y, z) - center);
                    if (Mathf.Abs(local.x) > 1 || Mathf.Abs(local.z) > 1) return false;
                }
                return true;
            });
            if (covered) continue;
            Vector3 start = point - Vector3.forward;
            if (gaps.Count > 0 && gaps[gaps.Count - 1] == start) gaps.RemoveAt(gaps.Count - 1);
            else gaps.Add(start);
            gaps.Add(point + Vector3.forward);
        }
        return new BridgeTest { Passed = gaps.Count == 0, Missing = gaps.ToArray(), FailedRules = gaps.Count == 0 ? 0 : 1 };
    }
}
#endif
