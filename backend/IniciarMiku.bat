@echo off
cd /d "%~dp0.."
if not exist "backend\launcher.py" cd ..
if not exist "Builds\LocalAI\venv\Scripts\pythonw.exe" (
    echo Ambiente local ausente. Consulte backend\README.md.
    pause
    exit /b 1
)
start "" "Builds\LocalAI\venv\Scripts\pythonw.exe" -B "backend\launcher.py" --continuous65r3
