"""Verify the save-compatible prefab names against a full staged MWL Bundles folder.

uv run --with UnityPy==1.25.4 tools/test_sized_pieces.py BUNDLES STREAMING_ASSETS/SoftRef
Keep old names for existing worlds. Review missing names before adding them to the table.
"""
import argparse
import gc
import re
from collections import Counter
from pathlib import Path

import UnityPy

from check_mock_off_objects import MOCK_PREFIX, bundle_files

TABLE = Path(__file__).resolve().parents[1] / "More World Locations_AIO/Src/Locations/SizedPieceNames.cs"
ONE = (1, 1, 1)


def xyz(t):
    v = t.m_LocalScale
    return v.x, v.y, v.z


def flags(obj):
    if obj.type.name != "MonoBehaviour":
        return None
    if any(field.m_Name == "m_syncInitialScale" for field in obj.serialized_type.node.m_Children):
        data = obj.read_typetree()
        return data["m_persistent"], data["m_syncInitialScale"]
    return None


def vanilla(game, names):
    # Find bundles by prefab path. Bundle IDs change with game updates.
    manifest = (game / "manifest_extended").read_text(encoding="utf-8-sig")
    bundles = set()
    for bundle, name in re.findall(r"  bundle: (\w+)\n  path in bundle: .*/([^/\n]+)\.prefab", manifest):
        if name in names or name == "stone_wall_2x1":
            bundles.add(bundle)
    table = {}
    for bundle in sorted(bundles):
        env = UnityPy.load(str(game / "Bundles" / bundle))
        for path, pointer in env.container.items():
            if not path.endswith(".prefab"):
                continue
            go = pointer.read()
            if go.m_Name not in names:
                continue
            default = xyz(go.m_Component[0].component.read())
            view = next((v for c in go.m_Component if (v := flags(c.component.deref()))), None)
            if not view:
                continue
            record = (default, view)
            if table.setdefault(go.m_Name, record) != record:
                raise ValueError(f"Conflicting vanilla definitions for {go.m_Name}")
        del env
        gc.collect()
    if not table:
        raise ValueError("No matching vanilla network prefabs. Check the SoftRef folder.")
    return table


def placements(pointer, root=False):
    go = pointer.read()
    if not go.m_IsActive:
        return
    transform = go.m_Component[0].component.read()
    name = go.m_Name.strip()
    if name.startswith(MOCK_PREFIX):
        # Jotunn replaces the entire subtree. Model paths and stripped dungeon
        # kit pieces do not carry the vanilla root's network view.
        name = name.removeprefix(MOCK_PREFIX)
        if "__" not in name and not name.startswith("CD_kit_") and name != "BFD_Kit_stone_stair":
            yield name.removeprefix("BFD_Kit_"), xyz(transform), None
        return
    if not root:
        for component in go.m_Component[1:]:
            view = flags(component.component.deref())
            if view:
                yield name, xyz(transform), view
    for child in transform.m_Children:
        yield from placements(child.read().m_GameObject)


def scan(folder, game):
    counts = Counter()
    for path in bundle_files([folder]):
        env = UnityPy.load(path)
        if not env.assets:
            raise ValueError(f"Unreadable bundle {path}")
        for key, pointer in env.container.items():
            if key.endswith(".prefab"):
                place = pointer.read().m_Name
                counts.update((place, *row) for row in placements(pointer, root=True))
        del env
        gc.collect()
    table = vanilla(game, {key[1] for key in counts})
    hits = Counter()
    for (place, name, before, direct), count in counts.items():
        if name not in table:
            continue
        default, view = table[name]
        persistent, sync = direct or view
        if not persistent or (sync and before != ONE):
            continue
        if sum((a - b) ** 2 for a, b in zip(before, default)) >= 1e-10:
            hits[place, name, before, default] += count
    return hits


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("bundles", type=Path)
    parser.add_argument("game", type=Path)
    args = parser.parse_args()
    hits = scan(args.bundles, args.game)
    names = {key[1] for key in hits}
    registered = re.findall(r'"([^"]+)"', TABLE.read_text())
    print(f"{sum(hits.values())} placements, {len(names)} prefab types")
    if sorted(names) != registered:
        print("Expected SizedPieceNames.All:")
        for name in sorted(names):
            print(f'        "{name}",')
        raise SystemExit("Review the changed names. Keep released names for existing worlds.")
