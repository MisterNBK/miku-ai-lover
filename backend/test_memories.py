import unittest

from pydantic import ValidationError
from main import Chat, build_messages


class MemoryTests(unittest.TestCase):
    def test_legacy(self):
        self.assertEqual(build_messages(Chat(message="Oi")),
                         build_messages(Chat(message="Oi", memories=[])))

    def test_context_is_not_a_system_instruction(self):
        messages = build_messages(Chat(message="Qual minha cor?",
                                       memories=["Minha cor favorita é turquesa"]))
        self.assertNotIn("turquesa", messages[0]["content"])
        self.assertEqual(messages[1]["role"], "user")
        self.assertIn("turquesa", messages[1]["content"])
        self.assertIn("Qual minha cor?", messages[-1]["content"])

    def test_bounds(self):
        for facts in [["a"] * 11, ["a" * 121], [" "]]:
            with self.assertRaises(ValidationError):
                Chat(message="Oi", memories=facts)
