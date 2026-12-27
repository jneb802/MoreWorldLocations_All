"""Keep the 5.4.0 creature shader after BuildVendorNpc.Run (UnityPy 1.25.4).

Run with the 5.4.0 vendornpc, Unity's new vendornpc and a separate output path.
Unity compiles extra graphics platforms in the current project.
"""
from pathlib import Path
import sys

import UnityPy


def creature(bundle):
    shader, = [obj for obj in bundle.objects if obj.type.name == "Shader"
               and obj.read().m_ParsedForm.m_Name == "JVLmock_Custom/Creature"]
    return shader


def finish(baseline, built, output):
    if output.resolve() in (baseline.resolve(), built.resolve()):
        raise ValueError("Choose a separate output path")
    original = UnityPy.load(str(baseline))
    candidate = UnityPy.load(str(built))
    old, new = creature(original), creature(candidate)
    if (old.path_id != new.path_id or
            old.serialized_type.old_type_hash != new.serialized_type.old_type_hash):
        raise ValueError("Incompatible shader reference or format")
    if (len(original.container) != 11 or set(original.container) != set(candidate.container)
            or sum(obj.type.name == "Shader" for obj in candidate.objects) != 1):
        raise ValueError("Unexpected vendor set or extra shaders")
    if new.get_raw_data() == old.get_raw_data():
        output.write_bytes(built.read_bytes())
    else:
        new.set_raw_data(old.get_raw_data())
        output.write_bytes(candidate.file.save(packer="lzma"))


if __name__ == "__main__":
    finish(*map(Path, sys.argv[1:]))
