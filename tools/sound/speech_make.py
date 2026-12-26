"""Speaks the lines of lines.tsv (made by speech_collect.py) and writes one wav file for each: <key>.wav, 24000 Hz, mono.

    python -I speech_make.py lines.tsv out_folder --model model.onnx --voices voices.bin [--part 1/4] [--only malik,luma] [--most 20]
    python -I speech_make.py lines.tsv out_folder --fake --most 20      a tone of the right length instead of a voice
    python -I speech_make.py lines.tsv --check                          checks the table of voices, speaks nothing

What is there already is skipped, so a stopped run goes on where it was; after a change in speech_voices.json make that voice
once more with --only malik --again (speech_ogg.py takes every wav that is newer than its ogg). Several processes at once: --part 1/4, 2/4, 3/4, 4/4.
Only "Program.speak" calls the voice program; everything after it (silence, way, loudness) is done here with numpy.
"""
import argparse
import json
import os
import re
import sys
import time
import wave

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import speech_lines

RATE = 24000
GOAL = -18.0       # loudness of a finished line, K weighted, in LUFS
PEAK = 0.84        # no sample is louder than this (-1.5 dB)
LONGEST = 300      # letters the voice program gets at once
GRADED = ("af_heart af_bella af_nicole bf_emma af_aoede af_kore af_sarah bf_isabella af_alloy af_nova "
          "am_fenrir am_michael am_puck bm_george bm_fable bm_lewis am_echo am_eric am_liam am_onyx bm_daniel").split()


# ---------------------------------------------------------------- the voice program

class Program:
    """The real voice: a Python package, a model file and a file of voices, all on this computer (Credits name them)."""

    def __init__(self, model, voices, threads=0):
        from kokoro_onnx import Kokoro
        self.styles = {}
        if threads < 1: self.k = Kokoro(model, voices)
        else:
            # Several parts at once: each keeps to its own few threads, so they do not wait for each other.
            import onnxruntime
            o = onnxruntime.SessionOptions(); o.intra_op_num_threads, o.inter_op_num_threads = threads, 1
            self.k = Kokoro.from_session(onnxruntime.InferenceSession(model, o, providers=["CPUExecutionProvider"]), voices)

    def style(self, blend):
        name = json.dumps(blend, sort_keys=True)
        if name not in self.styles:
            total = float(sum(blend.values()))
            self.styles[name] = sum(np.asarray(self.k.get_voice_style(v), dtype=np.float32) * (w / total) for v, w in blend.items()).astype(np.float32)
        return self.styles[name]

    def speak(self, text, voice, speed):
        samples, rate = self.k.create(text, voice=self.style(voice["blend"]), speed=speed, lang=voice["lang"])
        samples = np.asarray(samples, dtype=np.float64).reshape(-1)
        return samples if rate == RATE else resample(samples, rate / RATE)


class Fake:
    """A hum with the rhythm and the length of the line, with silence around it and a random loudness, so all later steps have work."""

    def style(self, blend): return None

    def speak(self, text, voice, speed):
        r = np.random.default_rng(speech_lines.number("fake", text) & 0xFFFFFFFF)
        base = 110.0 if any(v[1] == "m" for v in voice["blend"]) else 200.0
        parts = [np.zeros(int(RATE * r.uniform(0.05, 0.4)))]
        for word in re.findall(r"[A-Za-z0-9']+|[.,!?;:]", text):
            if not word[0].isalnum(): parts.append(np.zeros(int(RATE * 0.16))); continue
            n = int(RATE * max(1, len(word)) / (speech_lines.LETTERS * speed))
            t = np.arange(n) / RATE
            f = base * r.uniform(0.92, 1.1)
            tone = sum(np.sin(2 * np.pi * f * h * t) / h for h in range(1, 9))
            parts.append(tone * np.sin(np.pi * np.arange(n) / n) ** 0.5 * 0.2)
        parts.append(np.zeros(int(RATE * r.uniform(0.1, 0.6))))
        return np.concatenate(parts) * r.uniform(0.2, 1.5) + r.normal(0, 1e-4, sum(len(p) for p in parts))


# ---------------------------------------------------------------- the words

class Speller:
    """What the voice program gets to read: no colour marks, no shouting in capitals, names spelled the way they sound."""

    def __init__(self, table):
        names = sorted(table, key=len, reverse=True)
        self.table, self.find = table, re.compile(r"\b(" + "|".join(re.escape(n) for n in names) + r")(?=\b|'s)") if names else None

    def __call__(self, text):
        text = re.sub(r"<[^>]*>", "", text)
        text = re.sub(r"\b[A-Z]{2,}\b", lambda m: m.group(0) if m.group(0) in ("DJ", "OK", "TV") else m.group(0).lower(), text) if re.search(r"[A-Z]{3,}", text) else text
        text = re.sub(r"(\d) ?m\b", r"\1 meters", text).replace("&", " and ").replace("*", "").replace('"', "")
        text = re.sub(r"(^|[.!?] +)([a-z])", lambda m: m.group(1) + m.group(2).upper(), text)
        if self.find: text = self.find.sub(lambda m: self.table[m.group(1)], text)
        return re.sub(r"\s+", " ", text).strip()


def pieces(text):
    """A long speech in parts that end with a sentence."""
    if len(text) <= LONGEST: return [text]
    out, cur = [], ""
    for s in re.findall(r"[^.!?]+[.!?]*\s*", text):
        if cur and len(cur) + len(s) > LONGEST: out.append(cur.strip()); cur = ""
        cur += s
    return out + [cur.strip()] if cur.strip() else out


# ---------------------------------------------------------------- the sound

def resample(x, step):
    """Reads x with a step between samples (above 1: shorter and higher). Band limited: 4 times finer first, then between the points."""
    if abs(step - 1.0) < 1e-6 or len(x) < 8: return x
    n = len(x)
    pad = np.concatenate([x, np.zeros(256)])
    s = np.fft.rfft(pad)
    if step > 1.0: s[int(len(s) / step):] = 0
    fine = np.fft.irfft(s, len(pad) * 4) * 4
    return np.interp(np.arange(int(n / step)) * step * 4, np.arange(len(fine)), fine)


def band(x, low, high, soft=0.25):
    """Keeps the sound between two frequencies, with soft edges (a part of an octave each)."""
    n = len(x) + 2048
    f = np.maximum(np.fft.rfftfreq(n, 1.0 / RATE), 1e-3)
    o = np.log2(f)
    g = np.clip((o - np.log2(low)) / soft + 0.5, 0, 1) * np.clip((np.log2(high) - o) / soft + 0.5, 0, 1)
    return np.fft.irfft(np.fft.rfft(x, n) * g, n)[:len(x)]


def trim(x, before=0.03, after=0.10):
    """Cuts the silence at both ends (45 dB under the loudest hundredth of a second) and fades the edges."""
    step = RATE // 100
    n = len(x) // step
    if n < 3: return x
    e = np.sqrt((x[:n * step].reshape(n, step) ** 2).mean(axis=1))
    loud = np.nonzero(e > max(e.max() * 10 ** (-45 / 20), 1e-6))[0]
    if len(loud) == 0: return x
    y = x[max(0, loud[0] * step - int(before * RATE)):min(len(x), (loud[-1] + 1) * step + int(after * RATE))].copy()
    a, b = min(len(y), int(0.008 * RATE)), min(len(y), int(0.04 * RATE))
    y[:a] *= np.linspace(0, 1, a); y[-b:] *= np.linspace(1, 0, b)
    return y


def weighting():
    """The K curve of ITU-R BS.1770 as power for each frequency (its two filters at 48 kHz, read as a curve)."""
    def curve(b, a, f):
        z = np.exp(-2j * np.pi * f / 48000.0)
        return np.abs((b[0] + b[1] * z + b[2] * z * z) / (1 + a[0] * z + a[1] * z * z)) ** 2
    def of(f):
        return (curve((1.53512485958697, -2.69169618940638, 1.19839281085285), (-1.69065929318241, 0.73248077421585), f)
                * curve((1.0, -2.0, 1.0), (-1.99004745483398, 0.99007225036621), f))
    return of


K = weighting()


def loudness(x):
    """K weighted loudness with the gates of BS.1770 (blocks of 0.4 s; a shorter line is one block)."""
    n = len(x)
    if n < 16: return -99.0
    y = np.fft.irfft(np.fft.rfft(x) * np.sqrt(K(np.fft.rfftfreq(n, 1.0 / RATE))), n)
    size, hop = int(0.4 * RATE), int(0.1 * RATE)
    p = np.array([(y[i:i + size] ** 2).mean() for i in range(0, max(1, n - size + 1), hop)])
    level = lambda q: -0.691 + 10 * np.log10(max(q, 1e-12))
    kept = p[p > 10 ** ((-70 + 0.691) / 10)]
    if len(kept) == 0: return level(p.mean())
    kept = kept[kept > kept.mean() * 0.1]
    return level(kept.mean())


def limit(x):
    """Pulls single loud spots down softly: 2 ms ahead, 60 ms back."""
    need = np.maximum(1.0, np.abs(x) / PEAK)
    if need.max() <= 1.0: return x
    step = RATE // 500
    n = len(x) // step + 1
    m = np.pad(need, (0, n * step - len(x)), constant_values=1.0).reshape(n, step).max(axis=1)
    m = np.maximum(m, np.maximum(np.append(m[1:], 1.0), np.insert(m[:-1], 0, 1.0)))
    back = np.exp(-0.002 / 0.06)
    for i in range(1, n): m[i] = max(m[i], 1 + (m[i - 1] - 1) * back)
    return np.clip(x / np.interp(np.arange(len(x)), np.arange(n) * step + step / 2, m), -PEAK, PEAK)


def even(x):
    """The same loudness for every line. The limiter takes a little away, so it is done until it fits."""
    for _ in range(4):
        d = GOAL - loudness(x)
        if abs(d) < 0.15 and np.abs(x).max() <= PEAK + 1e-6: break
        x = limit(x * 10 ** (d / 20))
    return x


def click(r, loud, low, high):
    n = int(0.03 * RATE)
    return band(r.normal(0, 1, n) * np.exp(-np.arange(n) / (0.004 * RATE)), low, high) * loud


def way(x, kind, seed):
    """How a voice reaches the ear. Plain voices stay as they are."""
    r = np.random.default_rng(seed & 0xFFFFFFFF)
    if kind == "plain": return x
    x = x / max(1e-6, np.sqrt((x ** 2).mean())) * 0.1
    # The narrow tone of a machine, with a third of the living voice left in it: measured with a speech recognizer on
    # 2026-12-26, a radio without it is understood 5 words of 100, with it 81, and the bare voice 79.
    narrow = lambda low, high, push: np.tanh(band(x, low, high) * push) / push + x * 0.35
    if kind == "radio":
        gap = int(0.05 * RATE)
        y = np.concatenate([np.zeros(gap), narrow(300, 3800, 2.0), np.zeros(gap)])
        y += band(r.normal(0, 1, len(y)), 600, 3400) * 0.0015
        for at in (0, len(y) - int(0.03 * RATE)): y[at:at + int(0.03 * RATE)] += click(r, 0.04, 700, 3800)
        return y
    if kind == "phone":
        y = narrow(300, 3800, 2.0)
        y += band(r.normal(0, 1, len(y)), 300, 3400) * 0.001
        y[:int(0.03 * RATE)] += click(r, 0.02, 500, 3000)
        return y
    if kind == "record":
        t = np.arange(len(x)) / RATE
        # An old machine does not turn evenly: the tone swims by a few thousandths.
        at = np.arange(len(x)) + (np.sin(2 * np.pi * 0.7 * t) * 0.0009 + np.sin(2 * np.pi * 5.1 * t) * 0.00006) * RATE
        x = np.interp(at, np.arange(len(x)), x)
        y = narrow(260, 4200, 2.2)
        y += band(r.normal(0, 1, len(y)), 500, 5000) * 0.002
        for i in r.integers(0, max(1, len(y) - 800), max(1, len(y) // (RATE // 2))): y[i:i + 720] += click(r, r.uniform(0.006, 0.02), 900, 6000)[:720]
        return y
    if kind == "eerie":
        # A quiet second voice, lower and a little late, and a soft echo that gets darker: every word stays clear.
        low = resample(x, 2 ** (-4.0 / 12))
        low = resample_to(low, len(x))
        out = np.zeros(len(x) + int(0.75 * RATE))
        out[:len(x)] += x
        d = int(0.021 * RATE)
        out[d:d + len(x)] += low * 0.16
        dry, tail = out.copy(), out
        for n, g, top in ((0.17, 0.12, 3200), (0.31, 0.075, 2300), (0.52, 0.045, 1500)):
            k = int(n * RATE)
            tail[k:] += band(dry, 180, top)[:len(out) - k] * g
        return tail
    raise ValueError("unknown way: " + kind)


def resample_to(x, n):
    """Gives a stretched voice its old length back, in short overlapping windows, so the pitch stays."""
    size, hop = 1024, 256
    if len(x) < size * 2: return np.interp(np.linspace(0, len(x) - 1, n), np.arange(len(x)), x)
    w = np.hanning(size)
    out, sum_ = np.zeros(n + size), np.full(n + size, 1e-3)
    last = None
    for at in range(0, n, hop):
        want = int(at * (len(x) - size) / max(1, n))
        if last is not None:
            # The window that fits the end of the one before best (within 8 ms).
            ref = x[min(last + hop, len(x) - size):][:256]
            a = max(0, want - 192)
            zone = x[a:min(len(x) - size + 256, want + 192 + 256)]
            if len(zone) > 256 and len(ref) == 256: want = min(a + int(np.argmax(np.correlate(zone, ref, "valid"))), len(x) - size)
        out[at:at + size] += x[want:want + size] * w; sum_[at:at + size] += w
        last = want
    return (out / sum_)[:n]


# ---------------------------------------------------------------- one line

def make(engine, spell, voice, row):
    pitch = 2 ** (voice["pitch"] / 12.0)
    parts = []
    for p in pieces(spell(row["screen"])):
        # A higher voice is the same speech played faster: it is spoken that much slower before, so the pace stays.
        parts += [trim(resample(engine.speak(p, voice, voice["speed"] / pitch), pitch)), np.zeros(int(0.12 * RATE))]
    x = np.concatenate(parts[:-1])
    if len(x) < RATE // 20 or np.abs(x).max() < 1e-4: raise ValueError("the voice program said nothing")
    return even(way(x, row["way"], speech_lines.number(row["voice"], row["text"])))


def write(path, x):
    with wave.open(path + ".part", "wb") as w:
        w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE)
        w.writeframes((np.clip(x, -1, 1) * 32767).round().astype("<i2").tobytes())
    os.replace(path + ".part", path)


def read(path):
    with open(path, encoding="utf-8") as f: rows = [l.rstrip("\n").split("\t") for l in f if l.strip()]
    rows = [dict(zip(rows[0], r)) for r in rows[1:]]
    for r in rows:
        if speech_lines.key(r["voice"], r["text"]) != r["key"]: raise SystemExit("wrong key in %s: %s" % (path, r))
    return rows


# ---------------------------------------------------------------- the table of voices

def apart(a, b):
    """How different two voices are: blend, pitch and speed together (0 is the same)."""
    ta, tb = float(sum(a["blend"].values())), float(sum(b["blend"].values()))
    mix = sum(abs(a["blend"].get(v, 0) / ta - b["blend"].get(v, 0) / tb) for v in set(a["blend"]) | set(b["blend"])) / 2
    return mix + abs(a["pitch"] - b["pitch"]) / 3 + abs(a["speed"] - b["speed"]) * 3


def check(table, rows, talks):
    bad = []
    for i, v in table["voices"].items():
        for b in v["blend"]:
            if b not in GRADED: bad.append("%s: %s is not in the list of good voices" % (i, b))
        if not 0.88 <= v["speed"] <= 1.1 or not -3 <= v["pitch"] <= 2 or v["lang"] not in ("en-us", "en-gb"): bad.append("%s: speed, pitch or language" % i)
    bad += ["no voice for " + i for i in sorted({r["voice"] for r in rows} - set(table["voices"]))]
    ids, near = list(table["voices"]), []
    for i, a in enumerate(ids):
        for b in ids[i + 1:]:
            d = apart(table["voices"][a], table["voices"][b])
            together = (a, b) in talks or (b, a) in talks
            if d < (0.75 if together else 0.3): bad.append("%s and %s sound alike (%.2f%s)" % (a, b, d, ", and they talk to each other" if together else ""))
            if together: near.append((d, a, b))
    print("%d voices, %d pairs talk to each other, the closest: %s" % (len(ids), len(near), ", ".join("%s and %s %.2f" % (a, b, d) for d, a, b in sorted(near)[:4])))
    for b in bad: print("BAD", b)
    return not bad


def main():
    p = argparse.ArgumentParser()
    p.add_argument("lines"); p.add_argument("out", nargs="?")
    p.add_argument("--model"); p.add_argument("--voices"); p.add_argument("--part", default="1/1"); p.add_argument("--only"); p.add_argument("--ways"); p.add_argument("--most", type=int, default=0); p.add_argument("--threads", type=int, default=0)
    p.add_argument("--fake", action="store_true"); p.add_argument("--check", action="store_true"); p.add_argument("--again", action="store_true"); p.add_argument("--table", default=os.path.join(HERE, "speech_voices.json"))
    a = p.parse_args()
    with open(a.table, encoding="utf-8") as f: table = json.load(f)
    rows = read(a.lines)
    pairs = os.path.splitext(a.lines)[0] + "_talks.txt"
    talks = {tuple(l.split()) for l in open(pairs, encoding="utf-8")} if os.path.exists(pairs) else set()
    good = check(table, rows, talks)
    if a.check: sys.exit(0 if good else 1)
    if not good or not a.out: raise SystemExit("first the table of voices" if not good else "where to?")
    if a.only: rows = [r for r in rows if r["voice"] in a.only.split(",")]
    if a.ways: rows = [r for r in rows if r["way"] in a.ways.split(",")]
    if a.most and a.most < len(rows): rows = [rows[int(i * len(rows) / a.most)] for i in range(a.most)]
    i, n = (int(x) for x in a.part.split("/"))
    rows = rows[i - 1::n]
    os.makedirs(a.out, exist_ok=True)
    # Tones and voices never share a folder: what is there is skipped, and a tone would stay in the game.
    mark = os.path.join(a.out, "FAKE.txt")
    if a.fake: open(mark, "w").write("These files are tones made by speech_make.py --fake, not voices.\n")
    elif os.path.exists(mark): raise SystemExit("this folder holds the tones of a --fake run: take another one")
    if not a.again: rows = [r for r in rows if not os.path.exists(os.path.join(a.out, r["key"] + ".wav"))]
    engine = Fake() if a.fake else Program(a.model, a.voices, a.threads)
    spell, start, sound, failed = Speller(table["say"]), time.time(), 0.0, []
    for k, r in enumerate(rows):
        try:
            x = make(engine, spell, table["voices"][r["voice"]], r)
            write(os.path.join(a.out, r["key"] + ".wav"), x)
            sound += len(x) / RATE
        except Exception as e:
            failed.append(r["key"]); print("FAILED", r["key"], r["voice"], r["text"][:60], type(e).__name__, e, flush=True)
        if (k + 1) % 25 == 0: print("%d of %d, %.0f s of speech in %.0f s" % (k + 1, len(rows), sound, time.time() - start), flush=True)
    print("done: %d lines, %.1f s of speech, %.1f s of work, %d failed" % (len(rows) - len(failed), sound, time.time() - start, len(failed)))
    sys.exit(1 if failed else 0)


if __name__ == "__main__": main()
