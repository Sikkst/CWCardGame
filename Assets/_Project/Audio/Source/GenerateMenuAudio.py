"""Rebuild original, deterministic menu sounds with Python + NumPy; no recorded samples.

Run this file from any directory. Outputs 16-bit stereo WAV at 22050 Hz.
The drone is a seamless 24-second atmospheric bed, not a full composed soundtrack.
"""
from pathlib import Path
import wave
import numpy as np

RATE = 22050
OUT = Path(__file__).resolve().parents[2] / 'Resources' / 'Presentation'


def save(name, samples, peak):
    samples -= samples.mean(axis=0)
    samples *= peak / max(float(np.max(np.abs(samples))), 1e-9)
    data = np.round(samples * 32767).astype('<i2')
    with wave.open(str(OUT / (name + '.wav')), 'wb') as stream:
        stream.setnchannels(2)
        stream.setsampwidth(2)
        stream.setframerate(RATE)
        stream.writeframes(data.tobytes())
    print(name, 'seconds=', len(samples) / RATE, 'peak=', float(np.max(np.abs(samples))))


def drone():
    seconds = 24
    t = np.arange(RATE * seconds) / RATE
    signal = np.zeros((len(t), 2))
    # Every frequency and envelope completes an integer number of cycles.
    # The loop therefore needs no runtime crossfade or abrupt gain reset.
    for i, (freq, gain) in enumerate([(55, .36), (82.4069, .18), (110, .10), (116.5409, .025), (164.8138, .045)]):
        f = round(freq * seconds) / seconds
        for channel in range(2):
            phase = i * .79 + channel * .15
            breath = .75 + .20 * np.sin(2 * np.pi * t / seconds + phase)
            signal[:, channel] += gain * breath * np.sin(2 * np.pi * f * t + phase)
    # Sparse soft bell partials, wrapped around the loop boundary.
    for index, start in enumerate([2., 8., 14., 20.]):
        age = (t - start) % seconds
        f = [220, 261.6256, 207.6523, 164.8138][index]
        envelope = (1 - np.exp(-age * 9)) * np.exp(-age * 1.5)
        bell = envelope * (.6 * np.sin(2 * np.pi * f * age) + .12 * np.sin(2 * np.pi * f * 2.005 * age))
        signal[:, index % 2] += .09 * bell
        signal[:, (index + 1) % 2] += .055 * bell
    save('MenuDrone', signal, .28)


def effect(name, seconds, frequency, peak):
    t = np.arange(int(RATE * seconds)) / RATE
    envelope = (1 - np.exp(-t * 1400)) * np.exp(-t * (35 if name == 'UiHover' else 24))
    envelope *= np.minimum(1, (seconds - t) / .025)
    tone = np.sin(2 * np.pi * frequency * t) + .22 * np.sin(2 * np.pi * frequency * 1.498 * t)
    if name == 'UiClick':
        rng = np.random.default_rng(731)
        noise = rng.normal(0, .12, len(t))
        noise = np.convolve(noise, np.ones(7) / 7, mode='same')
        tone += noise
    mono = tone * envelope
    save(name, np.column_stack([mono, mono]), peak)


if __name__ == '__main__':
    OUT.mkdir(parents=True, exist_ok=True)
    drone()
    effect('UiHover', .14, 660, .10)
    effect('UiClick', .24, 220, .20)
