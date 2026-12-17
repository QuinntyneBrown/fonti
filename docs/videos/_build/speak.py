"""Speaks lines with Kokoro-82M on this computer: python speak.py <model folder> <voice> <speed>, with
a JSON list of [text, wav path] on standard input. The folder holds kokoro.onnx and <voice>.npz."""
import json
import pathlib
import sys
import wave

import numpy
from kokoro_onnx import Kokoro

folder, voice, speed = pathlib.Path(sys.argv[1]), sys.argv[2], float(sys.argv[3])
kokoro = Kokoro(str(folder / "kokoro.onnx"), str(folder / f"{voice}.npz"))
for text, path in json.load(sys.stdin):
    samples, rate = kokoro.create(text, voice=voice, speed=speed, lang="en-us")
    with wave.open(path, "wb") as file:
        file.setnchannels(1)
        file.setsampwidth(2)
        file.setframerate(rate)
        file.writeframes((numpy.clip(samples, -1, 1) * 32767).astype("<i2").tobytes())
