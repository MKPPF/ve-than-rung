"""Stage the portable webcam worker beside the Windows player."""
import argparse
import hashlib
import json
from pathlib import Path
import shutil
import subprocess
import sys
import tempfile
from urllib.request import urlopen
import zipfile

from run_pipeline import load_pipeline

ROOT = Path(__file__).resolve().parent
PYTHON_URL = "https://www.python.org/ftp/python/3.13.17/python-3.13.17-embed-amd64.zip"
PYTHON_SHA256 = "9e35319bffedab8b36ad44d8f377cb4f1733bcec257a0b6d04d94f01486ddb38"
PACKAGES = (
    "mediapipe", "numpy", "opencv-contrib-python",
    "winrt-Windows.Foundation", "winrt-Windows.Security.Authorization.AppCapabilityAccess",
)


def package(destination):
    classifier = ROOT / "models" / "gesture_mlp.npz"
    if not classifier.is_file():
        raise FileNotFoundError(f"Missing trained gesture model: {classifier}")
    destination.parent.mkdir(parents=True, exist_ok=True)
    with tempfile.TemporaryDirectory(prefix=".hg-", dir=destination.parent) as scratch:
        stage = Path(scratch) / "HandGestures"
        runtime = stage / "Runtime"
        with urlopen(PYTHON_URL, timeout=60) as response:
            archive = Path(scratch) / "python.zip"
            with archive.open("wb") as output:
                shutil.copyfileobj(response, output)
        if hashlib.sha256(archive.read_bytes()).hexdigest() != PYTHON_SHA256:
            raise ValueError("The embedded Python archive does not match its release checksum.")
        with zipfile.ZipFile(archive) as bundle:
            bundle.extractall(runtime)
        (runtime / "python313._pth").write_text("python313.zip\n.\npackages\nimport site\n", encoding="ascii")
        subprocess.run([
            sys.executable, "-m", "pip", "install", "--only-binary=:all:", "--no-compile",
            "--platform", "win_amd64", "--implementation", "cp", "--python-version", "3.13", "--abi", "cp313",
            "--timeout", "30", "--retries", "2", "--target", str(runtime / "packages"),
            "--constraint", str(ROOT / "requirements-lock.txt"), *PACKAGES,
        ], check=True, timeout=420)

        shutil.copy2(ROOT / "run_pipeline.py", stage)
        notebook_path = ROOT / "HandGestureControl.ipynb"
        notebook = json.loads(notebook_path.read_text(encoding="utf-8"))
        runtime_notebook = {
            "nbformat": notebook["nbformat"], "nbformat_minor": notebook["nbformat_minor"], "metadata": {},
            "cells": [
                {"cell_type": "code", "id": cell["id"], "source": cell["source"], "outputs": [],
                 "execution_count": None, "metadata": {"pipeline": "definitions", "runtime": True}}
                for cell in notebook["cells"]
                if cell["cell_type"] == "code" and cell["metadata"].get("runtime")
            ],
        }
        (stage / notebook_path.name).write_text(json.dumps(runtime_notebook, ensure_ascii=False), encoding="utf-8")
        shutil.copytree(ROOT / "licenses", stage / "Licenses")
        models = stage / "models"
        models.mkdir()
        shutil.copy2(classifier, models)
        landmarker = ROOT / "models" / "hand_landmarker.task"
        if landmarker.is_file():
            shutil.copy2(landmarker, models)
        else:
            load_pipeline(runtime_only=True).ensure_landmarker(models / landmarker.name)

        subprocess.run(
            [str(runtime / "python.exe"), "-B", "run_pipeline.py", "doctor"],
            cwd=stage, check=True, timeout=60,
        )
        subprocess.run(
            [str(runtime / "python.exe"), "-B", "-c",
             "from winrt.windows.security.authorization.appcapabilityaccess import AppCapability"],
            cwd=stage, check=True, timeout=30,
        )
        # Publish only a verified directory. Keep the previous build if publishing fails.
        previous = Path(scratch) / "previous"
        if destination.exists():
            destination.rename(previous)
        try:
            stage.rename(destination)
        except OSError:
            if previous.exists():
                previous.rename(destination)
            raise
    print(f"Portable hand gesture runtime: {destination}", flush=True)


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("destination", type=Path)
    package(parser.parse_args().destination.resolve())
