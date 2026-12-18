"""Fail when a RandomSpawn in an MWL asset bundle uses an off object together with a JVLmock_ object.

Two cases fail:
- m_OffObject points at a JVLmock_ object or at an object inside one. Jotunn resolves the
  reference to the registered prefab, and RandomSpawn turns that prefab off after every spawn.
- The RandomSpawn is on a JVLmock_ object or inside one, and m_OffObject is set. Jotunn removes
  the RandomSpawn with the mock, so the roll never happens and the off object always spawns.
For a part with no ZNetView, point m_OffObject at a plain parent (for example RandomFloor) that
holds the mock. See docs/prefab-rules.md.

Usage:
    uv run --with UnityPy python tools/check_mock_off_objects.py plugins/Bundles "More World Locations_AIO/assets"

Arguments are bundle files or folders of bundles. Exit code 1 means at least one finding.
"""
import os
import sys

import UnityPy

MOCK_PREFIX = "JVLmock_"
SKIP_SUFFIXES = (".manifest", ".meta", ".dll", ".json", ".md", ".png", ".txt")


def bundle_files(args):
    for arg in args:
        if os.path.isdir(arg):
            for name in sorted(os.listdir(arg)):
                path = os.path.join(arg, name)
                if os.path.isfile(path) and not name.startswith(".") and not name.endswith(SKIP_SUFFIXES):
                    yield path
        else:
            yield arg


def scan_bundle(path):
    env = UnityPy.load(path)
    findings = []
    for assets_file in {id(o.assets_file): o.assets_file for o in env.objects}.values():
        objects = assets_file.objects
        names = {}
        parent_of = {}
        go_of_transform = {}
        transform_parent = {}
        for path_id, obj in objects.items():
            if obj.type.name == "GameObject":
                names[path_id] = obj.read().m_Name
            elif obj.type.name in ("Transform", "RectTransform"):
                data = obj.read()
                go_of_transform[path_id] = data.m_GameObject.path_id
                transform_parent[path_id] = data.m_Father.path_id
        for transform_id, go_id in go_of_transform.items():
            parent_of[go_id] = go_of_transform.get(transform_parent.get(transform_id, 0), 0)

        def hierarchy_path(go_id):
            parts = []
            while go_id:
                parts.append(names.get(go_id, "?"))
                go_id = parent_of.get(go_id, 0)
            return "/".join(reversed(parts))

        def mock_object(go_id):
            # The target itself or an ancestor below the prefab root named JVLmock_.
            while go_id and parent_of.get(go_id, 0):
                if names.get(go_id, "").startswith(MOCK_PREFIX):
                    return go_id
                go_id = parent_of[go_id]
            return 0

        for obj in objects.values():
            if obj.type.name != "MonoBehaviour":
                continue
            behaviour = obj.read()
            try:
                script = behaviour.m_Script.read()
            except Exception:  # noqa: BLE001 - script in another bundle or missing
                continue
            if script.m_ClassName != "RandomSpawn":
                continue
            off = obj.read_typetree().get("m_OffObject") or {}
            target = off.get("m_PathID", 0)
            if off.get("m_FileID", 0) != 0 or not target:
                continue
            spawner = behaviour.m_GameObject.path_id
            if mock_object(target):
                reason = "m_OffObject is a JVLmock_ object"
            elif mock_object(spawner):
                reason = "RandomSpawn is on a JVLmock_ object"
            else:
                continue
            findings.append(
                f"{os.path.basename(path)}\t{hierarchy_path(spawner)}"
                f"\tm_OffObject -> {hierarchy_path(target)}\t{reason}"
            )
    return findings


def main():
    if len(sys.argv) < 2:
        print(__doc__)
        return 2
    files = list(bundle_files(sys.argv[1:]))
    findings = []
    for path in files:
        findings.extend(scan_bundle(path))
    for line in findings:
        print(line)
    print(f"Scanned {len(files)} bundles: {len(findings)} RandomSpawn off objects used with JVLmock_ objects.")
    return 1 if findings else 0


if __name__ == "__main__":
    sys.exit(main())
