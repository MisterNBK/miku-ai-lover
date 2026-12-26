"""Inicialização local da build ou somente dos serviços para o Editor."""
import ctypes
import os
from pathlib import Path
import subprocess
import sys
import time

import httpx

ROOT = Path(__file__).resolve().parents[1]
BASE = ROOT / "Builds" / "LocalAI"
BUILDS = {"--continuous65r3": "Conversa65R3", "--continuous65r2": "Conversa65R2", "--continuous65": "Conversa65", "--continuous": "Conversa", "--dictation": "Ditado", "--voice": "Voz",
          "--reactions": "Reacoes", "--memory": "Memoria", "--personality": "Personalidade"}
BUILD = next((folder for flag, folder in BUILDS.items() if flag in sys.argv), "ChatLocal")
PLAYER = ROOT / "Builds" / BUILD / "ai waifu.exe"
OLLAMA = BASE / "ollama" / "ollama.exe"


def wait_for(process, url, check):
    with httpx.Client(trust_env=False, timeout=1) as client:
        for _ in range(80):
            if process.poll() is not None:
                break
            try:
                if check(client.get(url).json()):
                    return
            except (httpx.HTTPError, ValueError):
                pass
            time.sleep(0.25)
    raise RuntimeError("Serviço local indisponível. Verifique o modelo e se outra Miku já está aberta.")


def run():
    children = []
    env = dict(os.environ, OLLAMA_HOST="127.0.0.1:11439",
               OLLAMA_MODELS=str(BASE / "models"), OLLAMA_NO_CLOUD="1",
               PYTHONDONTWRITEBYTECODE="1")

    def start(*args):
        child = subprocess.Popen(args, cwd=ROOT, env=env, creationflags=subprocess.CREATE_NO_WINDOW,
                                 stdin=subprocess.DEVNULL, stdout=subprocess.DEVNULL,
                                 stderr=subprocess.DEVNULL)
        children.append(child)
        return child

    try:
        ollama = start(OLLAMA, "serve")
        wait_for(ollama, "http://127.0.0.1:11439/api/tags",
                 lambda data: any(m["name"] == "qwen3:4b" for m in data["models"]))
        api = start(BASE / "venv/Scripts/python.exe", ROOT / "backend/main.py")
        wait_for(api, "http://127.0.0.1:17861/health",
                 lambda data: data.get("service") == "miku-chat-v1")
        if "--editor" in sys.argv:
            input("IA local pronta. Pressione Enter para encerrar os serviços.\n")
        else:
            subprocess.run([PLAYER, "-force-d3d11", "-force-d3d11-bitblt-model"],
                           cwd=PLAYER.parent, check=True)
    finally:
        # A venv do Windows pode iniciar um segundo processo Python.
        for child in reversed(children):
            if child.poll() is None:
                subprocess.run(["taskkill.exe", "/PID", str(child.pid), "/T", "/F"],
                               creationflags=subprocess.CREATE_NO_WINDOW,
                               stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)


if __name__ == "__main__":
    try:
        run()
    except (OSError, RuntimeError, subprocess.CalledProcessError) as exc:
        ctypes.windll.user32.MessageBoxW(0, str(exc), "Miku • IA local", 16)
        sys.exit(1)
