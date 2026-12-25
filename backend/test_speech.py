import struct
import unittest
from unittest.mock import patch

import httpx
from main import app


class SpeechTests(unittest.IsolatedAsyncioTestCase):
    async def asyncSetUp(self):
        self.client = httpx.AsyncClient(transport=httpx.ASGITransport(app=app),
                                        base_url="http://127.0.0.1")
        self.addAsyncCleanup(self.client.aclose)

    async def test_limits(self):
        for text in ("", "a" * 1001):
            response = await self.client.post("/speech", json={"text": text})
            self.assertEqual(response.status_code, 422)

    async def test_no_voice(self):
        with patch("speech.synthesize", side_effect=OSError):
            response = await self.client.post("/speech", json={"text": "Oi"})
            self.assertEqual(response.status_code, 503)

    async def test_binary(self):
        audio = struct.pack("<iiih", 1, 0, 6, 120)
        with patch("speech.synthesize", return_value=audio):
            response = await self.client.post("/speech", json={"text": "Oi"})
            self.assertEqual(response.content, audio)
            self.assertEqual(response.headers["cache-control"], "no-store")
