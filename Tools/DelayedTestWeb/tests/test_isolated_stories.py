"""The per-word Unity contract must preserve the actual learning material at delayed review."""
import hashlib
import json
import re
import sys
import tempfile
import unittest
from pathlib import Path

TOOL_DIR = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(TOOL_DIR))
from fixture_support import make_fixture
from offline_package import export_package
from server import DelayedTestService


class IsolatedStoryCompatibilityTests(unittest.TestCase):
    def test_self_and_llm_paragraphs_survive_online_review_and_offline_export(self):
        segments = [
            "You bump your knee (rodilla) against a table and immediately hop on one foot.",
            "A crack (grieta) splits your favorite cup, leaking warm tea onto your hand.",
            "You spill glue (pegamento) on your fingers, and a paper star sticks to your thumb.",
            "A wheel (rueda) rolls away from your bicycle and splashes into a puddle.",
            "A bird (pajaro) lands on your head. Its loud song wakes you immediately.",
            "You win a game (juego) by stacking wooden blocks taller than your head.",
            "Your umbrella (paraguas) turns inside out, showering your face with cold rain.",
            "A giant bubble (burbuja) floats past your nose and bursts with a soft pop.",
        ]
        for source in ("participant_written_story", "gpt_luna_isolated_mnemonics"):
            with self.subTest(source=source), tempfile.TemporaryDirectory() as directory:
                exports, results, payload, path = make_fixture(directory)
                full_story = "\n\n".join(segments)
                payload["storySession"] = {
                    "contentMode": "isolated_mnemonic",
                    "promptVersion": "" if source == "participant_written_story" else "IM-1.0",
                    "storyTextFormatVersion": "english-span-es-v1",
                    "storySource": source,
                    "fullStory": full_story,
                    "orderedItems": [
                        {"word": item["word"], "meaning": item["meaning"], "storyOrder": i + 1,
                         "storySegment": segments[i],
                         "originalStory": segments[i].replace(" (" + item["word"] + ")", "")}
                        for i, item in enumerate(payload["items"])
                    ],
                }
                path.write_text(json.dumps(payload, ensure_ascii=False), encoding="utf-8")
                original_bytes = path.read_bytes()
                service = DelayedTestService(exports, results)
                started = service.start("P-DEMO")
                self.assertNotIn("storyText", started)
                self.assertNotIn(segments[4], json.dumps(started))
                meanings = {item["word"]: item["meaning"] for item in payload["items"]}
                review = service.submit_manual(started["attemptId"], [
                    {"questionId": q["questionId"], "answer": meanings[q["word"]], "responseTimeMs": 1000}
                    for q in started["manualQuestions"]
                ])
                self.assertEqual(review["storyText"], full_story)
                self.assertEqual(review["storyText"].split("\n\n"), segments)
                service.submit_story(started["attemptId"])
                checkpoint = json.loads(next(results.glob("delayed_*.json")).read_text(encoding="utf-8"))
                self.assertEqual(checkpoint["storyReview"]["text"], full_story)
                self.assertEqual(checkpoint["storyReview"]["sha256"], hashlib.sha256(full_story.encode()).hexdigest())
                self.assertIsNotNone(checkpoint["storyReview"]["acknowledgedAtUtc"])
                paths = export_package("P-DEMO", exports, Path(directory) / "offline")
                html = paths["html"].read_text(encoding="utf-8")
                public = json.loads(re.search(r'<script id="offlineData" type="application/json">(.*?)</script>', html, re.S)[1])
                self.assertEqual(public["storyText"], full_story)
                self.assertEqual(len(public["matchingQuestions"]), 8)
                self.assertEqual(path.read_bytes(), original_bytes)


if __name__ == "__main__":
    unittest.main()
