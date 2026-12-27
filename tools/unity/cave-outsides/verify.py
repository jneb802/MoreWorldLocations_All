"""Usage: verify.py <SoftRef directory> <baseline bundle directory> <built bundles...>."""

from pathlib import Path
import collections
import sys
import UnityPy


def snapshot(f):
    e = UnityPy.load(str(f))

    def transform(t):
        obj = t.m_GameObject.read()
        components = []
        for c in obj.m_Component:
            k = c.component.type.name
            if k == "MonoBehaviour":
                k = c.component.read().m_Script.read().m_ClassName
            if k == "Light":
                assert c.component.read_typetree()["m_RenderMode"] != 1
            components.append(k)
        return (
            obj.m_Name,
            obj.m_IsActive,
            str(t.m_LocalPosition),
            str(t.m_LocalRotation),
            str(t.m_LocalScale),
            tuple(components),
            tuple(transform(c.read()) for c in t.m_Children),
        )

    root = next(
        o.read()
        for o in e.objects
        if o.type.name == "Transform"
        and not o.read().m_Father.path_id
        and o.read().m_GameObject.read().m_Name.startswith("MWL_")
    )
    children = {t.read().m_GameObject.read().m_Name: t.read() for t in root.m_Children}
    ex = children["Exterior"]
    names = [t.read().m_GameObject.read().m_Name for t in ex.m_Children]
    return (
        list(e.container),
        transform(children["Interior"]),
        sum(n.startswith("JVLmock_") for n in names),
        collections.Counter(names),
    )


def coords(v):
    return (v.x, v.y, v.z)


def physical(f):
    env = UnityPy.load(str(f))
    gateway = next(
        t
        for t in (o.read() for o in env.objects if o.type.name == "Transform")
        if t.m_GameObject.read().m_Name == "Gateway"
        and t.m_Father.read().m_GameObject.read().m_Name == "Exterior"
    )

    def box(t):
        c = next(
            c.component.read()
            for c in t.m_GameObject.read().m_Component
            if c.component.type.name == "BoxCollider"
        )
        q = t.m_LocalRotation
        assert abs(abs(q.w) - 1) < 0.00001 or t is gateway
        offset = coords(t.m_LocalPosition)
        scale = coords(t.m_LocalScale)
        center = tuple(
            round(p + s * v, 5) for p, s, v in zip(offset, scale, coords(c.m_Center))
        )
        size = tuple(round(s * v, 5) for s, v in zip(scale, coords(c.m_Size)))
        return c.m_Enabled, c.m_IsTrigger, center, size, str(q)

    return (
        coords(gateway.m_LocalPosition),
        coords(gateway.m_LocalScale),
        box(gateway),
        box(gateway.m_Children[0].read()),
    )


game = Path(sys.argv[1])
sources = (game / "manifest_extended").read_text(encoding="utf-8-sig")
extra = {"MWL_StagSpring1_Runestone1", "MWL_Spawner_Deer"}
for b in sys.argv[3:]:
    e = UnityPy.load(b)
    names = collections.Counter()
    kinds = collections.Counter()
    tele = {}
    for o in e.objects:
        if o.type.name == "GameObject":
            n = o.read().m_Name
            if n.startswith("JVLmock_"):
                names[n[8:]] += 1
        if o.type.name == "MonoBehaviour":
            d = o.read_typetree()
            kinds[
                o.assets_file.objects[d["m_Script"]["m_PathID"]].read().m_ClassName
            ] += 1
            if "m_targetPoint" in d:
                tele[o.path_id] = d["m_targetPoint"]["m_PathID"]
        if o.type.name == "AssetBundle":
            assert not o.read().m_Dependencies
    missing = [
        n for n in names if n not in extra and "/" + n + ".prefab\n" not in sources
    ]
    assert not missing, missing
    assert len(tele) == 2 and all(k != v and tele[v] == k for k, v in tele.items())
    assert not set(kinds) & {
        "ZNetView",
        "WearNTear",
        "Piece",
        "CreatureSpawner",
        "Destructible",
        "Pickable",
        "Container",
    }
    print(
        Path(b).name,
        "container",
        list(e.container),
        "mocks",
        sum(names.values()),
        "names",
        len(names),
        "all found in the game asset list; gateways linked; scripts",
        dict(kinds),
    )
    f = Path(b)
    baseline = Path(sys.argv[2]) / f.name
    a = snapshot(baseline)
    c = snapshot(f)
    assert a[:2] == c[:2], f
    assert physical(f) == physical(baseline), f
    print(
        f.name,
        "unchanged address, interior transforms, hierarchy, components, trigger and blocking box. Exterior mocks",
        a[2],
        "->",
        c[2],
    )
