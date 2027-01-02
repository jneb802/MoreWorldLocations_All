"""Run with UnityPy. Set MWL_PACKAGE to a complete zip to also test untracked bundles."""
import os
import re
import unittest
from pathlib import Path
from zipfile import ZipFile

import UnityPy

ROOT = Path(__file__).resolve().parents[1]
PROJECT = ROOT / "More World Locations_AIO"
UTILS = PROJECT / "Src/Utils"
REGIONS = {"Mountain": "Mountains", "Swamp": "Swamp"}


def places():
    code = (PROJECT / "Src/Locations/LocationDefinitions.cs").read_text()
    for path, biome in re.findall(r'AssetPath\s*=\s*"([^"]+\.prefab)"[^}]*?\bBiome\s*=\s*([^,}]+)', code):
        name = Path(path).stem
        if biome.strip() in ("Heightmap.Biome.Mountain", "Heightmap.Biome.Swamp"):
            yield name, biome.strip().split(".")[-1]


class BiomeSkeletons(unittest.TestCase):
    def test_lists(self):
        lists = next((PROJECT / "YAML").glob("*_CreatureLists.yml")).read_text()
        code = (UTILS / "CreatureDB.cs").read_text()
        mapping = dict(re.findall(r'{\s*"(\w+)",\s*"(\w+)"', (UTILS / "LocationCreatureMapping.cs").read_text()))
        sites = dict(places())
        self.assertTrue({"MountainsCreatures1", "SwampCreatures3"} <= set(mapping.values()))
        for name, key in mapping.items():
            if key in ("MountainsCreatures1", "SwampCreatures3"):
                self.assertEqual(sites.get(name), "Mountain" if key.startswith("Mountains") else "Swamp", name)
            if name not in sites:
                continue
            with self.subTest(place=name, creature_list=key):
                yaml = re.search(rf"^{key}:\s*\n((?:[ \t]+-.*\n?)+)", lists, re.M)[1]
                method = re.search(rf"List<WeightedCreature>\s+Get{key}\(\)\s*{{(.*?)}};", code, re.S)[1]
                for entries in (yaml, method):
                    self.assertNotRegex(entries, r"\bSkeleton(?:_NoArcher)?\b")
                if key in ("MountainsCreatures1", "SwampCreatures3"):
                    kind, weight = ("Skeleton_Mountains", 7) if sites[name] == "Mountain" else ("Skeleton_Swamps", 9)
                    self.assertEqual(yaml.split().count(kind), weight)
                    self.assertRegex(method, rf'GetCreature\("{kind}"\),\s*weight\s*=\s*{weight}\.0f')

    def test_prefab_spawners(self):
        package = ZipFile(os.environ["MWL_PACKAGE"]) if "MWL_PACKAGE" in os.environ else None
        if package:
            self.addCleanup(package.close)
        expected_points = {
            "MWL_StoneCastle1": 9, "MWL_StoneFort1": 5, "MWL_StoneTavern1": 6, "MWL_StoneAltar1": 7,
            "MWL_SwampAltar1": 5, "MWL_SwampAltar2": 6, "MWL_SwampAltar3": 4,
            "MWL_SwampAltar4": 5, "MWL_SwampTower1": 4, "MWL_BonePit1": 2,
            "MWL_TallTavernRuin1": 2, "MWL_BrokenKeep1": 2, "MWL_CastleCornerKeep1": 2,
        }
        for name, biome in places():
            path = "plugins/Bundles/" + name.lower()
            if package:
                raw = package.read(path)
            elif (ROOT / path).exists():
                raw = (ROOT / path).read_bytes()
            else:
                continue  # Legacy bundles ship only in the package.
            with self.subTest(place=name):
                env = UnityPy.load(raw)
                self.assertIn(name.lower(), [Path(p).stem.lower() for p in env.container])
                points = 0
                for obj in env.objects:
                    if obj.type.name != "GameObject":
                        continue
                    ref = obj.read_typetree()["m_Name"].removeprefix("JVLmock_")
                    if ref.startswith("Spawner_Skeleton") and ref.lower() != "spawner_skeleton_poison":
                        expected = "Spawner_Skeleton_" + REGIONS[biome]
                        self.assertIn(ref, (expected, expected + "_night_noarcher"))
                        points += 1
                    self.assertNotIn(ref, ("Skeleton", "Skeleton_NoArcher"))
                if name in expected_points:
                    self.assertEqual(points, expected_points.pop(name))
        self.assertFalse(expected_points, f"Missing skeleton sites: {expected_points}")

    def test_forbidden_catacombs(self):
        package = ZipFile(os.environ["MWL_PACKAGE"]) if "MWL_PACKAGE" in os.environ else None
        if package:
            self.addCleanup(package.close)
        for room, count, rancid in [("1", 1, 0), ("big1", 3, 1), ("big2", 1, 0), ("big3", 3, 1)]:
            path = "plugins/Bundles/cd_room" + room
            raw = package.read(path) if package else (ROOT / path).read_bytes()
            names = [o.read_typetree()["m_Name"] for o in UnityPy.load(raw).objects if o.type.name == "GameObject"]
            self.assertEqual(names.count("JVLmock_Spawner_Skeleton_Swamp"), count)
            self.assertEqual(names.count("JVLmock_Spawner_Skeleton_poison"), rancid)
            self.assertNotIn("JVLmock_Spawner_Skeleton", names)
