"""Offline language-markup contract; does not call Azure or claim an audio listening test."""
import sys
import unittest
import xml.etree.ElementTree as ET
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
from local_tts_server import SpeechRequest, build_azure_ssml, load_formal_spanish_words


class IsolatedStorySpeechTests(unittest.TestCase):
    def test_english_inflection_and_spanish_label_use_distinct_languages(self):
        text = "You forgot (olvidar) your umbrella. Cold rain soaks your hair on the walk home."
        ssml = build_azure_ssml(SpeechRequest(input=text, language="en"), load_formal_spanish_words())
        root = ET.fromstring(ssml)
        xml_language = "{http://www.w3.org/XML/1998/namespace}lang"
        namespace = {"s": "http://www.w3.org/2001/10/synthesis"}
        self.assertEqual(root.attrib[xml_language], "en-US")
        spans = root.findall(".//s:lang", namespace)
        self.assertEqual([(span.text, span.attrib[xml_language]) for span in spans], [("olvidar", "es-ES")])
        self.assertEqual("".join(root.itertext()), text)

    def test_accented_label_and_english_plural_are_preserved(self):
        text = "Two birds (pájaro) steal your breakfast while their bright wings brush your face."
        ssml = build_azure_ssml(SpeechRequest(input=text, language="en"), load_formal_spanish_words())
        self.assertIn('birds (<lang xml:lang="es-ES">pájaro</lang>)', ssml)
        self.assertEqual("".join(ET.fromstring(ssml).itertext()), text)


if __name__ == "__main__":
    unittest.main()
