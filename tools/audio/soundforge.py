"""SoundForge: the shard's own sound effects, from recipes, and the check for them.

    python soundforge.py make <preset> 0xNNNN [--seed N]   write a recipe from a preset (recipes/0xNNNN.json)
    python soundforge.py render [0xNNNN ...]                recipes -> out/0xNNNN.wav, to listen to
    python soundforge.py check                              formats, lengths, and how much of each round is done
    python soundforge.py presets                            list the presets
    python soundforge.py listen                             out/listen.html: hear them all in a browser

Where sounds come from (the pack takes both; a WAV wins over a recipe with the same number):
  tools/audio/recipes/0xNNNN.json   a recipe: layers of tones and noise with pitch slides, envelopes and filters,
                                    made by this tool. Small, readable, easy to tweak; 100% ours.
  tools/audio/sounds/0xNNNN.wav     a finished sound (made elsewhere, or a CC0 sound cleaned up). Must be
                                    22,050 Hz, mono, 16-bit, and listed in CREDITS.md with its source and licence.

Recipe format:
  {"layers": [{"wave": "noise", "length": 0.25, "freq": 900, "freq_end": 300, "attack": 0.005, "decay": 0.08,
               "volume": 1.0, "delay": 0.0, "lowpass": 3000, "lowpass_end": 800, "highpass": 0,
               "vibrato": [rate_hz, depth_fraction]}],
   "reverb": 0.15, "volume": 0.9, "stretch": 1.0, "repeat": [times, seconds_apart]}
  stretch (optional) makes the whole sound longer and slower; repeat (optional) plays it several times.
  wave: sine, square, saw, triangle, noise, crackle (sparse pops, "density" 0-1); noise and crackle use
  lowpass/highpass for their colour and ignore freq.
"""
import argparse
import json
import os
import random
import re
import struct
import sys
import wave

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
RECIPES = os.path.join(HERE, "recipes")
SOUNDS = os.path.join(HERE, "sounds")
OUT = os.path.join(HERE, "out")
RATE = 22050
NAME = re.compile(r"^0x([0-9A-Fa-f]{4})\.(json|wav)$")


# ------------------------------------------------------------------ synthesis

def one_pole(x, cutoff, high=False):
    """A one-pole low- or high-pass; cutoff may be an array (a sweep)."""
    cutoff = np.broadcast_to(np.asarray(cutoff, dtype=float), x.shape)
    a = np.exp(-2.0 * np.pi * np.clip(cutoff, 1.0, RATE / 2 - 1) / RATE)
    y = np.empty_like(x)
    acc = 0.0
    for i in range(len(x)):
        acc = (1 - a[i]) * x[i] + a[i] * acc
        y[i] = acc
    return x - y if high else y


def layer(spec, rng):
    n = max(1, int(spec.get("length", 0.3) * RATE))
    t = np.arange(n) / RATE
    frac = t / max(t[-1], 1e-9)
    f0 = float(spec.get("freq", 440))
    f1 = float(spec.get("freq_end", f0))
    freq = f0 * (f1 / f0) ** frac if f0 > 0 and f1 > 0 else f0 + (f1 - f0) * frac
    if "vibrato" in spec:
        rate, depth = spec["vibrato"]
        freq = freq * (1 + depth * np.sin(2 * np.pi * rate * t))
    phase = np.cumsum(freq) / RATE
    wave_ = spec.get("wave", "sine")
    if wave_ == "noise":
        x = rng.uniform(-1, 1, n)
    elif wave_ == "crackle":  # sparse pops: fire, cloth, gravel
        x = (rng.random(n) < spec.get("density", 0.02)) * rng.uniform(-1, 1, n)
    elif wave_ == "square":
        x = np.where((phase % 1) < spec.get("duty", 0.5), 1.0, -1.0)
    elif wave_ == "saw":
        x = 2 * (phase % 1) - 1
    elif wave_ == "triangle":
        x = 2 * np.abs(2 * (phase % 1) - 1) - 1
    else:
        x = np.sin(2 * np.pi * phase)
    if spec.get("lowpass"):
        lp0 = spec["lowpass"]
        lp1 = spec.get("lowpass_end", lp0)
        x = one_pole(x, lp0 * (lp1 / lp0) ** frac)
        x = one_pole(x, lp0 * (lp1 / lp0) ** frac)  # twice: a steeper slope
    if spec.get("highpass"):
        x = one_pole(x, spec["highpass"], high=True)
    attack = max(spec.get("attack", 0.005), 1e-4)
    decay = max(spec.get("decay", spec.get("length", 0.3) / 3), 1e-4)
    env = np.minimum(t / attack, 1.0) * np.exp(-np.maximum(t - attack, 0) / decay)
    fade = min(n, int(0.005 * RATE))
    env[-fade:] *= np.linspace(1, 0, fade)
    x = x * env
    peak = np.max(np.abs(x)) or 1.0
    x = x / peak * spec.get("volume", 1.0)
    delay = int(spec.get("delay", 0.0) * RATE)
    return np.concatenate([np.zeros(delay), x])


def render(recipe, seed=0):
    rng = np.random.default_rng(seed)
    stretch = recipe.get("stretch", 1.0)  # longer and slower: every time in the recipe times this
    layers = [dict(l, **{k: l[k] * stretch for k in ("length", "decay", "attack", "delay") if k in l})
              for l in recipe["layers"]]
    parts = [layer(l, rng) for l in layers]
    n = max(len(p) for p in parts)
    mix = np.zeros(n)
    for p in parts:
        mix[: len(p)] += p
    if "repeat" in recipe:  # [times, seconds apart]: a repeated action (picking a lock, cutting cloth)
        times, gap = recipe["repeat"]
        step = int(gap * RATE)
        out = np.zeros(step * (times - 1) + len(mix))
        for i in range(times):
            out[i * step: i * step + len(mix)] += mix * (1.0 - 0.12 * (i % 2))
        mix = out
    room = recipe.get("reverb", 0.0)
    if room > 0:
        tail = int(0.35 * RATE)
        mix = np.concatenate([mix, np.zeros(tail)])
        out = mix.copy()
        for d, g in ((0.029, 0.5), (0.037, 0.45), (0.044, 0.4), (0.051, 0.35)):
            k = int(d * RATE)
            buf = np.zeros_like(mix)
            for i in range(k, len(mix)):
                buf[i] = mix[i - k] + g * buf[i - k]
            out += room * buf / 4
        mix = out
        # trim the silent end
        loud = np.nonzero(np.abs(mix) > 1e-3 * np.max(np.abs(mix)))[0]
        mix = mix[: (loud[-1] + 1) if len(loud) else len(mix)]
    peak = np.max(np.abs(mix)) or 1.0
    mix = mix / peak * 0.89 * recipe.get("volume", 0.9)
    return (np.clip(mix, -1, 1) * 32767).astype("<i2").tobytes()


def write_wav(path, pcm):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with wave.open(path, "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(RATE)
        w.writeframes(pcm)


def read_wav(path):
    """The PCM of a WAV the client can play (22,050 Hz mono 16-bit), or raises ValueError saying what's wrong."""
    with wave.open(path, "rb") as w:
        if (w.getnchannels(), w.getsampwidth(), w.getframerate()) != (1, 2, RATE):
            raise ValueError(f"{w.getframerate()} Hz, {w.getnchannels()} channel(s), {8 * w.getsampwidth()}-bit "
                             f"(must be 22050 Hz mono 16-bit)")
        return w.readframes(w.getnframes())


# ------------------------------------------------------------------ presets

def _v(rng, x, spread=0.15):
    return x * (1 + rng.uniform(-spread, spread))


PRESETS = {
    "footstep": lambda r: {"layers": [
        {"wave": "noise", "length": 0.16, "attack": 0.003, "decay": 0.04, "lowpass": _v(r, 900), "lowpass_end": 300},
        {"wave": "sine", "length": 0.1, "freq": _v(r, 90), "freq_end": 55, "decay": 0.03, "volume": 0.6}],
        "volume": 0.55},
    "hoofstep": lambda r: {"layers": [
        {"wave": "noise", "length": 0.2, "attack": 0.002, "decay": 0.05, "lowpass": _v(r, 1400), "lowpass_end": 400},
        {"wave": "sine", "length": 0.14, "freq": _v(r, 150), "freq_end": 70, "decay": 0.04, "volume": 0.8},
        {"wave": "noise", "length": 0.08, "delay": 0.07, "decay": 0.02, "lowpass": 2200, "volume": 0.4}],
        "volume": 0.6},
    "click": lambda r: {"layers": [
        {"wave": "square", "length": 0.04, "freq": _v(r, 1800), "freq_end": 900, "attack": 0.001, "decay": 0.01},
        {"wave": "noise", "length": 0.02, "decay": 0.005, "highpass": 2000, "volume": 0.5}], "volume": 0.5},
    "page": lambda r: {"layers": [
        {"wave": "noise", "length": 0.4, "attack": 0.08, "decay": 0.12, "lowpass": _v(r, 5000), "lowpass_end": 2500,
         "highpass": 900}], "volume": 0.5},
    "swing": lambda r: {"layers": [
        {"wave": "noise", "length": 0.35, "attack": 0.12, "decay": 0.08, "lowpass": _v(r, 700), "lowpass_end": 3000,
         "highpass": 300}], "volume": 0.7},
    "hit": lambda r: {"layers": [
        {"wave": "noise", "length": 0.25, "attack": 0.002, "decay": 0.06, "lowpass": _v(r, 2500), "lowpass_end": 600},
        {"wave": "sine", "length": 0.2, "freq": _v(r, 160), "freq_end": 60, "decay": 0.06, "volume": 0.9}],
        "volume": 0.85},
    "metal": lambda r: {"layers": [
        {"wave": "noise", "length": 0.05, "decay": 0.01, "highpass": 1500},
        {"wave": "sine", "length": 0.7, "freq": _v(r, 1250, 0.1), "decay": 0.18, "volume": 0.6},
        {"wave": "sine", "length": 0.6, "freq": _v(r, 2730, 0.1), "decay": 0.12, "volume": 0.35},
        {"wave": "sine", "length": 0.5, "freq": _v(r, 4120, 0.1), "decay": 0.08, "volume": 0.2}],
        "reverb": 0.15, "volume": 0.75},
    "coins": lambda r: {"layers": [
        {"wave": "sine", "length": 0.25, "freq": _v(r, 3200, 0.1), "decay": 0.06, "delay": d, "volume": 0.6}
        for d in (0.0, 0.05, 0.09, 0.15, 0.2)], "reverb": 0.1, "volume": 0.6},
    "magic": lambda r: {"layers": [
        {"wave": "triangle", "length": 0.9, "freq": _v(r, 300), "freq_end": _v(r, 1200), "attack": 0.1, "decay": 0.4,
         "vibrato": [7, 0.03]},
        {"wave": "sine", "length": 0.9, "freq": _v(r, 600), "freq_end": _v(r, 2400), "attack": 0.15, "decay": 0.35,
         "volume": 0.5},
        {"wave": "noise", "length": 0.8, "attack": 0.2, "decay": 0.3, "lowpass": 6000, "highpass": 3000,
         "volume": 0.3}], "reverb": 0.35, "volume": 0.8},
    "heal": lambda r: {"layers": [
        {"wave": "sine", "length": 1.2, "freq": f, "attack": 0.05 + i * 0.12, "decay": 0.5, "delay": i * 0.12,
         "volume": 0.6} for i, f in enumerate((523, 659, 784, 1047))], "reverb": 0.4, "volume": 0.7},
    "fizzle": lambda r: {"layers": [
        {"wave": "noise", "length": 0.6, "attack": 0.01, "decay": 0.2, "lowpass": 4000, "lowpass_end": 300},
        {"wave": "square", "length": 0.4, "freq": _v(r, 400), "freq_end": 80, "decay": 0.15, "volume": 0.3,
         "duty": 0.3}], "volume": 0.6},
    "explosion": lambda r: {"layers": [
        {"wave": "noise", "length": 2.0, "attack": 0.005, "decay": 0.5, "lowpass": _v(r, 3000), "lowpass_end": 150},
        {"wave": "sine", "length": 1.2, "freq": _v(r, 70), "freq_end": 30, "decay": 0.4, "volume": 0.9}],
        "reverb": 0.3, "volume": 0.95},
    "teleport": lambda r: {"layers": [
        {"wave": "sine", "length": 1.0, "freq": _v(r, 200), "freq_end": _v(r, 1600), "attack": 0.05, "decay": 0.4,
         "vibrato": [18, 0.06]},
        {"wave": "noise", "length": 1.0, "attack": 0.3, "decay": 0.3, "lowpass": 200, "lowpass_end": 8000,
         "volume": 0.4}], "reverb": 0.3, "volume": 0.75},
    "door": lambda r: {"layers": [
        {"wave": "saw", "length": 0.5, "freq": _v(r, 110), "freq_end": _v(r, 160), "attack": 0.05, "decay": 0.25,
         "lowpass": 900, "vibrato": [23, 0.08], "volume": 0.5},
        {"wave": "noise", "length": 0.2, "delay": 0.45, "decay": 0.05, "lowpass": 700, "volume": 0.9},
        {"wave": "sine", "length": 0.2, "delay": 0.45, "freq": 80, "freq_end": 50, "decay": 0.06}],
        "reverb": 0.15, "volume": 0.7},
    "pour": lambda r: {"layers": [
        {"wave": "noise", "length": 1.6, "attack": 0.2, "decay": 0.8, "lowpass": 1800, "highpass": 400,
         "vibrato": [11, 0.3]},
        {"wave": "sine", "length": 1.6, "freq": _v(r, 500), "freq_end": 900, "attack": 0.3, "decay": 0.8,
         "vibrato": [13, 0.15], "volume": 0.25}], "volume": 0.55},
    "growl": lambda r: {"layers": [
        {"wave": "saw", "length": 0.9, "freq": _v(r, 85), "freq_end": _v(r, 60), "attack": 0.08, "decay": 0.4,
         "lowpass": 700, "vibrato": [31, 0.12]},
        {"wave": "noise", "length": 0.9, "attack": 0.08, "decay": 0.4, "lowpass": 500, "volume": 0.5}],
        "volume": 0.8},
    "drink": lambda r: {"layers": [
        {"wave": "sine", "length": 0.25, "freq": _v(r, 180), "freq_end": _v(r, 320), "attack": 0.02, "decay": 0.08,
         "delay": d, "lowpass": 900} for d in (0.0, 0.38, 0.74)] + [
        {"wave": "noise", "length": 0.2, "delay": d + 0.02, "decay": 0.05, "lowpass": 700, "volume": 0.4}
        for d in (0.0, 0.38, 0.74)], "volume": 0.6},
    "splash": lambda r: {"layers": [
        {"wave": "noise", "length": 0.9, "attack": 0.004, "decay": 0.25, "lowpass": _v(r, 3500), "lowpass_end": 500}] + [
        {"wave": "sine", "length": 0.08, "freq": _v(r, 500, 0.4), "freq_end": _v(r, 1300, 0.3), "decay": 0.03,
         "delay": 0.15 + 0.6 * r.random(), "volume": 0.35} for _ in range(6)], "reverb": 0.1, "volume": 0.75},
    "glass": lambda r: {"layers": [
        {"wave": "noise", "length": 0.4, "attack": 0.001, "decay": 0.08, "highpass": 2500}] + [
        {"wave": "sine", "length": 0.5, "freq": _v(r, f, 0.15), "decay": 0.1 + 0.1 * r.random(),
         "delay": 0.25 * r.random(), "volume": 0.4} for f in (2900, 3700, 4600, 5300, 6100)] + [
        {"wave": "crackle", "length": 0.7, "density": 0.01, "decay": 0.25, "highpass": 2000, "delay": 0.05,
         "volume": 0.6}], "reverb": 0.1, "volume": 0.7},
    "hiss": lambda r: {"layers": [
        {"wave": "noise", "length": _v(r, 1.0), "attack": 0.08, "decay": 0.4, "highpass": _v(r, 2500),
         "lowpass": 9000}], "volume": 0.55},
    "fire": lambda r: {"layers": [
        {"wave": "noise", "length": 2.5, "attack": 0.3, "decay": 1.2, "lowpass": _v(r, 900)},
        {"wave": "crackle", "length": 2.5, "density": 0.004, "attack": 0.2, "decay": 1.2, "highpass": 800,
         "volume": 0.8}], "volume": 0.6},
    "flame": lambda r: {"layers": [
        {"wave": "noise", "length": _v(r, 0.8), "attack": 0.03, "decay": 0.25, "lowpass": 300, "lowpass_end": _v(r, 4000)},
        {"wave": "sine", "length": 0.6, "freq": _v(r, 120), "freq_end": 60, "attack": 0.03, "decay": 0.2,
         "volume": 0.6},
        {"wave": "crackle", "length": 0.8, "density": 0.01, "decay": 0.3, "highpass": 1000, "volume": 0.5}],
        "reverb": 0.15, "volume": 0.8},
    "bow": lambda r: {"layers": [
        {"wave": "triangle", "length": 0.35, "freq": _v(r, 240), "freq_end": _v(r, 200), "attack": 0.002,
         "decay": 0.09, "vibrato": [9, 0.04]},
        {"wave": "noise", "length": 0.25, "attack": 0.04, "decay": 0.06, "lowpass": 1200, "lowpass_end": 4000,
         "highpass": 500, "delay": 0.03, "volume": 0.6}], "volume": 0.7},
    "dart": lambda r: {"layers": [
        {"wave": "noise", "length": _v(r, 0.2), "attack": 0.05, "decay": 0.04, "lowpass": 2000, "lowpass_end": 6000,
         "highpass": 1200}], "volume": 0.6},
    "snip": lambda r: {"layers": [
        {"wave": "noise", "length": 0.05, "decay": 0.01, "highpass": 3000, "delay": d} for d in (0.0, 0.2, 0.4)] + [
        {"wave": "sine", "length": 0.1, "freq": _v(r, 4200, 0.1), "decay": 0.02, "delay": d, "volume": 0.5}
        for d in (0.0, 0.2, 0.4)], "volume": 0.55},
    "clank": lambda r: {"layers": [
        {"wave": "noise", "length": 0.12, "decay": 0.025, "lowpass": _v(r, 2500)},
        {"wave": "sine", "length": 0.25, "freq": _v(r, 700, 0.3), "decay": 0.05, "volume": 0.6},
        {"wave": "sine", "length": 0.2, "freq": _v(r, 1900, 0.3), "decay": 0.03, "volume": 0.3}], "volume": 0.6},
    "thunder": lambda r: {"layers": [
        {"wave": "crackle", "length": 0.4, "density": 0.08, "decay": 0.1, "highpass": 1500},
        {"wave": "noise", "length": 3.0, "attack": 0.05, "decay": 0.9, "lowpass": _v(r, 700), "lowpass_end": 90,
         "delay": 0.05},
        {"wave": "sine", "length": 2.0, "freq": _v(r, 55), "freq_end": 35, "attack": 0.1, "decay": 0.7,
         "delay": 0.05, "volume": 0.8}], "reverb": 0.4, "volume": 0.95},
    "unsheath": lambda r: {"layers": [
        {"wave": "noise", "length": 0.5, "attack": 0.25, "decay": 0.1, "highpass": 2500, "lowpass": 3000,
         "lowpass_end": 9000},
        {"wave": "sine", "length": 0.4, "freq": _v(r, 3100, 0.1), "attack": 0.3, "decay": 0.15, "volume": 0.3}],
        "volume": 0.6},
    "rustle": lambda r: {"layers": [
        {"wave": "crackle", "length": _v(r, 0.6), "density": 0.06, "attack": 0.1, "decay": 0.2, "lowpass": 3500,
         "highpass": 600},
        {"wave": "noise", "length": 0.5, "attack": 0.1, "decay": 0.15, "lowpass": 2000, "highpass": 700,
         "volume": 0.3}], "volume": 0.5},
    "dark": lambda r: {"layers": [
        {"wave": "saw", "length": 1.6, "freq": _v(r, 110), "freq_end": _v(r, 55), "attack": 0.1, "decay": 0.6,
         "lowpass": 700, "vibrato": [5, 0.04]},
        {"wave": "saw", "length": 1.6, "freq": _v(r, 116), "freq_end": _v(r, 58), "attack": 0.1, "decay": 0.6,
         "lowpass": 600, "volume": 0.6},
        {"wave": "noise", "length": 1.4, "attack": 0.3, "decay": 0.4, "lowpass": 500, "volume": 0.5}],
        "reverb": 0.45, "volume": 0.8},
    "bless": lambda r: (lambda base: {"layers": [
        {"wave": "triangle", "length": 1.4, "freq": base * m, "attack": 0.04, "decay": 0.5, "delay": i * 0.09,
         "volume": 0.55, "vibrato": [6, 0.01]} for i, m in enumerate((1, 1.25, 1.5, 2))] + [
        {"wave": "noise", "length": 1.2, "attack": 0.3, "decay": 0.4, "highpass": 5000, "volume": 0.2}],
        "reverb": 0.4, "volume": 0.7})(_v(r, 330, 0.3)),
    "energy": lambda r: {"layers": [
        {"wave": "square", "length": 1.3, "freq": _v(r, 62), "attack": 0.05, "decay": 0.5, "lowpass": 1500,
         "vibrato": [9, 0.1], "duty": 0.3},
        {"wave": "crackle", "length": 1.3, "density": 0.02, "attack": 0.05, "decay": 0.5, "highpass": 3000,
         "volume": 0.6},
        {"wave": "sine", "length": 1.3, "freq": _v(r, 900), "freq_end": _v(r, 450), "attack": 0.05, "decay": 0.5,
         "volume": 0.3}], "reverb": 0.25, "volume": 0.7},
    "bubble": lambda r: {"layers": [
        {"wave": "sine", "length": 0.12, "freq": _v(r, 350, 0.4), "freq_end": _v(r, 900, 0.3), "attack": 0.01,
         "decay": 0.04, "delay": 1.2 * r.random(), "volume": 0.4 + 0.4 * r.random()} for _ in range(12)] + [
        {"wave": "noise", "length": 1.4, "attack": 0.1, "decay": 0.5, "lowpass": 600, "volume": 0.3}],
        "volume": 0.6},
    "squeak": lambda r: {"layers": [
        {"wave": "sine", "length": 0.25, "freq": _v(r, 2200), "freq_end": _v(r, 3200), "attack": 0.01, "decay": 0.08,
         "vibrato": [40, 0.05]}], "volume": 0.6},
}


# ------------------------------------------------------------------ files

def sources():
    """{id: ('wav'|'json', path)}; a WAV wins over a recipe."""
    out = {}
    for folder, kind in ((RECIPES, "json"), (SOUNDS, "wav")):
        if os.path.isdir(folder):
            for f in sorted(os.listdir(folder)):
                m = NAME.match(f)
                if m and m.group(2) == kind:
                    out[int(m.group(1), 16)] = (kind, os.path.join(folder, f))
    return out


def pcm_for(sid, kind, path):
    if kind == "wav":
        return read_wav(path)
    recipe = json.load(open(path, encoding="utf-8"))
    return render(recipe, seed=recipe.get("seed", sid))


def pack_entries():
    """(id, entry bytes) for the ShardPack sound file: 40-byte name, then the 16-bit samples."""
    for sid, (kind, path) in sorted(sources().items()):
        try:
            pcm = pcm_for(sid, kind, path)
        except Exception as e:  # a broken file is reported by `check`; leave it out of the pack
            print(f"  sound 0x{sid:04X} skipped: {e}", file=sys.stderr)
            continue
        name = f"0x{sid:04X}.wav".encode("ascii").ljust(40, b"\0")
        yield sid, name + pcm


def cmd_make(preset, sid, seed):
    if preset not in PRESETS:
        sys.exit(f"Unknown preset {preset}; see `python soundforge.py presets`.")
    rng = random.Random(seed)
    recipe = PRESETS[preset](rng)
    recipe["preset"], recipe["seed"] = preset, seed
    os.makedirs(RECIPES, exist_ok=True)
    path = os.path.join(RECIPES, f"0x{sid:04X}.json")
    json.dump(recipe, open(path, "w", encoding="utf-8"), indent=1)
    write_wav(os.path.join(OUT, f"0x{sid:04X}.wav"), render(recipe, seed))
    print(f"{path} (listen: out/0x{sid:04X}.wav)")


def cmd_render(ids):
    src = sources()
    for sid in ids or sorted(src):
        kind, path = src[sid]
        write_wav(os.path.join(OUT, f"0x{sid:04X}.wav"), pcm_for(sid, kind, path))
    print(f"rendered {len(ids or src)} sound(s) into {OUT}")


FIRST = [0x012B, 0x0129, 0x0051, 0x0238, 0x023B, 0x01F2, 0x01E1, 0x0307, 0x0028, 0x0241]


def cmd_listen():
    """out/listen.html: every sound with a player, what it's for and its recipe, the ones to judge first on top."""
    import html
    cmd_render([])
    listing = {r["id"]: r for r in json.load(open(os.path.join(HERE, "sound-list.json"), encoding="utf-8"))["sounds"]}
    src = sources()
    order = [s for s in FIRST if s in src] + sorted(s for s in src if s not in FIRST)
    rows = []
    for sid in order:
        r = listing.get(sid, {})
        kind, path = src[sid]
        made = json.load(open(path, encoding="utf-8")).get("preset", "") if kind == "json" else "WAV"
        star = " ★" if sid in FIRST else ""
        rows.append(f"<tr><td><b>0x{sid:04X}</b>{star}</td><td>{html.escape(r.get('what', ''))}</td>"
                    f"<td>{r.get('round', '')}</td><td>{made}</td>"
                    f"<td><audio controls preload='none' src='0x{sid:04X}.wav'></audio></td></tr>")
    page = ("<!doctype html><meta charset='utf-8'><title>Shard sounds</title><style>body{font:14px system-ui;"
            "background:#15120d;color:#e8dcc6;margin:24px}td{padding:4px 10px;border-bottom:1px solid #3a3126}"
            "b{color:#f0d38a}</style><h1>Shard sounds</h1><p>★ = listen to these first. Round A everyday, "
            "B magic and skills, C creature voices, E the rest. Tell Claude what to change, by number.</p>"
            "<table>" + "".join(rows) + "</table>")
    open(os.path.join(OUT, "listen.html"), "w", encoding="utf-8").write(page)
    print(os.path.join(OUT, "listen.html"))


def cmd_check():
    listing = json.load(open(os.path.join(HERE, "sound-list.json"), encoding="utf-8"))
    rounds = {r["id"]: r["round"] for r in listing["sounds"]}
    problems = 0
    src = sources()
    for sid, (kind, path) in sorted(src.items()):
        try:
            pcm = pcm_for(sid, kind, path)
            secs = len(pcm) / 2 / RATE
            if secs > 10:
                print(f"0x{sid:04X}: {secs:.1f} s is long for a sound effect (music goes elsewhere)")
                problems += 1
            if sid not in rounds:
                print(f"0x{sid:04X}: not on the sound list (fine for a brand-new sound the shard plays)")
        except Exception as e:
            print(f"0x{sid:04X}: {e}")
            problems += 1
    if os.path.isdir(SOUNDS) and any(f.endswith(".wav") for f in os.listdir(SOUNDS)):
        credits = os.path.join(HERE, "CREDITS.md")
        text = open(credits, encoding="utf-8").read() if os.path.exists(credits) else ""
        for f in os.listdir(SOUNDS):
            if f.endswith(".wav") and f[:-4] not in text:
                print(f"{f}: not in CREDITS.md (every WAV needs its source and licence)")
                problems += 1
    for rnd in "ABCE":
        ids = [s for s, r in rounds.items() if r == rnd]
        done = sum(1 for s in ids if s in src)
        print(f"Round {rnd}: {done}/{len(ids)}")
    print("ok" if not problems else f"{problems} problem(s)")


if __name__ == "__main__":
    ap = argparse.ArgumentParser()
    sub = ap.add_subparsers(dest="cmd", required=True)
    m = sub.add_parser("make")
    m.add_argument("preset")
    m.add_argument("id")
    m.add_argument("--seed", type=int, default=1)
    r = sub.add_parser("render")
    r.add_argument("ids", nargs="*")
    sub.add_parser("check")
    sub.add_parser("presets")
    sub.add_parser("listen")
    a = ap.parse_args()
    if a.cmd == "make":
        cmd_make(a.preset, int(a.id, 16), a.seed)
    elif a.cmd == "render":
        cmd_render([int(i, 16) for i in a.ids])
    elif a.cmd == "check":
        cmd_check()
    elif a.cmd == "listen":
        cmd_listen()
    else:
        print("\n".join(sorted(PRESETS)))
