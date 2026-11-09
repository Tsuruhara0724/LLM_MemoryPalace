"""Offline behavior contracts for original-source-code at 88e0780.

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

FIXTURES = Path(__file__).resolve().parent / "fixtures"
MEANINGS = {"rodilla": "knee", "grieta": "crack", "pegamento": "glue", "rueda": "wheel",
            "pajaro": "bird", "juego": "game", "paraguas": "umbrella", "burbuja": "bubble"}
NOW = datetime(2026, 8, 27, 12, tzinfo=timezone.utc)


class DelayedRegressionTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory()
        self.addCleanup(self.temp.cleanup)
        self.results = Path(self.temp.name)
        self.clock = patch("server.utc_now", return_value=NOW)
        self.clock.start()
        self.addCleanup(self.clock.stop)
        self.service = DelayedTestService(FIXTURES, self.results)
        self.started = self.service.start("P-DEMO")
        self.attempt = self.started["attemptId"]

    def manual(self, correct_words=()):
        return [{"questionId": q["questionId"],
                 "answer": MEANINGS[q["word"]] if q["word"] in correct_words else "",
                 "responseTimeMs": 1200} for q in self.started["manualQuestions"]]

    def choices(self, round_two, correct_words=()):
        return [{"questionId": q["questionId"],
                 "optionId": next(o["optionId"] for o in q["options"]
                                  if (o["label"] == MEANINGS[q["word"]]) == (q["word"] in correct_words)),
                 "responseTimeMs": 900} for q in round_two["choiceQuestions"]]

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
        self.assertEqual(list(self.results.iterdir()), [])

    def test_incomplete_manual_can_be_retried_without_advancing_or_saving(self):
        responses = self.manual()
        self.assert_api_error("incomplete_manual", 400,
                              lambda: self.service.submit_manual(self.attempt, responses[:-1]))
        self.assertEqual(list(self.results.iterdir()), [])
        second = self.service.submit_manual(self.attempt, responses)
        self.assertEqual(len(second["choiceQuestions"]), 8)
        self.assertEqual(list(self.results.iterdir()), [])

    def test_choice_cannot_precede_manual_and_manual_cannot_be_submitted_twice(self):
        self.assert_api_error("wrong_phase", 409, lambda: self.service.submit_choice(self.attempt, []))
        self.service.submit_manual(self.attempt, self.manual())
        self.assert_api_error("wrong_phase", 409,
                              lambda: self.service.submit_manual(self.attempt, self.manual()))

    def test_invalid_choices_can_be_corrected_without_partial_exports(self):
        second = self.service.submit_manual(self.attempt, self.manual())
        responses = self.choices(second)
        self.assert_api_error("incomplete_choice", 400,
                              lambda: self.service.submit_choice(self.attempt, responses[:-1]))
        invalid = [dict(response) for response in responses]
        invalid[0]["optionId"] = "not-an-option"
        self.assert_api_error("invalid_option", 400,
                              lambda: self.service.submit_choice(self.attempt, invalid))
        self.assertEqual(list(self.results.iterdir()), [])
        summary = self.service.submit_choice(self.attempt, responses)
        self.assertEqual((summary["manualScore"], summary["choiceScore"]), (0, 0))

    def test_partial_scores_and_export_schema_preserve_word_alignment(self):
        second = self.service.submit_manual(self.attempt, self.manual({"rodilla", "grieta", "rueda"}))
        for question in second["choiceQuestions"]:
            self.assertEqual(set(question), {"questionId", "word", "options"})
            self.assertEqual(len(question["options"]), 3)
            self.assertEqual(len({o["label"] for o in question["options"]}), 3)
            self.assertIn(MEANINGS[question["word"]], [o["label"] for o in question["options"]])
            for option in question["options"]:
                self.assertEqual(set(option), {"optionId", "label"})
        summary = self.service.submit_choice(self.attempt, self.choices(second, {"juego", "paraguas"}))
        self.assertEqual((summary["manualScore"], summary["choiceScore"], summary["wordCount"]), (3, 2, 8))
        files = list(self.results.glob("delayed_*.json"))
        self.assertEqual(len(files), 1)
        payload = json.loads(files[0].read_text(encoding="utf-8"))
        self.assertEqual(set(payload), {
            "schemaVersion", "testType", "participantId", "sessionId", "sourceExperimentExport",
            "studyCreatedAtUtc", "scheduledForUtc", "startedAtUtc", "manualSubmittedAtUtc",
            "choiceSubmittedAtUtc", "completedAtUtc", "daysSinceStudy", "attemptNumber", "wordCount",
            "manualScore", "manualTotal", "choiceScore", "choiceTotal", "manualResponses", "choiceResponses"})
        self.assertEqual((payload["schemaVersion"], payload["manualTotal"], payload["choiceTotal"]), (1, 8, 8))
        self.assertEqual((payload["manualScore"], payload["choiceScore"], payload["attemptNumber"]), (3, 2, 1))
        self.assertEqual(payload["testType"], "one_week_delayed_vocabulary")
        with files[0].with_suffix(".csv").open(encoding="utf-8-sig", newline="") as stream:
            reader = csv.DictReader(stream)
            self.assertEqual(reader.fieldnames, [
                "participant_id", "session_id", "attempt_number", "completed_at_utc", "target_word",
                "expected_meaning", "manual_answer", "manual_match_mode", "manual_response_time_ms",
                "manual_correct", "choice_options", "choice_answer", "choice_response_time_ms", "choice_correct"])
            rows = list(reader)
        self.assertEqual(len(rows), 8)
        self.assertEqual({r["target_word"] for r in rows}, set(MEANINGS))
        self.assertEqual({r["target_word"] for r in rows if r["manual_correct"] == "True"}, {"rodilla", "grieta", "rueda"})
        self.assertEqual({r["target_word"] for r in rows if r["choice_correct"] == "True"}, {"juego", "paraguas"})
        for row in rows:
            self.assertEqual(row["expected_meaning"], MEANINGS[row["target_word"]])
            self.assertEqual((row["manual_response_time_ms"], row["choice_response_time_ms"]), ("1200", "900"))

    def test_finished_attempt_cannot_write_a_second_result(self):
        second = self.service.submit_manual(self.attempt, self.manual())
        responses = self.choices(second)
        self.service.submit_choice(self.attempt, responses)
        self.assert_api_error("wrong_phase", 409, lambda: self.service.submit_choice(self.attempt, responses))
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
