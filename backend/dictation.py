"""Reconhecimento local de PCM16 mono, 16 kHz. Sem arquivos de áudio."""
import asyncio
from functools import lru_cache
import json
from pathlib import Path

from fastapi import HTTPException, Request, Response

MODEL = Path(__file__).resolve().parents[1] / "Builds/LocalAI/vosk-model-small-pt-0.3"
WHISPER = MODEL.parent / "whisper-small"
LIMIT = 16000 * 2 * 20
lock = asyncio.Lock()


@lru_cache(maxsize=1)
def load_model():
    import vosk
    vosk.SetLogLevel(-1)
    return vosk.Model(str(MODEL))


def recognize_vosk(audio):
    from vosk import KaldiRecognizer
    decoder = KaldiRecognizer(load_model(), 16000)
    parts = []
    for i in range(0, len(audio), 8000):
        if decoder.AcceptWaveform(audio[i:i + 8000]):
            parts.append(json.loads(decoder.Result())["text"])
    parts.append(json.loads(decoder.FinalResult())["text"])
    return " ".join(part for part in parts if part).strip()


@lru_cache(maxsize=1)
def load_whisper():
    from faster_whisper import WhisperModel
    return WhisperModel(str(WHISPER), device="cpu", compute_type="int8",
                        cpu_threads=4, local_files_only=True)


def recognize_whisper(audio):
    import numpy as np
    samples = np.frombuffer(audio, dtype="<i2").astype(np.float32) / 32768
    if np.max(np.abs(samples)) < 0.001:
        return ""
    segments, _ = load_whisper().transcribe(
        samples, language="pt", beam_size=3, condition_on_previous_text=False,
        vad_filter=True, vad_parameters={"min_speech_duration_ms": 180,
                                         "min_silence_duration_ms": 500})
    return " ".join(s.text.strip() for s in segments
                    if s.no_speech_prob < 0.6 and s.avg_logprob > -1).strip()


def recognize(audio):
    text = recognize_vosk(audio)
    if text or not (WHISPER / "model.bin").is_file():
        return text
    return recognize_whisper(audio)


async def transcribe(request: Request, response: Response):
    if request.headers.get("content-type") != "application/octet-stream":
        raise HTTPException(415, "Formato inválido")
    audio = bytearray()
    async for chunk in request.stream():
        if len(audio) + len(chunk) > LIMIT:
            raise HTTPException(413, "Gravação longa")
        audio.extend(chunk)
    if len(audio) < 8000 or len(audio) % 2:
        raise HTTPException(422, "Gravação inválida")
    if lock.locked():
        raise HTTPException(429, "Reconhecimento ocupado")
    async with lock:
        try:
            text = await asyncio.to_thread(recognize, bytes(audio))
        except Exception:
            raise HTTPException(503, "Reconhecimento indisponível") from None
    response.headers["Cache-Control"] = "no-store"
    return {"text": text}
