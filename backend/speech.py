"""Síntese local no Windows. O texto entra somente como dados via stdin."""
import asyncio
import os
from pathlib import Path
import subprocess

from fastapi import HTTPException, Response
from pydantic import BaseModel, Field


class SpeechRequest(BaseModel):
    text: str = Field(min_length=1, max_length=1000)


SCRIPT = r"""
$ErrorActionPreference='Stop'
Add-Type -AssemblyName System.Speech
$s = New-Object System.Speech.Synthesis.SpeechSynthesizer
$voice = $s.GetInstalledVoices() | Where-Object {
    $_.Enabled -and $_.VoiceInfo.Culture.Name -eq 'pt-BR'
} | Sort-Object { $_.VoiceInfo.Name -notlike '*Maria*' } | Select-Object -First 1
if (!$voice) { throw 'pt-BR' }
$s.SelectVoice($voice.VoiceInfo.Name)
$stream = New-Object System.IO.MemoryStream
$fmt = New-Object System.Speech.AudioFormat.SpeechAudioFormatInfo(22050,16,1)
$s.SetOutputToAudioStream($stream,$fmt)
Register-ObjectEvent $s VisemeReached -SourceIdentifier mouth
$s.Speak([Text.Encoding]::UTF8.GetString([Convert]::FromBase64String([Console]::In.ReadToEnd())))
Unregister-Event -SourceIdentifier mouth
$events = @(Get-Event -SourceIdentifier mouth -ErrorAction SilentlyContinue)
$s.Dispose()
$out = New-Object IO.BinaryWriter([Console]::OpenStandardOutput())
$out.Write([int]$events.Count)
foreach ($e in ($events | Sort-Object { $_.SourceEventArgs.AudioPosition.Ticks })) {
    $out.Write([int]($e.SourceEventArgs.AudioPosition.TotalSeconds * 22050))
    $out.Write([int]$e.SourceEventArgs.Viseme)
}
$out.Write($stream.ToArray())
$out.Flush()
"""


def synthesize(text):
    import base64
    shell = Path(os.environ["SystemRoot"]) / "System32/WindowsPowerShell/v1.0/powershell.exe"
    result = subprocess.run(
        [shell, "-NoProfile", "-NonInteractive", "-Command", SCRIPT],
        input=base64.b64encode(text.encode()), capture_output=True, check=True,
        timeout=25, creationflags=subprocess.CREATE_NO_WINDOW)
    audio = result.stdout
    header = 4 + int.from_bytes(audio[:4], "little") * 8
    if header >= len(audio) or len(audio) % 2 or len(audio) > 22050 * 2 * 180:
        raise ValueError("Áudio inválido")
    return audio


lock = asyncio.Lock()


async def speech(data: SpeechRequest):
    if lock.locked():
        raise HTTPException(429, "Voz ocupada")
    async with lock:
        try:
            audio = await asyncio.to_thread(synthesize, data.text)
        except (OSError, subprocess.SubprocessError, ValueError):
            raise HTTPException(503, "Voz local indisponível") from None
    return Response(audio, media_type="application/octet-stream", headers={"Cache-Control": "no-store"})
