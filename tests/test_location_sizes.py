import re
import unittest
from pathlib import Path


class LocationSizes(unittest.TestCase):
    def test_explicit_exterior_radius(self):
        source = Path(__file__).parents[1] / "More World Locations_AIO/Src/Locations/LocationDefinitions.cs"
        code = re.sub(r"//[^\n]*|/\*.*?\*/", "", source.read_text(), flags=re.S)
        entries = re.findall(r"\bName\s*=\s*([^,]+),([^}]+)", code)
        self.assertTrue(entries)
        for name, entry in entries:
            with self.subTest(location=name):
                self.assertRegex(entry, r"\bExteriorRadius\s*=\s*[1-9]\d*(?:\.\d+)?f?\b")
