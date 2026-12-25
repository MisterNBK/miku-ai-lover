import unittest
from main import TONES, Chat, build_messages, parse_reply


class Reactions(unittest.TestCase):
    def test_allowed(self):
        for tone in TONES:
            self.assertEqual(parse_reply({"reply": "Oi", "tone": tone}, True)["tone"], tone)

    def test_invalid(self):
        for tone in (None, "", "ShortDance", {"action": "run"}):
            self.assertEqual(parse_reply({"reply": "Oi", "tone": tone}, True),
                             {"reply": "Oi", "tone": "neutral"})

    def test_legacy(self):
        self.assertEqual(parse_reply({"reply": "Oi", "tone": "happy"}, False), {"reply": "Oi"})
        self.assertNotIn("tone", build_messages(Chat(message="Oi"))[0]["content"])
