import unittest
from pydantic import ValidationError
from main import Chat, build_messages, PROMPT
from personality import Context, guidance, MOODS, BONDS, PERIODS


def sample(**changes):
    data = dict(name="Miku", language="pt-BR", description="Gosta de música.",
                charisma=90, affection=85, curiosity=80, playfulness=85,
                sociability=75, patience=65, sensitivity=70, independence=40,
                mood="Happy", relationship="Friendly", happiness=80, energy=100,
                boredom=0, currentCuriosity=70, irritation=0, sleepiness=0,
                localTime="09:05", period="Manha")
    return Context(**(data | changes))


class PersonalityTests(unittest.TestCase):
    def test_legacy(self):
        self.assertEqual(build_messages(Chat(message="Olá"))[0]["content"], PROMPT)

    def test_variations(self):
        for field, options in [("mood", MOODS), ("relationship", BONDS), ("period", PERIODS)]:
            for value, phrase in options.items():
                self.assertIn(phrase, guidance(sample(**{field: value})))

    def test_traits_and_needs(self):
        for field in ("charisma", "affection", "curiosity", "playfulness", "sociability",
                      "patience", "sensitivity", "independence", "happiness", "energy",
                      "boredom", "currentCuriosity", "irritation", "sleepiness"):
            with self.subTest(field=field):
                self.assertNotEqual(guidance(sample(**{field: 0})), guidance(sample(**{field: 100})))

    def test_no_playful_tone_when_tired_or_irritated(self):
        for context in [sample(energy=20), sample(irritation=80), sample(mood="Sleepy")]:
            self.assertNotIn("humor leve", guidance(context))

    def test_profile_and_time(self):
        chat = Chat(message="Oi", context=sample(name="Lia", localTime="10:11"))
        message = build_messages(chat)[0]["content"]
        for phrase in ["Lia", "10:11", "Gosta de música.", "pt-BR"]:
            self.assertIn(phrase, message)

    def test_invalid(self):
        for data in [dict(energy=-1), dict(affection=101), dict(localTime="28:00"),
                     dict(mood="Unknown"), dict(relationship="Admin")]:
            with self.assertRaises(ValidationError):
                sample(**data)
