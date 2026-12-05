"""Deterministic original chamber-horror score and effects. Python + NumPy, no samples.

Run from any directory. Writes stereo 16-bit/32000-Hz WAVs and a numeric QA report.
Musical note tails and delays wrap across each loop; no end-of-loop gain reset.
"""
from pathlib import Path
import json
import wave
import numpy as np

RATE = 32000
ROOT = Path(__file__).resolve().parents[2]
OUT = ROOT / 'Resources' / 'Presentation' / 'Audio'
REPORT = ROOT.parents[1] / 'Logs' / 'Presentation' / 'audio-wave-validation.json'
RNG = np.random.default_rng(120226)
STATS = {}


def frequency(midi):
    return 440 * 2 ** ((midi - 69) / 12)


def save(name, sound, peak, loop=False):
    sound = np.asarray(sound, dtype=np.float64)
    if sound.ndim == 1:
        sound = np.column_stack((sound, sound))
    if loop:
        # Small smooth boundary correction; preserve the musical tail instead of fading to silence.
        edge = int(.015 * RATE)
        correction = (sound[0] - sound[-1]) / 2
        window = .5 * (1 + np.cos(np.linspace(0, np.pi, edge)))
        sound[:edge] -= window[:, None] * correction
        sound[-edge:] += window[::-1, None] * correction
    sound -= sound.mean(axis=0)
    sound *= peak / max(float(np.max(np.abs(sound))), 1e-9)
    if not loop:
        edge = min(int(.008 * RATE), len(sound) // 4)
        sound[:edge] *= np.linspace(0, 1, edge)[:, None]
        sound[-edge:] *= np.linspace(1, 0, edge)[:, None]
    pcm = np.round(sound * 32767).astype('<i2')
    with wave.open(str(OUT / (name + '.wav')), 'wb') as stream:
        stream.setnchannels(2); stream.setsampwidth(2); stream.setframerate(RATE)
        stream.writeframes(pcm.tobytes())
    jump = float(np.max(np.abs(sound[0] - sound[-1])))
    STATS[name] = dict(seconds=round(len(sound) / RATE, 3), peak=float(np.max(np.abs(sound))),
                       rms=float(np.sqrt(np.mean(sound ** 2))), seam_jump=jump, loop=loop)
    assert np.isfinite(sound).all() and np.max(np.abs(pcm.astype(np.int32))) < 32767
    assert STATS[name]['rms'] > .001, (name, 'silent output')
    if loop:
        # Numerically continuous wrap; PCM rounding keeps the endpoints identical.
        assert jump < 1e-6, (name, jump)
    print(name, STATS[name])


def voice(midi, seconds, kind='bell'):
    t = np.arange(int(seconds * RATE)) / RATE
    f = frequency(midi)
    if kind == 'string':
        carrier = sum(np.sin(2*np.pi*f*k*t + .015*np.sin(2*np.pi*4.3*t)) / k**1.6 for k in range(1, 7))
        envelope = np.minimum(t / .45, 1) * np.minimum((seconds - t) / .8, 1)
    elif kind == 'bass':
        carrier = np.sin(2*np.pi*f*t) + .18*np.sin(2*np.pi*f*2*t)
        envelope = (1-np.exp(-t*45)) * np.exp(-t*3) * np.minimum((seconds-t)/.1, 1)
    else:
        carrier = np.sin(2*np.pi*f*t) + .24*np.sin(2*np.pi*f*2.006*t)*np.exp(-t*2) + .09*np.sin(2*np.pi*f*3.93*t)*np.exp(-t*4)
        envelope = (1-np.exp(-t*180)) * np.exp(-t*(1.4 if kind == 'bell' else 4)) * np.minimum((seconds-t)/.12, 1)
    return carrier * envelope


def place(mix, mono, start, gain=1, pan=0, wrap=True):
    indices = np.arange(len(mono)) + int(start * RATE)
    if not wrap:
        valid = (indices >= 0) & (indices < len(mix)); mono = mono[valid]; indices = indices[valid]
    indices %= len(mix)
    for channel, amount in enumerate([np.sqrt((1-pan)/2), np.sqrt((1+pan)/2)]):
        np.add.at(mix[:, channel], indices, mono * gain * amount)


def drum(seconds=.5, high=False):
    t = np.arange(int(seconds * RATE)) / RATE
    if high:
        noise = RNG.normal(0, 1, len(t))
        noise -= np.convolve(noise, np.ones(13)/13, mode='same')
        return noise * np.exp(-t*30) * (1-np.exp(-t*800))
    phase = 2*np.pi*(48*t + 65*.035*(1-np.exp(-t/.035)))
    return np.sin(phase) * np.exp(-t*10) * (1-np.exp(-t*650))


def theme(name, bpm, tension, percussion):
    beat = 60/bpm; seconds = 64*beat
    mix = np.zeros((round(seconds*RATE), 2))
    progression = [(45, [0, 3, 7]), (41, [0, 4, 7]), (40, [0, 4, 7]), (45, [0, 3, 7])]
    motif = [12, 7, 15, 14, 12, 19, 11, 7]
    for bar in range(16):
        root, chord = progression[(bar//2) % 4]
        start = bar*4*beat
        for note in chord:
            place(mix, voice(root+12+note, 5*beat, 'string'), start, .105, (note-3)/12)
        # A sparse, recurring prepared-bell phrase over an ostinato.
        for step in range(4 if tension else 2):
            midi = root + motif[(bar*2+step) % len(motif)] + (12 if name == 'MenuTheme' else 0)
            place(mix, voice(midi, 3.5*beat), start+step*(beat if tension else 2*beat), .12, (-1)**step*.35)
        for step in range(4 if tension else 2):
            place(mix, voice(root-12, beat*1.4, 'bass'), start+step*(beat if tension else beat*2), .20)
        if tension > 1 and bar % 2:
            place(mix, voice(root+25, 2*beat, 'string'), start+2*beat, .045, .5)
        if percussion:
            for step in [0, 2]:
                place(mix, drum(), start+step*beat, .22)
                if tension > 1: place(mix, drum(.3), start+(step+.5)*beat, .09)
            for step in [1, 3]:
                place(mix, drum(.22, True), start+step*beat, .032, (-1)**step*.25)
    # A very quiet periodic undertone and wrapped stereo chamber reflections.
    t = np.arange(len(mix))/RATE
    for channel in range(2):
        mix[:, channel] += .018*np.sin(2*np.pi*round(55*seconds)/seconds*t + channel*.17)
    dry = mix.copy()
    for delay, gain in [(.173, .17), (.317, .10), (.503, .055)]:
        mix += np.roll(dry[:, ::-1], round(delay*RATE), axis=0)*gain
    save(name, mix, .25, True)


def effect(name, seconds, tone):
    t = np.arange(round(seconds*RATE))/RATE
    noise = RNG.normal(0, 1, len(t))
    soft = np.convolve(noise, np.ones(17)/17, mode='same')
    attack = 1-np.exp(-t*350)
    if tone == 'physical':
        mono = (soft*1.5 + .18*np.sin(2*np.pi*(180*t-110*t*t))) * attack*np.exp(-t*13)
    elif tone == 'attack':
        mono = soft*np.sin(np.pi*t/seconds)**2 * 1.7
    elif tone == 'damage':
        mono = (soft*2 + .45*np.sin(2*np.pi*(75*t+30*.02*(1-np.exp(-t/.02))))) * attack*np.exp(-t*17)
    elif tone == 'death':
        mono = (soft + .25*np.sin(2*np.pi*(150*t-50*t*t))) * attack*np.exp(-t*5)
    elif tone in ('draw', 'discard'):
        mono = soft*attack*np.exp(-t*(18 if tone == 'draw' else 10)) * (1+.5*np.sin(2*np.pi*31*t))
    else:
        notes = {'spell':[69,72,80], 'summon':[45,52,57,72], 'heal':[72,76,79], 'block':[64,71],
                 'gold':[88,92,95], 'reward':[69,76,81], 'pact':[45,56,64,69],
                 'victory':[57,60,64,69,72], 'defeat':[52,51,45]}[tone]
        stereo = np.zeros((len(t), 2))
        for i, note in enumerate(notes):
            place(stereo, voice(note, max(.15, seconds-i*.1)), i*.10, .5 if tone != 'summon' else .4, (i % 3-1)*.3, False)
        if tone in ('spell','summon','pact'): stereo += (soft*attack*np.exp(-t*4))[:,None]*.08
        save(name, stereo, .45); return
    save(name, mono, .45)


if __name__ == '__main__':
    OUT.mkdir(parents=True, exist_ok=True)
    theme('MenuTheme', 80, 0, False)
    theme('JourneyTheme', 72, 0, False)
    theme('BattleTheme', 96, 1, True)
    theme('BossTheme', 112, 2, True)
    for name, duration in [('Physical',.26),('Spell',.65),('Summon',1.1),('Attack',.20),('Damage',.25),('Block',.42),
                           ('Heal',.85),('Draw',.20),('Discard',.28),('Death',.65),('Gold',.65),('Reward',.85),
                           ('Pact',1.2),('Victory',2.4),('Defeat',2.5)]:
        effect(name, duration, name.lower())
    REPORT.parent.mkdir(parents=True, exist_ok=True)
    REPORT.write_text(json.dumps(STATS, indent=2), encoding='utf-8')
