"""Builds the effects of the game out of recordings, by the wishes in names.tsv ("heavy punch 1.0 | cloth rustle 0.15").

    python -I sound_mix.py names.tsv clips_pick.tsv clips_folder out_folder [--only start] [--part 1/4]

For each wished layer the kind of recording comes from sound_sources.py. One event is cut out of the recording (one step, one
hit), another one for each take, small and big things are played faster or slower, far and dull ones lose their highs, loops are
joined without a seam. The mix ends as loud as the sound it replaces (rms_db of names.tsv), so the balance of the game stays.
The clips are data: run with python -I. Needs numpy."""
import collections
import csv
import os
import re
import sys
import wave

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sound_sources import layers_of, source_of

RATE = 44100
STEPS = re.compile(r'^(.*?)_(\d+)$')


def load(path):
    """A wav file as one channel of numbers from -1 to 1 at 44100 samples a second."""
    with wave.open(path, 'rb') as w: ch, width, rate, n = w.getnchannels(), w.getsampwidth(), w.getframerate(), w.getnframes(); raw = w.readframes(n)
    if width == 2: x = np.frombuffer(raw, '<i2').astype(np.float32) / 32768.0
    elif width == 3: b = np.frombuffer(raw, np.uint8).reshape(-1, 3).astype(np.int32); x = (((b[:, 0] << 8) | (b[:, 1] << 16) | (b[:, 2] << 24)) >> 8).astype(np.float32) / 8388608.0
    elif width == 4: x = np.frombuffer(raw, '<i4').astype(np.float32) / 2147483648.0
    else: x = (np.frombuffer(raw, np.uint8).astype(np.float32) - 128.0) / 128.0
    if ch > 1: x = x[:len(x) // ch * ch].reshape(-1, ch).mean(axis=1)
    if rate != RATE: x = np.interp(np.arange(0, len(x) - 1, rate / RATE), np.arange(len(x)), x).astype(np.float32)
    x = np.nan_to_num(x) - (float(np.mean(x)) if len(x) else 0.0)
    return x


def loud(x, hop=441):
    """The loudness of every hundredth of a second."""
    n = max(1, len(x) // hop)
    x = np.pad(x, (0, max(0, n * hop - len(x))))[:n * hop].reshape(n, hop)
    return np.sqrt(np.mean(x * x, axis=1) + 1e-12)


def events(x):
    """Where single hits stand in a recording: (start, end) in samples, in their order. The whole of it when there is only one."""
    e = loud(x); top = float(e.max()); hop = 441
    if top < 1e-5: return []
    out, i, n = [], 0, len(e)
    while i < n:
        before = e[max(0, i - 6):i].min() if i else 0.0
        if e[i] > top * 0.12 and e[i] > before * 2.2:
            j = i + 1; peak = e[i]
            while j < n and not (e[j] < peak * 0.03 or (j - i > 14 and e[j] > top * 0.12 and e[j] > e[max(i, j - 6):j].min() * 2.5)): peak = max(peak, e[j]); j += 1
            out.append((max(0, i * hop - 220), min(len(x), j * hop), float(peak))); i = j
        else: i += 1
    if not out: return [(0, len(x))]
    best = sorted(sorted(out, key=lambda o: -o[2])[:10])
    return [(a, b) for a, b, _ in best]


def cross(a, b, fade):
    """b after a, one fading into the other."""
    t = np.linspace(0.0, 1.0, fade, dtype=np.float32)
    return np.concatenate([a[:len(a) - fade], a[len(a) - fade:] * np.sqrt(1.0 - t) + b[:fade] * np.sqrt(t), b[fade:]])


def steady(x, n):
    """The most even stretch of a recording, n samples, joined so that it can go round and round."""
    fade = max(64, min(int(0.6 * RATE), n // 5, len(x) // 4)); one = x
    while len(x) < n + fade: x = cross(x, one, fade)
    e = loud(x); w = max(1, (n + fade) // 441); at = 0
    if len(e) > w:
        s = np.cumsum(np.insert(e, 0, 0.0)); q = np.cumsum(np.insert(e * e, 0, 0.0))
        mean = (s[w:] - s[:-w]) / w; var = np.maximum(0.0, (q[w:] - q[:-w]) / w - mean * mean)
        at = min(len(x) - n - fade, int(np.argmin(np.sqrt(var) / (mean + 1e-6) + 0.6 * np.maximum(0.0, 1.0 - mean / (np.median(e) + 1e-9)))) * 441)
    p = x[at:at + n + fade]; t = np.linspace(0.0, 1.0, fade, dtype=np.float32); y = p[:n].copy()
    y[:fade] = p[:fade] * np.sqrt(t) + p[n:] * np.sqrt(1.0 - t)
    return y


def speed(x, a, b=None):
    """Plays x a times as fast (deeper below 1), gliding from a to b."""
    b = a if b is None else b
    if len(x) < 8 or (abs(a - 1.0) < 1e-3 and abs(b - 1.0) < 1e-3): return x
    n = int(len(x) / (0.5 * (a + b))); at = np.cumsum(np.linspace(a, b, n))
    return np.interp(at[at < len(x) - 1], np.arange(len(x)), x).astype(np.float32)


def band(x, low=None, high=None):
    """Takes away what lies under low and over high, softly."""
    if len(x) < 16: return x
    n = 1 << int(np.ceil(np.log2(len(x) + 2048))); f = np.fft.rfftfreq(n, 1.0 / RATE); g = np.ones_like(f)
    if high: g /= np.sqrt(1.0 + (f / high) ** 4)
    if low: g *= 1.0 / np.sqrt(1.0 + (low / np.maximum(f, 1e-3)) ** 4)
    return np.fft.irfft(np.fft.rfft(x, n) * g, n)[:len(x)].astype(np.float32)


def shape(x, seconds, rise=0.002, fall=0.25):
    """Cuts to a length with a soft start and a soft end."""
    x = x[:max(64, int(seconds * RATE))].copy(); a = min(len(x) // 2, int(rise * RATE) + 1); b = min(len(x) // 2, int(max(0.01, fall * len(x) / RATE) * RATE))
    x[:a] *= np.linspace(0.0, 1.0, a, dtype=np.float32); x[len(x) - b:] *= np.linspace(1.0, 0.0, b, dtype=np.float32) ** 1.5
    return x


def level(x):
    """The loudness of the part that is heard."""
    e = loud(x); top = e.max()
    return float(np.sqrt(np.mean(e[e > top * 0.1] ** 2))) if top > 1e-6 else 0.0


def layer(words, clip, take, seconds, loop):
    """One layer: cut, sped, filtered by what its words say."""
    has = lambda p: re.search(p, words) is not None
    if loop: x = clip
    else:
        ev = events(clip)
        if not ev: return None
        a, b = ev[take % len(ev)]
        # soft things and things that go on (wind, cloth, fire) need more than the first stroke
        x = clip[a:max(b, min(len(clip), a + int(min(seconds, 1.2) * RATE * 0.6)))]
    f = 1.0
    if has(r'\bhuge|very low|\bsub\b'): f = 0.62
    elif has(r'\bbig|\bdeep|\bheavy|\blow\b'): f = 0.82
    elif has(r'\btiny|very short'): f = 1.35
    elif has(r'\bsmall|\bthin|\bshort|\bquick|\bfast'): f = 1.15
    f *= (0.97, 1.0, 1.03, 0.985, 1.015)[take % 5]
    if loop: x = speed(x, f)
    elif has(r'rising|growing|\bup\b'): x = speed(x, f * 0.75, f * 1.35)
    elif has(r'dying|down\b|falling into'): x = speed(x, f * 1.15, f * 0.75)
    else: x = speed(x, f)
    if has(r'reversed|sucked|suck|inward|implodes'): x = shape(x, seconds * 0.8, 0.002, 0.3)[::-1].copy()
    if has(r'\bfar\b|distant|behind'): x = band(x, 60, 900)
    elif has(r'\bsub\b'): x = band(x, 28, 160)
    elif has(r'thump|\bdull|\blow\b|\bdeep'): x = band(x, 35, 1400)
    elif has(r'\bsoft|\bcalm|\bquiet'): x = band(x, 60, 3200)
    elif has(r'small|thin|tick|clink|spark'): x = band(x, 220, None)
    if loop: return steady(x, int(seconds * RATE)) if len(x) > 400 else None
    x = shape(x, seconds, 0.05 if has(r'soft|swell|rising|growing|wind|breath') else 0.002, 0.45 if has(r'tail|fading|away|swell|ring') else 0.25)
    if has(r'rising|growing'): x *= np.linspace(0.1, 1.0, len(x), dtype=np.float32) ** 1.3
    return x


def mix(row, take, clips):
    """The whole sound: its layers one over the other, as loud as the made one."""
    slug, seconds, rms, loop = row['slug'], float(row['seconds']), float(row['rms_db']), row['loop'] == 'yes'
    want = max(2.0, min(14.0, seconds * 1.5)) if loop else min(6.0, max(0.12, seconds * 1.15))
    parts, used = [], []
    for i, (words, share) in enumerate(layers_of(row['wish'])):
        kind = source_of(words); have = clips.get(kind)
        if not have: continue
        # one recording for all takes of a step (they belong together), different ones for everything else
        r = have[(sum(map(ord, words)) if kind.startswith('step') else sum(map(ord, words)) + take + i) % len(have)]
        x = layer(words, r['x'], take + i, want * (1.0 if loop or i < 2 else 0.8), loop)
        v = level(x) if x is not None and len(x) else 0.0
        if v < 1e-6: continue
        late = 0.0 if loop or i == 0 else want * (0.18 if re.search(r'settle|scatter|tail|fall|crackle|sizzle|crumble|after|pieces|dust|rumble', words) else 0.02 * i)
        parts.append((int(late * RATE), x * (share / v))); used.append(r['id'])
    if not parts: return None, used
    n = min(max(a + len(x) for a, x in parts), int(want * 1.25 * RATE)) if not loop else min(len(x) for _, x in parts)
    y = np.zeros(n, np.float32)
    for a, x in parts:
        if loop: y += x[:n]
        else: k = min(len(x), n - a); y[a:a + k] += x[:k]
    if not loop: y = shape(band(y, 32), n / RATE, 0.001, 0.12)
    now = float(np.sqrt(np.mean(y * y))); y *= 10 ** (rms / 20.0) / max(now, 1e-6)
    top = float(np.abs(y).max())
    if top > 0.85: y = np.where(np.abs(y) > 0.6, np.sign(y) * (0.6 + 0.3 * np.tanh((np.abs(y) - 0.6) / 0.3)), y).astype(np.float32)
    return y, used


def main():
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    opt = lambda n, d: sys.argv[sys.argv.index(n) + 1] if n in sys.argv else d
    names, pick, folder, out = args[:4]; only = opt('--only', ''); i, n = (int(v) for v in opt('--part', '1/1').split('/'))
    os.makedirs(out, exist_ok=True)
    clips = collections.defaultdict(list); lost = 0
    for r in csv.DictReader(open(pick, encoding='utf-8'), delimiter='\t'):
        path = os.path.join(folder, '%s_%s.wav' % (r['from'], r['id'].replace('/', '__')))
        if not os.path.exists(path): lost += 1; continue
        clips[r['slug']].append({'id': r['from'] + ' ' + r['id'], 'x': load(path)[:RATE * 30]})
    rows = list(csv.DictReader(open(names, encoding='ascii'), delimiter='\t'))
    family = collections.Counter(STEPS.match(r['slug']).group(1) if STEPS.match(r['slug']) else r['slug'] for r in rows)
    made, bare, use = 0, [], collections.defaultdict(set)
    for r in [r for r in rows if r['slug'].startswith(only)][i - 1::n]:
        m = STEPS.match(r['slug']); alone = family[m.group(1) if m else r['slug']] == 1
        first = int(m.group(2)) if m else 0
        # a sound that is heard all the time and has no brothers gets two more takes
        for t in range(3 if alone and r['loop'] != 'yes' and r['how_often'] in ('always', 'often') else 1):
            y, used = mix(r, first + t, clips)
            if y is None: bare.append(r['slug']); break
            for u in used: use[u].add(r['slug'])
            with wave.open(os.path.join(out, r['slug'] + ('' if t == 0 else '__%d' % (t + 1)) + '.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes((np.clip(y, -1, 1) * 32767).astype('<i2').tobytes())
            made += 1
    with open(os.path.join(out, 'used_%d.txt' % i), 'w', encoding='utf-8', newline='\n') as f: f.write('\n'.join('%s\t%d' % (k, len(v)) for k, v in sorted(use.items())) + '\n')
    print('made', made, 'files; without a recording:', len(bare), bare[:8], '; clips missing on disk:', lost)


if __name__ == '__main__': main()
