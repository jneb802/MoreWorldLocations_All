using System.Collections;
using Jotunn.Managers;
using UnityEngine;
using static More_World_Locations_AIO.ChoosingServer;

namespace More_World_Locations_AIO;

internal sealed class ChoosingGrave : MonoBehaviour, IDestructible
{
    private ZNetView view = null!;
    private Transform flame = null!;
    private ZDO? rock;
    private Character? bird;
    private long pulse;
    private int index;
    private bool broken;
    private float delay;

    private void Start()
    {
        view = GetComponent<ZNetView>();
        flame = transform.Find("fx_Brazier_flames");
        if (view && view.IsValid()) InvokeRepeating(nameof(Refresh), 0, .2f);
    }

    public DestructibleType GetDestructibleType() => DestructibleType.Default;

    public void Damage(HitData hit)
    {
        ChoosingFight.Spit? spit = ChoosingFight.Current;
        if (broken || !spit || !spit!.Owner || hit.GetAttacker() != spit.Owner ||
            hit.m_hitType == HitData.HitType.CinderFire || !view || !view.IsValid()) return;
        ZRoutedRpc.instance.InvokeRoutedRPC(Impact, spit.Id, view.GetZDO().m_uid, hit.m_point);
    }

    private void Refresh()
    {
        if (!view.IsValid()) return;
        if (rock == null || !rock.IsValid() || rock.GetPrefab() != Anchor)
        {
            rock = null;
            // The anchor may be across a sector boundary.
            foreach (float x in new[] { -10f, 10f })
            foreach (float z in new[] { -10f, 10f })
                rock ??= Find(transform.position + Offset + new Vector3(x,0,z), Anchor, 25);
            if (rock == null) return;
            index = Index(transform.position - (rock.GetPosition() - Offset));
        }
        ChoosingState state = Read(rock);
        if (!bird && !state.Defeated)
            foreach (Character c in Character.GetAllCharacters())
                if (c.m_nview && c.m_nview.GetZDO() is ZDO obj && obj.GetPrefab() == Bird &&
                    obj.GetVec3(Home, out Vector3 center) && (center + Offset - rock.GetPosition()).sqrMagnitude < 1)
                    bird = c;
        if (!state.Open(index))
        {
            if (!bird || !bird!.m_nview.IsValid()) return;
            long time = bird.m_nview.GetZDO().GetLong("mwl258_pulse");
            if (time > pulse && Age(time) < 1) StartCoroutine(Rise(bird.GetCenterPoint()));
            pulse = time;
            return;
        }

        float age = Age(rock.GetLong(Release + index));
        Vector3 point = transform.position + Vector3.up;
        if (!broken)
        {
            broken = true;
            delay = ChoosingFight.ReleaseDelay();
            foreach (Collider c in GetComponentsInChildren<Collider>()) c.enabled = false;
            foreach (Renderer r in GetComponentsInChildren<MeshRenderer>()) r.enabled = false;
            // Use only the broken stone's visual. No second network object or drops.
            GameObject source = PrefabManager.Instance.GetPrefab("GraveStone_Broken_CharredTwitcherNest");
            if (source)
                foreach (MeshFilter mesh in source.GetComponentsInChildren<MeshFilter>())
                {
                    GameObject part = new("Broken");
                    part.transform.SetParent(transform, false);
                    part.transform.localPosition = source.transform.InverseTransformPoint(mesh.transform.position);
                    part.transform.localRotation = Quaternion.Inverse(source.transform.rotation) * mesh.transform.rotation;
                    part.transform.localScale = mesh.transform.lossyScale;
                    part.AddComponent<MeshFilter>().sharedMesh = mesh.sharedMesh;
                    part.AddComponent<MeshRenderer>().sharedMaterials = mesh.GetComponent<MeshRenderer>().sharedMaterials;
                }
            if (age < 1 && view.IsOwner())
            {
                ChoosingFight.Effect("sfx_rock_hit", point);
                ChoosingFight.Effect("vfx_RockHit", point);
            }
        }
        if (age < delay) return;
        CancelInvoke(nameof(Refresh));
        if (age < delay + 1)
        {
            StartCoroutine(Rise(point + Vector3.up * 6));
            if (view.IsOwner() && state.Vulnerable && bird && rock.GetInt("mwl258_last") == index)
                ChoosingFight.Effect("fx_GoblinShieldBreak", bird!.GetCenterPoint());
        }
        flame.gameObject.SetActive(false);
    }

    private static float Age(long time) => (ZNet.instance.GetTime().Ticks - time) / 1e7f;

    private IEnumerator Rise(Vector3 end)
    {
        Transform soul = Instantiate(flame, transform);
        Vector3 start = soul.position;
        for (float t = 0; t < 1; t += Time.deltaTime)
        {
            soul.position = Vector3.Lerp(start, end, t);
            yield return null;
        }
        Destroy(soul.gameObject);
    }
}
