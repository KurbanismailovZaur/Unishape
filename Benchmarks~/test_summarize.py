"""Validate published samples and reject incomplete or malformed runs."""

from pathlib import Path
import json
import unittest

import summarize as bench


class BenchmarkTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.root = Path(__file__).parent
        _, cls.rows, cls.pixels = next(bench.read(cls.root / "URP"))

    def test_published_summaries(self):
        for pipeline in ("URP", "HDRP"):
            with self.subTest(pipeline=pipeline):
                folder = self.root / pipeline
                saved = json.loads((folder / "summary.json").read_text(encoding="utf-8"))
                runs = list(bench.read(folder))
                self.assertEqual(len(runs), 3)
                self.assertEqual(saved["samples_per_case"], 2160)
                self.assertEqual(bench.summarize(runs), saved)

    def test_missing_and_duplicate_frames(self):
        with self.assertRaisesRegex(ValueError, "sample count"):
            bench.validate(self.rows[:-1], self.pixels)
        with self.assertRaisesRegex(ValueError, "duplicate sample"):
            bench.validate(self.rows[:-1] + [self.rows[0]], self.pixels)

    def test_invalid_times(self):
        for bad in ("nan", "inf", "0", "-1"):
            with self.subTest(value=bad), self.assertRaisesRegex(ValueError, "elapsed time"):
                bench.validate([{**self.rows[0], "render_ms": bad}, *self.rows[1:]], self.pixels)

    def test_missing_or_empty_image(self):
        with self.assertRaisesRegex(ValueError, "Missing capture"):
            bench.validate(self.rows, {})
        with self.assertRaisesRegex(ValueError, "pixel count"):
            bench.validate(self.rows, {**self.pixels, "Mixed": 0})

    def test_mixed_configurations(self):
        with self.assertRaisesRegex(ValueError, "single pipeline"):
            bench.summarize([("A", self.rows, self.pixels), ("B", self.rows, self.pixels)])
