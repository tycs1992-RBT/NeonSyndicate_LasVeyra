"""Builds the effects of the game out of recordings, by the wishes in names.tsv ("heavy punch 1.0 | cloth rustle 0.15").

    python -I sound_mix.py names.tsv clips_pick.tsv clips_folder out_folder [--made folder_of_the_made_sounds] [--keep folder_for_cleaned_recordings] [--only start] [--part 1/4]

For each wished layer the kind of recording comes from sound_sources.py. One event is cut out of the recording (one step, one
hit), another one for each take, small and big things are played faster or slower, far and dull ones lose their highs, loops are
joined without a seam. The mix ends as loud to the ear as the sound it replaces (--made, else rms_db of names.tsv) and begins
when that one began, so the balance and the timing of the game stay.
The clips are data: run with python -I. Needs numpy."""
import collections
import csv
import os
import re
import sys
import wave
import zlib

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sound_sources import TREAT, layers_of, source_of

RATE = 44100
STEPS = re.compile(r'^(.*?)_(\d+)$')
# kinds that are an even noise themselves: nothing is taken away from them
EVEN = {'wind', 'hiss', 'bottle', 'rumble', 'thunder', 'boom', 'explosion', 'fire', 'flame', 'stream', 'rain', 'wave', 'bubble', 'machine', 'engine', 'crowd', 'cheer', 'room', 'siren', 'insect', 'sand', 'electric',
        'cymbal', 'horn', 'strings', 'purr', 'breath', 'splash', 'glass_bowl', 'bell_big', 'gun', 'gun_auto', 'skid', 'flame_jet', 'flame_swing', 'electric_fizz', 'glass_rub'}
# kinds that flow on without single hits: a stretch is taken out of them, another one for every take
FLOW = {'wind', 'fire', 'flame_jet', 'electric', 'electric_fizz', 'rumble', 'stream', 'rain', 'room', 'machine', 'crowd', 'glass_rub', 'insect'}
# kinds in which one hit follows the other: only one of them is taken. Of all others what comes after belongs to it (glass that rains down, the roll of a thunder)
SINGLE = {'claws', 'punch', 'slap', 'thump', 'wet', 'crunch', 'whoosh', 'glass_clink', 'metal_ring', 'metal_tick', 'sword', 'anvil', 'wood_knock', 'switch', 'drop', 'gun_auto', 'gun_parts', 'chirp', 'yelp', 'drum', 'rock', 'keys', 'lock', 'bow', 'gulp', 'carhorn', 'howl', 'snort', 'leather', 'paper'}
# kinds that are a blow: they begin with the blow itself
HIT = {'punch', 'slap', 'thump', 'wet', 'crunch', 'glass_clink', 'metal_ring', 'metal_tick', 'metal_heavy', 'sword', 'anvil', 'wood_knock', 'wood_break', 'switch', 'drop', 'drum', 'rock', 'gun', 'gun_auto', 'lock', 'bow', 'claws'}
# in a loop these come now and then, never in an even beat; and these are a beat by nature
RARE, BEAT = re.compile(r'\brare\b|water drops|far hammer|far stone groan|stones scraping|straw rustle'), re.compile(r'clock|tick|crackl|bubbl|pen on|siren|horn|bell|winch|bellows|breath|crickets')
# a loop he stays in for minutes is so long that he never hears it come round (seconds at most); a beam, a horn, a fuse or sliding tires are over before that
BRIEF, LONG, RIDE = re.compile(r'beam|charge|horn|screech|siren|alarm|phonering|horizonpull|fuse|liftmotor'), 24.0, 12.0
SWELL = re.compile(r'rising|growing|swell|reversed|suck|implodes|inward|gather|charge|up$|power up|breath|away|wind|loop')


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


def clean(x):
    """Takes away the even noise behind single hits: what is there in the quietest moments of the recording."""
    n, hop = 1024, 256
    if len(x) < RATE // 2: return x
    e = loud(x); top, low = float(e.max()), float(np.percentile(e, 10))
    if low < top * 0.0012 or low > top * 0.2: return x  # clean already, or never quiet
    win = np.hanning(n + 1)[:-1].astype(np.float32); y = np.pad(x, (n, n + hop)); k = (len(y) - n) // hop + 1
    S = np.fft.rfft(y[np.arange(k)[:, None] * hop + np.arange(n)[None]] * win, axis=1); m = np.abs(S).astype(np.float32); p = m.sum(axis=1)
    calm = np.sort(np.argsort(p[4:-5])[:max(6, k // 8)] + 4); noise = m[calm].mean(axis=0) + 1e-9
    g = np.clip(1.25 - 2.2 * noise / (m + 1e-9), 0.05, 1.0)
    # a soft gain, wide in pitch and time, leaves no chirping
    for axis, wide in ((1, 5), (0, 3)):
        c = np.cumsum(np.concatenate([np.zeros_like(np.take(g, [0], axis)), np.pad(g, [(wide // 2, wide // 2) if a == axis else (0, 0) for a in (0, 1)], mode='edge')], axis=axis), axis=axis)
        g = (np.take(c, range(wide, c.shape[axis]), axis) - np.take(c, range(0, c.shape[axis] - wide), axis)) / wide
    out, sure = np.zeros(len(y), np.float32), np.zeros(len(y), np.float32); part = np.fft.irfft(S * g, n, axis=1).astype(np.float32) * win
    for i in range(k): out[i * hop:i * hop + n] += part[i]; sure[i * hop:i * hop + n] += win * win
    return (out / np.maximum(sure, 0.1))[n:n + len(x)]


def loud(x, hop=441):
    """The loudness of every hundredth of a second."""
    n = max(1, len(x) // hop)
    x = np.pad(x, (0, max(0, n * hop - len(x))))[:n * hop].reshape(n, hop)
    return np.sqrt(np.mean(x * x, axis=1) + 1e-12)


def events(x):
    """Where single hits stand in a recording: (start, end) in samples, the strongest first. The whole of it when there is only one."""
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
    return [(a, b) for a, b, _ in sorted(out, key=lambda o: -o[2])[:10]]


def cross(a, b, fade):
    """b after a, one fading into the other."""
    t = np.linspace(0.0, 1.0, fade, dtype=np.float32)
    return np.concatenate([a[:len(a) - fade], a[len(a) - fade:] * np.sqrt(1.0 - t) + b[:fade] * np.sqrt(t), b[fade:]])


def steady(x, n):
    """The most even stretch of a recording, n samples, joined so that it can go round and round."""
    fade = max(64, min(int(0.6 * RATE), n // 5, len(x) // 4)); one = x; r = np.random.default_rng(len(x))
    # a short one comes again a little higher, lower, softer: never the same twice
    while len(x) < n + fade: x = cross(x, speed(one, r.uniform(0.95, 1.05)) * r.uniform(0.75, 1.0), min(fade, len(one) // 4))
    e = loud(x); w = max(1, (n + fade) // 441); at = 0
    if len(e) > w:
        s = np.cumsum(np.insert(e, 0, 0.0)); q = np.cumsum(np.insert(e * e, 0, 0.0))
        mean = (s[w:] - s[:-w]) / w; var = np.maximum(0.0, (q[w:] - q[:-w]) / w - mean * mean)
        at = min(len(x) - n - fade, int(np.argmin(np.sqrt(var) / (mean + 1e-6) + 0.6 * np.maximum(0.0, 1.0 - mean / (np.median(e) + 1e-9)))) * 441)
    p = x[at:at + n + fade]; t = np.linspace(0.0, 1.0, fade, dtype=np.float32); y = p[:n].copy()
    y[:fade] = p[:fade] * np.sqrt(t) + p[n:] * np.sqrt(1.0 - t)
    return y


def lasting(x, short, most):
    """The longest calm stretch of a recording, from short to most seconds: a knock in it would come round like a clock."""
    n = 1 << int(np.ceil(np.log2(len(x) + 4096))); f = np.maximum(np.fft.rfftfreq(n, 1.0 / RATE), 1.0) ** 2; hop = int(0.06 * RATE)
    e = loud(np.fft.irfft(np.fft.rfft(x, n) * (f / (f + 300.0 ** 2)), n)[:len(x)], hop) + 1e-7  # deep sounds count less to an ear
    usual = float(np.median(e[e > e.max() * 0.05]))
    def calm(seconds):
        w = min(len(e), int(seconds * RATE / hop)); best = (1e9, 0)
        for k in range(0, len(e) - w + 1, 2):
            m = float(np.median(e[k:k + w])); r = float(e[k:k + w].max()) / m * (1.0 + 4.0 * max(0.0, 0.7 - m / usual))  # silence is no calm stretch
            if r < best[0]: best = (r, k * hop)
        return best
    first = calm(short)[0]
    for seconds in np.linspace(most, short, 16):
        if seconds * RATE > len(x) and seconds > short: continue
        rough, a = calm(seconds)
        if rough <= max(1.45, 1.12 * first): return x[a:a + int(seconds * RATE)]
    a = calm(short)[1]; return x[a:a + int(short * RATE)]


def uneven(x, n):
    """How much a recording goes up and down where it is most even; a short one that has to be repeated counts as worse."""
    e = loud(x, 4410); w = max(2, min(len(e), n // 4410))
    s = np.cumsum(np.insert(e, 0, 0.0)); q = np.cumsum(np.insert(e * e, 0, 0.0)); mean = (s[w:] - s[:-w]) / w
    return float(np.min(np.sqrt(np.maximum(0.0, (q[w:] - q[:-w]) / w - mean * mean)) / (mean + 1e-6))) + 0.25 * max(0.0, n / max(1.0, len(x)) - 1.0)


def even(y):
    """Takes gaps and bursts out of a loop, so that nothing in it comes round and round as a sign."""
    hop = 441; e = loud(y, hop); w = 35; c = np.concatenate([e[-w:], e, e[:w]]) ** 2; c = np.convolve(c, np.ones(w) / w, 'same')[w:-w] ** 0.5
    g = np.clip((np.median(c) / np.maximum(c, 1e-6)) ** 0.8, 0.35, 2.2); at = np.arange(len(y)) / hop - 0.5
    return y * np.interp(at, np.arange(-1, len(g) + 1), np.concatenate([g[-1:], g, g[:1]])).astype(np.float32)


def strew(clip, n, words, seed):
    """Single sounds, strewn unevenly over a loop: no two gaps, tones or strengths alike."""
    r = np.random.default_rng(seed); ev = events(clip)[:6]; y = np.zeros(n, np.float32); gap = 8.0 if 'rare' in words or 'far' in words else 2.2; at = r.uniform(0.2, 0.6) * gap * RATE
    while ev and at < n - 0.3 * gap * RATE:
        a, b = ev[int(r.integers(len(ev)))]; h = shape(speed(clip[a:max(a + 2000, min(b, a + 2 * RATE))], r.uniform(0.85, 1.15)), 2.0, 0.002, 0.4)[:n] * r.uniform(0.45, 1.0)
        np.add.at(y, (int(at) + np.arange(len(h))) % n, h); at += r.uniform(0.6, 1.5) * gap * RATE
    return y


def cloud(clip, n, seed):
    """Many small pieces of a recording, thrown over each other: an even tinkling without any single crash in it."""
    r = np.random.default_rng(seed); y = np.zeros(n, np.float32); e = loud(clip); good = np.nonzero(e > e.max() * 0.05)[0]
    many = int(n / RATE * 45)
    for i in range(many):
        k = int(r.uniform(0.09, 0.32) * RATE); a = int(r.choice(good)) * 441; h = clip[a:a + k]
        if len(h) < 2000: continue
        h = speed(h, r.uniform(0.8, 1.25)); h = h * np.hanning(len(h)).astype(np.float32); h = h / (np.sqrt(np.mean(h * h)) + 1e-5) * r.uniform(0.2, 1.0)
        np.add.at(y, (int((i + r.uniform(0.0, 1.0)) / many * n) + np.arange(len(h))) % n, h)  # one after the other, so chance leaves no gap
    return y


def held(x):
    """The longest stretch in which a horn is really held."""
    e = loud(x); on = np.concatenate([[False], e > e.max() * 0.55, [False]]); edge = np.nonzero(on[1:] != on[:-1])[0]
    a, b = max(zip(edge[::2], edge[1::2]), key=lambda v: v[1] - v[0]); cut = max(1, (b - a) // 8); return x[(a + cut) * 441:(b - cut) * 441]


def hang(x):
    """How many seconds a blow hangs in the air: from its loudest moment until a thirtieth of it is left."""
    e = loud(x); k = int(np.argmax(e)); q = np.nonzero(e[k:] < e[k] / 30.0)[0]
    return (q[0] if len(q) else len(e) - k) * 0.01


def echo(x):
    """What follows a blow, without the blow itself."""
    a = min(len(x) - 1, (int(np.argmax(loud(x))) + 9) * 441); x = x[a:].copy(); n = min(len(x), int(0.05 * RATE)); x[:n] *= np.linspace(0.0, 1.0, n, dtype=np.float32) ** 1.5
    return x


def prompt(x):
    """A blow begins with the blow: what creeps up to it is left out."""
    e = loud(x, 110); near = e[:max(1, int(0.3 * RATE / 110))]; return x[max(0, int(np.argmax(near > near.max() * 0.5)) * 110 - int(0.006 * RATE)):]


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


def start(x):
    """The hundredth of a second in which a sound is really there."""
    e = loud(x); return int(np.argmax(e > e.max() * 0.4))


def ear(x, whole):
    """How loud a sound is to an ear: deep and very high parts count less, and of a short sound its strongest fifth of a second."""
    n = 1 << int(np.ceil(np.log2(len(x) + 4096))); f = np.maximum(np.fft.rfftfreq(n, 1.0 / RATE), 1.0); q = f * f
    a = 1.2589 * 12194.0 ** 2 * q * q / ((q + 20.6 ** 2) * np.sqrt((q + 107.7 ** 2) * (q + 737.9 ** 2)) * (q + 12194.0 ** 2))
    y = np.fft.irfft(np.fft.rfft(x, n) * a ** 0.7, n)[:len(x)]; e = loud(y) ** 2
    if not whole and len(e) > 20: c = np.cumsum(np.insert(e, 0, 0.0)); return float(np.sqrt((c[20:] - c[:-20]).max() / 20.0))
    return float(np.sqrt(e.sum() / (max(len(e), 20) if not whole else len(e))))


def tame(y, most):
    """Takes the edge off a sound that lies too high."""
    for high in (None, 7000, 5500, 4500, 3500, 2800):
        z = y if high is None else band(y, None, high); p = np.abs(np.fft.rfft(z)) ** 2
        if p[int(5000.0 * len(z) / RATE):].sum() <= most * p.sum(): break
    return z


def level(x):
    """The loudness of the part that is heard."""
    e = loud(x); top = e.max()
    return float(np.sqrt(np.mean(e[e > top * 0.1] ** 2))) if top > 1e-6 else 0.0


def layer(words, clip, take, seconds, loop, kind='', own=1.0):
    """One layer: cut, sped, filtered by what its words say."""
    has = lambda p: re.search(p, words) is not None
    if loop: x = clip
    elif 'tail only' in words: x = echo(clip)[:int(seconds * 1.3 * RATE)]; x *= np.exp(-np.arange(len(x), dtype=np.float32) / (0.4 * seconds * RATE))  # it only fades, so it is never a second shot
    elif kind in FLOW:
        need = int(min(seconds, 6.0) * RATE * 1.3); room = len(clip) - need
        if room <= 0: x = clip
        else:
            # of nine stretches the strongest four are used in turn
            at = [int(room * k / 8.0) for k in range(9)]; best = sorted(at, key=lambda k: -float((clip[k:k + need] ** 2).sum()))[:4]; k = best[take % 4]; x = clip[k:k + need]
    elif kind in ('cymbal', 'strings') and has(r'swell|rising|hums up'):
        need = int(seconds * RATE); a = max(0, int(np.argmax(loud(clip))) * 441 - int(need * 0.55)); x = clip[a:a + need]
    else:
        ev = events(clip)
        if not ev: return None
        single = kind in SINGLE or (kind == 'bell_small' and not has(r'two|rung|ringing|fast'))
        # how long a hit stands alone before the next one (what follows within a seventh of a second is the same hit)
        free = lambda e: min([c for c, _ in ev if c > e[0] + 0.15 * RATE] + [len(clip)]) - e[0]
        if single:
            alone = [e for e in ev if free(e) >= min(0.5, 0.6 * seconds) * RATE]; ev = alone or sorted(ev, key=lambda e: -free(e))[:3]
        a, b = ev[take % len(ev)]; after = free((a, b))
        # soft things and things that go on (wind, cloth, fire) need more than the first stroke
        x = clip[a:max(b, min(len(clip), a + int((min(seconds, 1.2) * 0.6 if single or kind.startswith('step') else seconds * 1.3) * RATE)))]
        if single: x = x[:after]  # the next one does not belong to it
        if kind in HIT and not SWELL.search(words):
            y = prompt(x); x = y if len(y) > min(0.12 * RATE, 0.5 * len(x)) else x
    f = 1.0; x = np.array(x, np.float32)  # the recording itself is shared and stays as it is
    if has(r'\bhuge|very low|\bsub\b'): f = 0.62
    elif has(r'\bbig|\bdeep|\bheavy|\blow\b'): f = 0.82
    elif has(r'\btiny|very short'): f = 1.35
    elif has(r'\bsmall|\bthin|\bshort|\bquick|\bfast'): f = 1.15
    note = re.search(r'\bnote ([+-]?\d+)', words)  # so many half tones above or below the recording: sounds that make a tune together
    f = 2.0 ** (int(note.group(1)) / 12.0) if note else f * (0.97, 1.0, 1.03, 0.985, 1.015)[take % 5]
    if loop: x = speed(x, f * own)
    elif has(r'rising|growing|\bup\b'): x = speed(x, f * 0.75, f * 1.35)
    elif has(r'dying|down\b|falling into'): x = speed(x, f * 1.15, f * 0.75)
    else: x = speed(x, f)
    if has(r'reversed|sucked|suck|inward|implodes'): x = shape(x, seconds * 0.8, 0.002, 0.3)[::-1].copy()
    if has(r'\bfar\b|distant|behind'): x = band(x, 60, 900)
    elif has(r'\bsub\b'): x = band(x, 28, 160)
    elif has(r'thump|\bdull|\blow\b|\bdeep'): x = band(x, 35, 1400)
    elif has(r'\bsoft|\bcalm|\bquiet'): x = band(x, 60, 3200)
    elif has(r'small|thin|tick|clink|spark'): x = band(x, 220, None)
    if loop:
        if len(x) <= 400: return None
        if RARE.search(words): return strew(x, int(seconds * RATE), words, sum(map(ord, words)) + take)
        if 'tinkling' in words: return even(cloud(x, int(seconds * RATE), take + 1))
        if kind in ('carhorn', 'horn') and len(held(x)) > 4000: x = held(x)
        y = steady(x, int(seconds * RATE)); return y if BEAT.search(words) else even(y)
    x = shape(x, seconds, 0.05 if has(r'soft|swell|rising|growing|wind|breath') else 0.002, 0.45 if has(r'tail|fading|away|swell|ring') else 0.25)
    if has(r'rising|growing'): x *= np.linspace(0.1, 1.0, len(x), dtype=np.float32) ** 1.3
    elif kind.startswith('electric') and has(r'\bzap|spark|discharge'): x *= np.exp(-np.arange(len(x), dtype=np.float32) / (RATE * max(0.07, 0.3 * seconds)))  # a flash, not a buzz
    return x


def mix(row, take, clips, old=None):
    """The whole sound: its layers one over the other, as loud as the made one."""
    slug, seconds, rms, loop = row['slug'], float(row['seconds']), float(row['rms_db']), row['loop'] == 'yes'
    want = max(2.0, min(14.0, seconds * 1.5)) if loop else min(6.0, max(0.12, seconds * 1.15))
    stays, ride, own = loop and not BRIEF.search(slug), slug.startswith('engine'), 1.0
    # two loops of one recording that sound together would sound hollow: each has a speed of its own (an engine itself keeps its pitch)
    if stays: own = 0.94 + 0.12 * (zlib.crc32(slug.encode()) % 9973) / 9972.0
    if loop and 'seconds of silence' in row['wish']: want = 9.0
    parts, used, whole = [], [], want
    for i, (words, share) in enumerate(layers_of(row['wish'])):
        kind = source_of(words); have = clips.get(kind)
        if not have: continue
        # one recording for all takes of a step (they belong together), different ones for everything else
        turn = not kind.startswith('step') or all(h['hits'] < 4 for h in have)
        if loop and not RARE.search(words):
            rough = [uneven(h['x'], int(want * RATE)) for h in have]; have = [h for h, q in zip(have, rough) if q <= min(rough) * 1.4 + 0.02]
        if 'tail only' in words: have = sorted(have, key=lambda h: -hang(h['x']))[:2]
        note = re.search(r'\bnote [+-]?\d', words)  # the notes of one tune are the same stroke of the same recording
        r = have[0 if note else (sum(map(ord, words)) + (take + i if turn else 0)) % len(have)]
        long, y = want * (1.0 if loop or i < 2 else 0.8), r['x']
        if stays and 'seconds of silence' not in row['wish']:
            if not RARE.search(words) and 'tinkling' not in words: y = lasting(y, want, RIDE if ride else LONG)
            # as long as the calm part of the first recording allows: an engine is never repeated, wind and rain may come twice, a little changed
            if i == 0: whole = max(want, min(RIDE, 0.75 * len(y) / RATE) if ride else min(LONG, 2.2 * len(y) / RATE))
            long = whole
        x = layer(words, y, 0 if note else take + i, long, loop, kind, 1.0 if ride and i == 0 else own)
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
    if loop and 'seconds of silence' in row['wish']:
        # a call: it swells, fades and leaves a long pause before it comes again
        k = min(n, int(3.0 * RATE)); y[:k] *= np.clip(np.sin(np.linspace(0.0, np.pi, k, dtype=np.float32)), 0.0, 1.0) ** 0.7; y[k:] = 0.0
    y = tame(y, 0.3 if row['how_often'] in ('always', 'often') else 0.4)
    if not loop and old is not None and not SWELL.search(layers_of(row['wish'])[0][0]):
        # the hit has to come with the picture: not later than in the sound it replaces
        late = start(y) - start(old) - 3
        if late > 0: y = shape(y[late * 441:], len(y) / RATE, 0.003, 0.1)
    now = float(np.sqrt(np.mean(y * y))); gain = 10 ** (rms / 20.0) / max(now, 1e-6)
    if old is not None: gain *= 10 ** (min(4.0, max(-12.0, 20.0 * np.log10(max(1e-6, ear(old, loop)) / max(1e-6, ear(y * gain, loop))))) / 20.0)
    y *= gain
    top = float(np.abs(y).max())
    if top > 0.85: y = np.where(np.abs(y) > 0.6, np.sign(y) * (0.6 + 0.3 * np.tanh((np.abs(y) - 0.6) / 0.3)), y).astype(np.float32)
    return y, used


def ready(path, kind, keep):
    """A recording the way the layers need it: at most 30 seconds, without its background noise, filtered. Kept on disk, so it is worked out once and shared by all parts."""
    fast, low, high = TREAT.get(kind, (1.0, 60, 6000)); name = ''
    if keep:
        name = os.path.join(keep, '%s %s %s %s %s v1.npy' % (os.path.splitext(os.path.basename(path))[0], kind, fast, low, high))
        if os.path.exists(name) and os.path.getmtime(name) >= os.path.getmtime(path): return np.load(name, mmap_mode='r')
    x = band(load(path)[:RATE * 30], low); x = speed(band(x if kind in EVEN else clean(x), None, high), fast)
    if keep:
        os.makedirs(keep, exist_ok=True); part = '%s.%d.npy' % (name, os.getpid()); np.save(part, x)
        try: os.replace(part, name)
        except OSError: os.remove(part)  # another part was faster
    return x


def main():
    args = [a for a in sys.argv[1:] if not a.startswith('--')]
    opt = lambda n, d: sys.argv[sys.argv.index(n) + 1] if n in sys.argv else d
    names, pick, folder, out = args[:4]; only = opt('--only', ''); i, n = (int(v) for v in opt('--part', '1/1').split('/'))
    made_folder, keep = opt('--made', None), opt('--keep', None); os.makedirs(out, exist_ok=True)
    rows = list(csv.DictReader(open(names, encoding='ascii'), delimiter='\t')); mine = [r for r in rows if re.match(only, r['slug'])][i - 1::n]
    need = {source_of(words) for r in mine for words, _ in layers_of(r['wish'])}; clips = collections.defaultdict(list); lost = 0
    for r in csv.DictReader(open(pick, encoding='utf-8'), delimiter='\t'):
        if r['slug'] not in need: continue
        path = os.path.join(folder, '%s_%s.wav' % (r['from'], r['id'].replace('/', '__')))
        if not os.path.exists(path): lost += 1; continue
        x = ready(path, r['slug'], keep)
        clips[r['slug']].append({'id': r['from'] + ' ' + r['id'], 'x': x, 'hits': len(events(x)) if r['slug'].startswith('step') else 0})
    family = collections.Counter(STEPS.match(r['slug']).group(1) if STEPS.match(r['slug']) else r['slug'] for r in rows)
    made, bare, use = 0, [], collections.defaultdict(set)
    for r in mine:
        m = STEPS.match(r['slug']); alone = family[m.group(1) if m else r['slug']] == 1
        first = int(m.group(2)) if m else 0; path = os.path.join(made_folder or '', r['slug'] + '.wav'); old = load(path) if made_folder and os.path.exists(path) else None
        # a sound that is heard all the time and has no brothers gets two more takes
        for t in range(3 if alone and r['loop'] != 'yes' and r['how_often'] in ('always', 'often') else 1):
            y, used = mix(r, first + t, clips, old)
            if y is None: bare.append(r['slug']); break
            if not np.isfinite(y).all(): raise SystemExit('broken numbers in ' + r['slug'])
            for u in used: use[u].add(r['slug'])
            with wave.open(os.path.join(out, r['slug'] + ('' if t == 0 else '__%d' % (t + 1)) + '.wav'), 'wb') as w: w.setnchannels(1); w.setsampwidth(2); w.setframerate(RATE); w.writeframes((np.clip(y, -1, 1) * 32767).astype('<i2').tobytes())
            made += 1
    with open(os.path.join(out, 'used_%d.txt' % i), 'w', encoding='utf-8', newline='\n') as f: f.write('\n'.join('%s\t%d' % (k, len(v)) for k, v in sorted(use.items())) + '\n')
    print('made', made, 'files; without a recording:', len(bare), bare[:8], '; clips missing on disk:', lost)


if __name__ == '__main__': main()
