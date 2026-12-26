using UnityEngine;
using System.Linq;
using U = UnityEngine.Object;
public static partial class Sap256
{
    // Three vanilla piece_sapcollector boxes. Apply the unsnapped placement rule
    // in Player.UpdatePlacementGhost, then the ResourceRoot test in SapCollector.
    static void Extractor()
    {
        GameObject ghost = new GameObject("placement");
        void Box(Vector3 p, Vector3 size, float angle = 0)
        {
            BoxCollider b = new GameObject("box").AddComponent<BoxCollider>();
            b.transform.SetParent(ghost.transform, false);
            b.transform.localPosition = p;
            b.transform.localRotation = Quaternion.Euler(0, 0, angle);
            b.size = size;
        }
        Box(V(-.046007f, 1.309304f, -.013433f), V(.250801f, 2.492609f, .181636f));
        Box(V(.261057f, 1.795566f, -.010653f), V(.439628f, 1.541473f, .356549f));
        Box(V(-.0165f, .0292f, 0), Vector3.one * .1f, -13.124417f);
        Collider c = bp.GetComponentInChildren<ResourceRoot>().GetComponentInChildren<Collider>();
        Physics.SyncTransforms();
        if (!c.Raycast(new Ray(V(1, 20, 3.85f), Vector3.down), out RaycastHit h, 15))
            throw new System.Exception("no root");
        int matches = 0;
        for (int i = 0; i < 16; i++)
        {
            ghost.transform.SetPositionAndRotation(h.point + h.normal * 50, Quaternion.Euler(0, 22.5f * i, 0));
            Physics.SyncTransforms();
            Vector3 nearest = ghost.GetComponentsInChildren<Collider>()
                                  .Select(b => b.ClosestPoint(h.point))
                                  .OrderBy(p => (p - h.point).sqrMagnitude)
                                  .First();
            Vector3 pivot = h.point + (ghost.transform.position - nearest);
            if (Physics.OverlapSphere(pivot, .2f).Any(o => o.GetComponentInParent<ResourceRoot>()))
                matches++;
        }
        log.WriteLine($"EXTRACTOR at {h.point} connected {matches}/16 headings");
        U.DestroyImmediate(ghost);
    }
}
