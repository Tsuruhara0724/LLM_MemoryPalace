"""Offline behavior contracts carried forward from 88e0780 to the typed retest.

Only synthetic fixture data and temporary output directories are used.
Question order and opaque IDs may vary; expected scores and schemas do not.
"""
import csv
import json
import sys
import tempfile
import unittest
from datetime import datetime, timedelta, timezone
from pathlib import Path
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from server import ApiError, DelayedTestService, answers_match, load_session_file, resolve_session
from fixture_support import make_fixture

FIXTURES = Path(__file__).resolve().parent / "fixtures"
MEANINGS = {"rodilla": "knee", "grieta": "crack", "pegamento": "glue", "rueda": "wheel",
            "pajaro": "bird", "juego": "game", "paraguas": "umbrella", "burbuja": "bubble"}
NOW = datetime(2026, 8, 27, 12, tzinfo=timezone.utc)


class DelayedRegressionTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.exports, self.results, payload, _ = make_fixture(self.temp.name)
        self.words_by_label = {item["anchorLabel"]: item["word"] for item in payload["items"]}
        self.clock = patch("server.utc_now", return_value=NOW)
        self.clock.start()
        self.addCleanup(self.clock.stop)
        self.service = DelayedTestService(self.exports, self.results)
        self.started = self.service.start("P-DEMO")
        self.attempt = self.started["attemptId"]

    def manual(self, correct_words=(), questions=None, response_time_ms=1200):
        if questions is None:
            questions = self.started["manualQuestions"]
        return [{"questionId": q["questionId"],
                 "answer": MEANINGS[q["word"]] if q["word"] in correct_words else "",
                 "responseTimeMs": response_time_ms} for q in questions]

    def matching(self, response, correct_words=()):
        answers = []
        for question in response["matchingQuestions"]:
            word = self.words_by_label[question["furnitureLabel"]]
            selected = next(option for option in question["options"]
                            if (option["label"] == word) == (word in correct_words))
            answers.append({"questionId": question["questionId"], "optionId": selected["optionId"],
                            "responseTimeMs": 900})
        return answers

    def saved_files(self):
        return {path.name: path.read_bytes() for path in self.results.iterdir()}

    def assert_api_error(self, code, status, callback):
        with self.assertRaises(ApiError) as caught:
            callback()
        self.assertEqual((caught.exception.code, caught.exception.status), (code, status))

    def test_schedule_and_manual_questions_reveal_no_answers(self):
        self.assertEqual(self.started["scheduledForUtc"], "2026-08-27T12:00:00Z")
        self.assertEqual(self.started["daysSinceStudy"], 7.0)
        self.assertEqual({q["word"] for q in self.started["manualQuestions"]}, set(MEANINGS))
        self.assertEqual(len({q["questionId"] for q in self.started["manualQuestions"]}), 8)
        for question in self.started["manualQuestions"]:
            self.assertEqual(set(question), {"questionId", "word"})
        self.assertFalse(self.results.exists())

    def test_incomplete_manual_can_be_retried_without_advancing_or_saving(self):
        responses = self.manual()
        self.assert_api_error("incomplete_responses", 400,
                              lambda: self.service.submit_manual(self.attempt, responses[:-1]))
        self.assertFalse(self.results.exists())
        story = self.service.submit_manual(self.attempt, responses)
        self.assertEqual(story["nextPhase"], "story")
        self.assertNotIn("choiceQuestions", story)
        self.assertEqual(len(self.saved_files()), 2)

    def test_matching_cannot_precede_baseline_and_saved_answers_cannot_change(self):
        self.assert_api_error("wrong_phase", 409, lambda: self.service.submit_matching(self.attempt, []))
        responses = self.manual()
        story = self.service.submit_manual(self.attempt, responses)
        saved = self.saved_files()
        self.assertEqual(self.service.submit_manual(self.attempt, responses), story)
        self.assert_api_error("already_saved", 409,
                              lambda: self.service.submit_manual(self.attempt, self.manual(set(MEANINGS))))
        self.assertEqual(self.saved_files(), saved)

    def test_invalid_matching_can_be_corrected_without_overwriting_checkpoint(self):
        self.service.submit_manual(self.attempt, self.manual())
        matching = self.service.submit_story(self.attempt)
        responses = self.matching(matching)
        saved = self.saved_files()
        self.assert_api_error("incomplete_responses", 400,
                              lambda: self.service.submit_matching(self.attempt, responses[:-1]))
        invalid = [dict(response) for response in responses]
        invalid[0]["optionId"] = "not-an-option"
        self.assert_api_error("invalid_option", 400,
                              lambda: self.service.submit_matching(self.attempt, invalid))
        self.assertEqual(self.saved_files(), saved)
        post = self.service.submit_matching(self.attempt, responses)
        self.assertEqual(post["nextPhase"], "post_manual")

    def test_partial_scores_and_export_schema_preserve_word_alignment(self):
        baseline_correct = {"rodilla", "grieta", "rueda"}
        matching_correct = {"juego", "paraguas"}
        post_correct = {"burbuja", "pajaro", "pegamento", "rueda"}
        self.service.submit_manual(self.attempt, self.manual(baseline_correct))
        matching = self.service.submit_story(self.attempt)
        for question in matching["matchingQuestions"]:
            self.assertEqual(set(question), {"questionId", "furnitureLabel", "options", "snapshotUrl"})
            self.assertEqual(len(question["options"]), 3)
            self.assertEqual(len({o["label"] for o in question["options"]}), 3)
            self.assertIn(self.words_by_label[question["furnitureLabel"]], [o["label"] for o in question["options"]])
            for option in question["options"]:
                self.assertEqual(set(option), {"optionId", "label"})
        post = self.service.submit_matching(self.attempt, self.matching(matching, matching_correct))
        responses = self.manual(post_correct, post["manualQuestions"], 1600)
        summary = self.service.submit_manual(self.attempt, responses, "post")
        self.assertEqual((summary["baselineManualScore"], summary["matchingScore"],
                          summary["postManualScore"], summary["wordCount"]), (3, 2, 4, 8))
        files = list(self.results.glob("delayed_*.json"))
        self.assertEqual(len(files), 1)
        payload = json.loads(files[0].read_text(encoding="utf-8"))
        self.assertEqual((payload["schemaVersion"], payload["manualTotal"], payload["choiceTotal"]), (3, 8, 0))
        self.assertEqual((payload["manualScore"], payload["choiceScore"], payload["attemptNumber"]), (3, None, 1))
        self.assertEqual(payload["choiceResponses"], [])
        self.assertFalse(payload["choiceTestAdministered"])
        self.assertEqual(payload["testType"], "one_week_delayed_vocabulary")
        for data, expected in [(payload["baseline"]["manualResponses"], baseline_correct),
                               (payload["spatialMatching"]["responses"], matching_correct),
                               (payload["postReview"]["manualResponses"], post_correct)]:
            self.assertEqual({row["word"] for row in data}, set(MEANINGS))
            self.assertEqual({row["word"] for row in data if row["isCorrect"]}, expected)
        with files[0].with_suffix(".csv").open(encoding="utf-8-sig", newline="") as stream:
            reader = csv.DictReader(stream)
            self.assertTrue({"target_word", "expected_meaning", "manual_correct", "matching_correct",
                             "post_manual_correct", "choice_correct"}.issubset(reader.fieldnames))
            rows = list(reader)
        self.assertEqual(len(rows), 8)
        self.assertEqual({r["target_word"] for r in rows}, set(MEANINGS))
        for column, expected in [("manual_correct", baseline_correct), ("matching_correct", matching_correct),
                                 ("post_manual_correct", post_correct)]:
            self.assertEqual({r["target_word"] for r in rows if r[column] == "True"}, expected)
        for row in rows:
            self.assertEqual(row["expected_meaning"], MEANINGS[row["target_word"]])
            self.assertEqual((row["manual_response_time_ms"], row["matching_response_time_ms"],
                              row["post_manual_response_time_ms"]), ("1200", "900", "1600"))
            self.assertEqual(row["choice_correct"], "")

    def test_finished_attempt_cannot_write_a_second_result(self):
        self.service.submit_manual(self.attempt, self.manual())
        matching = self.service.submit_story(self.attempt)
        post = self.service.submit_matching(self.attempt, self.matching(matching))
        responses = self.manual(questions=post["manualQuestions"])
        summary = self.service.submit_manual(self.attempt, responses, "post")
        saved = self.saved_files()
        self.assertEqual(self.service.submit_manual(self.attempt, responses, "post"), summary)
        self.assert_api_error("already_saved", 409,
                              lambda: self.service.submit_manual(
                                  self.attempt, self.manual(set(MEANINGS), post["manualQuestions"]), "post"))
        self.assertEqual(self.saved_files(), saved)
        self.assertEqual(len(list(self.results.glob("*.json"))), 1)
        self.assertEqual(len(list(self.results.glob("*.csv"))), 1)
        repeated = self.service.start("20260820_120000")
        self.assertEqual(repeated["priorDelayedAttemptCount"], 1)
        self.assertNotEqual(repeated["attemptId"], self.attempt)

    def test_expired_and_unknown_attempts_are_rejected(self):
        self.assert_api_error("attempt_not_found", 404,
                              lambda: self.service.submit_manual("unknown", []))
        with patch("server.utc_now", return_value=NOW + timedelta(hours=8, seconds=1)):
            self.assert_api_error("attempt_not_found", 404,
                                  lambda: self.service.submit_manual(self.attempt, self.manual()))


class InputContractTests(unittest.TestCase):
    def test_scoring_accepts_documented_variants_but_rejects_unrelated_meanings(self):
        for answer, meaning in [("CrAcKs!", "crack"), ("to search", "search"), ("glue", "adhesive / glue"),
                                ("children", "child"), ("wheel", "wheel (part of a vehicle)")]:
            with self.subTest(answer=answer, meaning=meaning):
                self.assertTrue(answers_match(answer, meaning)[0])
        for answer, meaning in [("", "wheel"), ("bird", "game"), ("rodilla", "knee")]:
            with self.subTest(answer=answer):
                self.assertFalse(answers_match(answer, meaning)[0])

    def test_session_loading_filters_invalid_and_duplicate_words(self):
        with tempfile.TemporaryDirectory() as directory:
            path = Path(directory) / "session_synthetic.json"
            payload = {"participantId": "SYNTHETIC", "sessionId": "20260820_120000", "items": [
                {"word": " uno ", "meaning": " one "}, {"word": "UNO", "meaning": "duplicate"},
                {"word": "dos", "meaning": "two"}, {"word": "tres", "meaning": "three"},
                {"word": "", "meaning": "blank word"}, {"word": "cuatro", "meaning": ""}, None]}
            path.write_text(json.dumps(payload), encoding="utf-8-sig")
            record = load_session_file(path)
            self.assertEqual([(i.word, i.meaning) for i in record.items], [("uno", "one"), ("dos", "two"), ("tres", "three")])
            self.assertEqual(record.created_at_utc.isoformat(), "2026-08-20T12:00:00+00:00")
            payload["items"] = payload["items"][:2]
            path.write_text(json.dumps(payload), encoding="utf-8")
            self.assertIsNone(load_session_file(path))
            path.write_text("{broken JSON", encoding="utf-8")
            self.assertIsNone(load_session_file(path))

    def test_unknown_and_blank_lookup_ids_have_stable_errors(self):
        for query, code, status in [("", "missing_id", 400), ("not-a-participant", "session_not_found", 404)]:
            with self.subTest(query=query), self.assertRaises(ApiError) as caught:
                resolve_session(query, FIXTURES)
            self.assertEqual((caught.exception.code, caught.exception.status), (code, status))


if __name__ == "__main__":
    unittest.main()
