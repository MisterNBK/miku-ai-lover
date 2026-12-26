import unittest
from unittest.mock import patch
import httpx
from main import app
from dictation import LIMIT


class DictationTests(unittest.IsolatedAsyncioTestCase):
    async def asyncSetUp(self):
        self.client = httpx.AsyncClient(transport=httpx.ASGITransport(app=app),
                                        base_url="http://127.0.0.1")
        self.addAsyncCleanup(self.client.aclose)

    async def post(self, length, mime="application/octet-stream"):
        return await self.client.post("/transcribe", content=bytes(length),
                                      headers={"Content-Type": mime})

    async def test_invalid(self):
        self.assertEqual((await self.post(8000, "text/plain")).status_code, 415)
        for length in (0, 7998, 8001):
            self.assertEqual((await self.post(length)).status_code, 422)
        self.assertEqual((await self.post(LIMIT + 2)).status_code, 413)

    async def test_transcript(self):
        with patch("dictation.recognize", return_value="olá"):
            result = await self.post(LIMIT)
            self.assertEqual(result.json(), {"text": "olá"})
            self.assertEqual(result.headers["cache-control"], "no-store")

    async def test_missing_model(self):
        with patch("dictation.recognize", side_effect=ImportError):
            self.assertEqual((await self.post(8000)).status_code, 503)

    async def test_second_attempt(self):
        with patch("dictation.recognize_vosk", return_value=""), \
                patch("dictation.WHISPER") as folder, \
                patch("dictation.recognize_whisper", return_value="bom dia") as retry:
            folder.__truediv__.return_value.is_file.return_value = True
            self.assertEqual((await self.post(8000)).json(), {"text": "bom dia"})
            retry.assert_called_once_with(bytes(8000))

    async def test_first_attempt_succeeds(self):
        with patch("dictation.recognize_vosk", return_value="olá"), \
                patch("dictation.recognize_whisper") as retry:
            self.assertEqual((await self.post(8000)).json(), {"text": "olá"})
            retry.assert_not_called()

    async def test_silence(self):
        with patch("dictation.recognize_vosk", return_value=""), \
                patch("dictation.load_whisper") as model:
            self.assertEqual((await self.post(32000)).json(), {"text": ""})
            model.assert_not_called()
