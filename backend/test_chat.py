import unittest
from unittest.mock import AsyncMock, patch

import httpx
from main import app


class ChatTests(unittest.IsolatedAsyncioTestCase):
    async def asyncSetUp(self):
        self.client = httpx.AsyncClient(transport=httpx.ASGITransport(app=app),
                                        base_url="http://127.0.0.1")
        self.addAsyncCleanup(self.client.aclose)

    async def test_reply(self):
        with patch("main.generate", new=AsyncMock(return_value={"reply": "Olá!"})):
            result = await self.client.post("/chat", json={"message": "Oi"})
            self.assertEqual(result.json(), {"reply": "Olá!"})

    async def test_invalid_input(self):
        for data in [{"message": " "}, {"message": "x" * 1001},
                     {"message": "oi", "history": [{"role": "system", "content": "x"}]}]:
            self.assertEqual((await self.client.post("/chat", json=data)).status_code, 422)

    async def test_browser_origin(self):
        result = await self.client.post("/chat", headers={"Origin": "https://example.org"},
                                        json={"message": "Oi"})
        self.assertEqual(result.status_code, 403)

    async def test_invalid_model_reply(self):
        with patch("main.generate", new=AsyncMock(side_effect=ValueError)):
            result = await self.client.post("/chat", json={"message": "Oi"})
            self.assertEqual(result.status_code, 503)
