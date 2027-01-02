"""music_make.py: turns recorded pieces (mp3, wav, ogg, flac) into the music files of the game and writes their table.

  blender -b --factory-startup -t 2 -P tools/sound/music_make.py -- <source folder> <table.tsv> <out folder> [name ...]
  blender -b --factory-startup -t 2 -P tools/sound/music_make.py -- --selftest <empty folder>

The table has tabs between its columns, a # begins a remark. Either three columns without a head line
(source file, new name, roles with commas), or a head line with the columns "slug" and "role": then the source is
<slug>.mp3 (or wav, ogg, flac) in the source folder. Names at the end make only these pieces.

Every piece: silence at both ends is cut, stereo at 44100 Hz, the loudness is measured (K weighted, the whole piece and its
loudest 10 seconds) and brought to -20 (calm) or -16 (fights and closings), no peak above -1 dB, ogg at about 128 kbit/s.
What was written is read back and measured again. Then tracks.txt is written: roles, and the seconds to skip, so that a
fight piece begins where it is strong and crosses over before its last notes fade, and a closing begins on an accent.
Runs inside Blender because its audio library reads mp3 and writes ogg; nothing else is needed, nothing is downloaded.
"""
import math
import os
import re
import shutil
import sys
import time

import aud
import numpy as np

RATE = 44100
CALM, LOUD = -20.0, -16.0      # loudness of a whole piece
TEN_ABOVE = 4.0                # its loudest 10 seconds may lie this far above
CEILING = -1.0                 # no peak above this many dB
MOST_LIMIT = 6.0               # peaks are pushed down by at most this many dB, else the piece stays softer
BITRATE = 128000
ENDINGS = ('.mp3', '.wav', '.ogg', '.flac')

PLAIN = ('day night strip wilds frost veil home underheart fight fight_big boss breach pair titan '
         'title victory defeat end_mercy end_power').split()
LOOPS = {'fight', 'fight_big', 'boss', 'breach', 'pair', 'titan'}
CLOSINGS = {'victory', 'defeat'}

HEAD = """# tracks.txt: the recorded music of the game, one piece in a line (read by TuneBook.cs).
# file | roles | gain | seconds to skip at the start | seconds to skip at the end
# file:  its name in this folder without the ending (small letters, digits and _)
# roles: day night strip wilds frost veil home underheart, fight fight_big boss breach pair titan, title victory defeat
#        end_mercy end_power, radio_0 to radio_5 (the stations), street_0 (club) street_1 (musician) street_2 (court)
# gain:  0 to 2, left out it is 1. All files are made equally loud, so 1 is right. Street pieces take their volume from the place.
# To exchange a piece change its line. A file that is not there is left out: its role borrows a related piece or is silent.
# Made by tools/sound/music_make.py, which writes the lines of its own table anew and keeps all others.
"""


def valid_role(role):
    m = re.match(r'^(radio|street)_(\d+)$', role)
    return role in PLAIN or (m is not None and int(m.group(2)) < 12)


# ---------------------------------------------------------------- reading and writing

def read(path):
    """The whole file as stereo float32 at 44100 Hz."""
    sound = aud.Sound(path)
    rate = sound.specs[0]
    if abs(rate - RATE) > 0.5:
        sound = sound.resample(RATE, 3)
    x = np.asarray(sound.data(), np.float32)
    if x.ndim == 1:
        x = x[:, None]
    return np.repeat(x, 2, axis=1) if x.shape[1] == 1 else np.array(x[:, :2])


def write(path, x):
    """Stereo ogg. Written next to the goal first, so that a broken run never leaves half a file."""
    part = path[:-4] + '_part.ogg'
    aud.Sound.buffer(np.ascontiguousarray(x, np.float32), RATE).write(
        part, RATE, aud.CHANNELS_STEREO, aud.FORMAT_FLOAT32, aud.CONTAINER_OGG, aud.CODEC_VORBIS, BITRATE, 4096)
    os.replace(part, path)


# ---------------------------------------------------------------- measuring

def db(power):
    return 10.0 * np.log10(np.maximum(power, 1e-12))


def peak_db(x):
    return 20.0 * math.log10(max(1e-6, float(np.abs(x).max()))) if x.size else -120.0


def good_size(n):
    """The next length that a Fourier transform likes."""
    while True:
        m = n
        for p in (2, 3, 5, 7):
            while m % p == 0:
                m //= p
        if m == 1:
            return n
        n += 1


def weighing(size):
    """The K weighting (a shelf for the head, a high pass) as a response over the frequencies, made for our rate."""
    z = np.exp(-2j * np.pi * np.arange(size // 2 + 1) / size)
    k, q = math.tan(math.pi * 1681.974450955533 / RATE), 0.7071752369554196
    vh = 10.0 ** (3.999843853973347 / 20.0)
    vb = vh ** 0.4996667741545416
    a = 1 + k / q + k * k
    shelf = ((vh + vb * k / q + k * k) + 2 * (k * k - vh) * z + (vh - vb * k / q + k * k) * z * z) / (a + 2 * (k * k - 1) * z + (1 - k / q + k * k) * z * z)
    k, q = math.tan(math.pi * 38.13547087602444 / RATE), 0.5003270373238773
    a = 1 + k / q + k * k
    return shelf * a * (1 - 2 * z + z * z) / (a + 2 * (k * k - 1) * z + (1 - k / q + k * k) * z * z)


class Measure:
    """The loudness of a piece: whole (gated as broadcasters do it), its loudest 10 seconds, and any stretch of it."""

    def __init__(self, x):
        self.n = x.shape[0]
        size = good_size(self.n + RATE)
        w = weighing(size)
        power = np.zeros(self.n)
        for c in range(x.shape[1]):
            power += np.fft.irfft(np.fft.rfft(x[:, c].astype(np.float64), size) * w, size)[:self.n] ** 2
        self.sum = np.concatenate([[0.0], np.cumsum(power)])
        blocks = self.stretch(0.4)[1]
        keep = blocks[blocks > 10.0 ** ((-70.0 + 0.691) / 10.0)]
        if keep.size:
            keep = keep[db(keep) > db(keep.mean()) - 10.0]
        self.whole = float(db(keep.mean())) - 0.691 if keep.size else -99.0
        self.ten = float(db(self.stretch(10.0)[1].max())) - 0.691
        self.peak = peak_db(x)

    def stretch(self, seconds, hop=0.1):
        """Mean power of every stretch of this length: (its beginnings in seconds, power)."""
        w = int(RATE * seconds)
        if self.n <= w:
            return np.zeros(1), np.array([self.sum[-1] / max(1, self.n)])
        at = np.arange(0, self.n - w + 1, int(RATE * hop))
        return at / RATE, (self.sum[at + w] - self.sum[at]) / w

    def level(self, seconds, hop=0.1):
        at, p = self.stretch(seconds, hop)
        return at, db(p) - 0.691


# ---------------------------------------------------------------- cutting and levelling

def cut(x):
    """Takes the silence away at both ends (52 dB under the strongest place, or -60 dB) and leaves without a click."""
    size = RATE // 100
    blocks = x.shape[0] // size
    if blocks < 10:
        return x
    p = np.abs(x[:blocks * size]).reshape(blocks, -1).max(axis=1)
    loud = np.nonzero(p > max(10.0 ** (-60 / 20.0), float(p.max()) * 10.0 ** (-52 / 20.0)))[0]
    if loud.size == 0:
        return x[:0]
    a = max(0, int(loud[0]) * size - RATE // 50)
    b = min(x.shape[0], (int(loud[-1]) + 1) * size + RATE // 15)
    y = np.array(x[a:b])
    rise, fall = min(RATE // 200, len(y)), min(RATE // 15, len(y))
    y[:rise] *= np.linspace(0, 1, rise, dtype=np.float32)[:, None]
    y[-fall:] *= (np.cos(np.linspace(0, np.pi, fall)) * 0.5 + 0.5).astype(np.float32)[:, None]
    return y


def limit(x, ceiling):
    """Turns the music down smoothly (over a tenth of a second) around every peak above the ceiling. Returns it and the deepest dB."""
    size, reach = 64, 70
    n = x.shape[0]
    blocks = (n + size - 1) // size
    full = np.zeros((blocks * size, x.shape[1]), np.float32)
    full[:n] = x
    peak = np.abs(full).reshape(blocks, -1).max(axis=1)
    need = np.minimum(1.0, 10.0 ** (ceiling / 20.0) / np.maximum(peak, 1e-9))
    if need.min() >= 1.0:
        return x, 0.0
    wide = 2 * (reach + 1) + 1
    low = np.lib.stride_tricks.sliding_window_view(np.pad(need, reach + 1, constant_values=1.0), wide).min(axis=1)
    bell = np.hanning(2 * reach + 3)[1:-1]
    soft = np.convolve(np.pad(low, reach, mode='edge'), bell / bell.sum(), 'valid')
    gain = np.interp(np.arange(n), (np.arange(blocks) + 0.5) * size, soft).astype(np.float32)
    return x * gain[:, None], 20.0 * math.log10(float(need.min()))


def skips(m, roles):
    """The seconds to skip at the start and at the end, by the roles of a piece."""
    length = m.n / RATE
    start = end = 0.0
    if any(r in CLOSINGS for r in roles):
        # The closing is the last six seconds before the stop: they should hold the last strong notes, not their long echo.
        at, level = m.level(0.4)
        strong = np.nonzero(level >= m.whole - 6.0)[0]
        if strong.size:
            end = max(0.0, length - (float(at[strong[-1]]) + 0.4 + 2.6))
        if all(r in CLOSINGS for r in roles) and length - end > 6.0:
            stop = length - end
            t, p = m.stretch(0.05, 0.01)
            rise = db(p[5:]) - db(p[:-5])
            inside = np.nonzero((t[5:] >= stop - 5.9) & (t[5:] <= stop - 3.4) & (db(p[5:]) - 0.691 > m.whole - 8.0))[0]
            if inside.size and rise[inside].max() > 3.0:
                start = max(0.0, float(t[5:][inside[int(np.argmax(rise[inside]))]]) - 0.04)
    elif any(r in LOOPS or r == 'title' for r in roles):
        at, level = m.level(1.0)
        strong = np.nonzero(level >= m.whole - 8.0)[0]
        if strong.size:
            # Only a pure fight piece loses its soft beginning; the title may begin softly.
            if all(r in LOOPS for r in roles) and at[strong[0]] > 0.8:
                start = min(float(at[strong[0]]) + 0.7, length * 0.25, 25.0)
            end = min(max(0.0, length - (float(at[strong[-1]]) + 1.0)), length * 0.3, 30.0)
    return (start if start > 0.3 else 0.0), (end if end > 0.8 else 0.0)


def goal_of(roles):
    """Fights and closings are louder than everything else. A piece that also plays in a calm role stays calm; an ending takes either."""
    rest = [r for r in roles if not r.startswith('end_')]
    return LOUD if rest and all(r in LOOPS or r in CLOSINGS for r in rest) else CALM


def make(source, out, name, roles):
    """One piece. Returns its numbers."""
    raw = read(source)
    x = cut(raw)
    if x.shape[0] < RATE:
        raise ValueError('less than a second of sound in it')
    before, goal = Measure(x), goal_of(roles)
    gain = min(goal - before.whole, goal + TEN_ABOVE - before.ten, CEILING + MOST_LIMIT - before.peak)
    path = os.path.join(out, name + '.ogg')
    ceiling, deepest, after = CEILING - 0.2, 0.0, None
    for _ in range(5):
        y, deepest = limit(x * np.float32(10.0 ** (gain / 20.0)), ceiling)
        write(path, y)
        after = Measure(read(path))
        if after.peak <= CEILING:
            break
        ceiling -= after.peak - CEILING + 0.1
    else:
        raise ValueError('the peaks could not be held down')
    start, end = skips(after, roles)
    seconds = after.n / RATE
    return dict(name=name, roles=roles, goal=goal, raw=raw.shape[0] / RATE, seconds=seconds, before=before, after=after, gain=gain,
                limit=deepest, start=start, end=end, bytes=os.path.getsize(path), kbit=os.path.getsize(path) * 8 / 1000.0 / seconds)


# ---------------------------------------------------------------- the tables

def read_table(path, folder):
    """[(source path or None, name, roles)] and what is wrong with it."""
    rows, wrong, head = [], [], None
    seen = set()
    with open(path, encoding='utf-8-sig') as f:
        for number, line in enumerate(f, 1):
            line = line.rstrip('\r\n')
            if not line.strip() or line.lstrip().startswith('#'):
                continue
            c = [p.strip() for p in line.split('\t')]
            if head is None and not rows and 'slug' in [p.lower() for p in c]:
                head = [p.lower() for p in c]
                continue
            if head is not None:
                r = dict(zip(head, c))
                name, words, source = r.get('slug', ''), r.get('role', r.get('roles', '')), None
                for ending in ENDINGS:
                    if source is None and os.path.exists(os.path.join(folder, name + ending)):
                        source = os.path.join(folder, name + ending)
            elif len(c) >= 3:
                source, name, words = os.path.join(folder, c[0]), c[1], c[2]
                source = source if os.path.exists(source) else None
            else:
                wrong.append('line %d: needs a source file, a name and roles' % number)
                continue
            roles = [r for r in re.split(r'[,\s]+', words) if r]
            bad = [r for r in roles if not valid_role(r)]
            if not re.match(r'^[a-z0-9_]+$', name):
                wrong.append('line %d: "%s" is not a name (small letters, digits and _)' % (number, name))
            elif not roles or bad:
                wrong.append('line %d: %s' % (number, 'no roles' if not roles else 'no role is called ' + ', '.join(bad)))
            elif name in seen:
                wrong.append('line %d: %s stands there twice' % (number, name))
            else:
                seen.add(name)
                rows.append((source, name, roles))
    return rows, wrong


def number(v):
    return ('%.1f' % v).rstrip('0').rstrip('.') if v else '0'


def write_tracks(out, made, names):
    """Writes tracks.txt: the pieces just made, and every line about a piece that is not in the table (names) as it was."""
    path = os.path.join(out, 'tracks.txt')
    kept = []
    if os.path.exists(path):
        with open(path, encoding='utf-8-sig') as f:
            for line in f.read().splitlines():
                name = re.split(r'[|\t]', line)[0].strip().lower()
                name = name[:-4] if name.endswith('.ogg') else name
                if line.strip() and not line.startswith('#') and name not in names:
                    kept.append(line.strip())
    lines = ['%s | %s | 1 | %s | %s' % (m['name'], ', '.join(m['roles']), number(m['start']), number(m['end'])) for m in made]
    with open(path + '.part', 'w', encoding='ascii', newline='\n') as f:
        f.write(HEAD + '\n' + ''.join(line + '\n' for line in lines + kept))
    os.replace(path + '.part', path)
    return len(kept)


def run(folder, table, out, only=()):
    """The whole table. Returns (what was made, what went wrong)."""
    rows, wrong = read_table(table, folder)
    os.makedirs(out, exist_ok=True)
    made, left = [], set()
    print('%-20s %7s %7s | %6s %6s %6s | %6s %6s | %6s %6s %6s | %6s %6s %5s %6s' % (
        'piece', 'raw s', 'cut s', 'whole', 'loud10', 'peak', 'gain', 'limit', 'whole', 'loud10', 'peak', 'skip a', 'skip b', 'kbit', 'kB'))
    for source, name, roles in rows:
        if only and name not in only:
            left.add(name)
            continue
        if source is None:
            wrong.append(name + ': no source file in ' + folder)
            left.add(name)
            continue
        began = time.time()
        try:
            m = make(source, out, name, roles)
        except Exception as e:
            wrong.append('%s: %s %s' % (name, type(e).__name__, e))
            left.add(name)
            continue
        made.append(m)
        b, a = m['before'], m['after']
        print('%-20s %7.1f %7.1f | %6.1f %6.1f %6.1f | %+6.1f %6.1f | %6.1f %6.1f %6.1f | %6.1f %6.1f %5.0f %6.0f  %.1f s' % (
            name, m['raw'], m['seconds'], b.whole, b.ten, b.peak, m['gain'], m['limit'], a.whole, a.ten, a.peak,
            m['start'], m['end'], m['kbit'], m['bytes'] / 1024.0, time.time() - began), flush=True)
    names = set(name for _, name, _ in rows) - (left if only else set())
    # A piece whose file is missing has no line either: the game is told only about what is there.
    kept = write_tracks(out, made, names)
    for w in wrong:
        print('WRONG ' + w)
    print('MUSIC MAKE: %d pieces, %.1f minutes, %.1f MB, %d older lines kept, %d wrong' % (
        len(made), sum(m['seconds'] for m in made) / 60.0, sum(m['bytes'] for m in made) / 1048576.0, kept, len(wrong)))
    return made, wrong


# ---------------------------------------------------------------- the proof, with tones made here

def tone(rate, seconds, notes, wobble=0.0):
    t = np.arange(int(rate * seconds)) / rate
    x = sum(np.sin(2 * np.pi * f * t + i) * (1 + wobble * np.sin(2 * np.pi * (0.13 + 0.05 * i) * t)) for i, f in enumerate(notes)) / len(notes)
    return x


def hits(rate, seconds, every, seed):
    """Drum strokes: short, high peaks."""
    rng, x = np.random.default_rng(seed), np.zeros(int(rate * seconds))
    n = int(rate * 0.25)
    stroke = np.exp(-np.arange(n) / rate * 28) * (np.sin(2 * np.pi * 70 * np.arange(n) / rate) + 0.5 * rng.standard_normal(n))
    for k in range(int(seconds / every)):
        a = int(k * every * rate)
        x[a:a + n] += stroke[:len(x[a:a + n])]
    return x / np.abs(x).max()


def selftest(folder):
    bad = []

    def check(what, right, words):
        print(('ok    ' if right else 'WRONG ') + what + ': ' + words)
        if not right:
            bad.append(what)

    # A sine of 997 Hz in both channels at -20 dB reads -20.0 by definition; in one channel alone 3 dB less.
    t = np.arange(RATE * 12) / RATE
    s = (0.1 * np.sin(2 * np.pi * 997 * t)).astype(np.float32)
    both, one = Measure(np.stack([s, s], 1)), Measure(np.stack([s, s * 0], 1))
    check('goals', [goal_of(r.split()) for r in ('day', 'fight', 'boss end_power', 'end_power', 'victory', 'fight radio_0', 'title end_mercy')] == [CALM, LOUD, LOUD, CALM, LOUD, CALM, CALM],
          'fights and closings loud, a piece with a calm role too stays calm')
    check('scale', abs(both.whole + 20) < 0.05 and abs(one.whole + 23.01) < 0.05, '%.2f in both ears, %.2f in one' % (both.whole, one.whole))
    # Silence between two halves is gated out, and a tone of 40 Hz counts much less than one of 3000 Hz.
    gap = np.concatenate([s, s * 0, s])
    low, high = [Measure(np.repeat((0.1 * np.sin(2 * np.pi * f * t)).astype(np.float32)[:, None], 2, 1)).whole for f in (40.0, 3000.0)]
    gated = Measure(np.stack([gap, gap], 1)).whole
    check('ear', abs(gated + 20) < 0.3 and high - low > 6, 'with a hole %.2f, 40 Hz %.1f, 3000 Hz %.1f' % (gated, low, high))
    loud = np.repeat((3.0 * hits(RATE, 6, 0.5, 1)).astype(np.float32)[:, None], 2, 1)
    held, deepest = limit(loud, -1.0)
    check('limiter', peak_db(held) <= -0.999 and abs(np.abs(held).max() - 10 ** (-1 / 20.0)) < 0.02, 'peak %.2f dB, %.1f dB pushed down' % (peak_db(held), deepest))

    source, out = os.path.join(folder, 'source'), os.path.join(folder, 'out')
    for d in (source, out):
        shutil.rmtree(d, ignore_errors=True)
        os.makedirs(d)

    def save(name, x, rate):
        x = np.asarray(x, np.float32)
        x = x[:, None] if x.ndim == 1 else x
        kind = (aud.CONTAINER_MP3, aud.CODEC_MP3, 192000) if name.endswith('.mp3') else (aud.CONTAINER_WAV, aud.CODEC_PCM, 0)
        aud.Sound.buffer(np.ascontiguousarray(x), rate).write(os.path.join(source, name), rate, x.shape[1], aud.FORMAT_S16, *kind, 4096)

    def quiet(rate, seconds):
        return np.zeros(int(rate * seconds))

    # A soft calm piece at another rate in one channel, with silence around it.
    save('a one channel.wav', np.concatenate([quiet(48000, 3), 0.03 * tone(48000, 40, (220, 277, 330, 440), 0.5), quiet(48000, 2)]), 48000)
    # A fight as mp3: a soft beginning of 6 seconds, drums, and an ending that fades for 10 seconds.
    body = 0.35 * tone(48000, 60, (110, 165, 196, 392), 0.2) + 0.6 * hits(48000, 60, 0.5, 2)
    shape = np.ones(len(body))
    shape[:48000 * 6] = 0.06
    shape[-48000 * 10:] = np.linspace(1, 0, 48000 * 10) ** 2
    save('b fight.mp3', np.stack([body * shape, np.roll(body, 300) * shape], 1), 48000)
    # Moderate for a while, then a finale: the loudest ten seconds decide.
    save('c finale.wav', np.concatenate([0.2 * tone(RATE, 50, (196, 294, 392), 0.3), 0.6 * tone(RATE, 12, (98, 196, 294, 392))]), RATE)
    # Short high strokes in a soft piece need the limiter; an old rate.
    save('d strokes.wav', 0.05 * tone(22050, 45, (147, 220, 294)) + 0.9 * hits(22050, 45, 1.5, 3), 22050)
    # A closing: strokes, the last chord on a beat, and a long echo.
    chord = 0.5 * tone(RATE, 14, (131, 196, 262, 330)) * np.exp(-np.arange(RATE * 14) / RATE / 1.8)
    save('e closing.wav', np.concatenate([0.25 * tone(RATE, 20, (131, 196, 247)), chord]), RATE)
    save('f silence.wav', quiet(RATE, 5), RATE)
    # As dense as an orchestra: only this one says something about the size of the files, pure tones need far less.
    rng = np.random.default_rng(5)
    dense = [np.fft.irfft(np.fft.rfft(rng.standard_normal(RATE * 40)) / (1 + np.arange(RATE * 20 + 1) / 40.0 / 300.0), RATE * 40) for _ in range(2)]
    dense = np.stack(dense, 1) * (0.6 + 0.4 * np.sin(2 * np.pi * 0.4 * np.arange(RATE * 40) / RATE))[:, None]
    save('i dense.wav', 0.5 * dense / np.abs(dense).max() + 0.2 * tone(RATE, 40, (131, 262, 330, 523))[:, None], RATE)
    table = os.path.join(folder, 'table.tsv')
    with open(table, 'w', encoding='utf-8', newline='\n') as f:
        f.write('# proof\na one channel.wav\tcalm_a\tday, night,strip wilds frost veil home underheart\nb fight.mp3\tfight_b\tfight\n'
                'c finale.wav\ttitle_c\ttitle end_mercy\nd strokes.wav\tbig_d\tfight_big,boss,breach\ne closing.wav\tclose_e\tvictory\n'
                'f silence.wav\tnothing_f\tdefeat\ng.wav\tmissing_g\tday\na one channel.wav\tBad Name\tday\na one channel.wav\tcalm_h\tdisco\ni dense.wav\tdense_i\tfight,fight_big\n')
    with open(os.path.join(out, 'tracks.txt'), 'w', newline='\n') as f:
        f.write('# old head\nby_hand | radio_0 | 0.8 | 1 | 2\ncalm_a | boss\n')
    made, wrong = run(source, table, out)
    by = dict((m['name'], m) for m in made)
    check('what was made', sorted(by) == ['big_d', 'calm_a', 'close_e', 'dense_i', 'fight_b', 'title_c'], ', '.join(sorted(by)))
    check('what was refused', len(wrong) == 4, '%d lines: silence, a missing file, a bad name, a role that does not exist' % len(wrong))
    for m in made:
        a = m['after']
        room = min(m['goal'] - a.whole, m['goal'] + TEN_ABOVE - a.ten, CEILING + MOST_LIMIT - (m['before'].peak + m['gain']))
        check(m['name'], abs(room) < 0.75 and a.peak <= CEILING and a.whole <= m['goal'] + 0.5 and m['kbit'] <= 150,
              'goal %.0f, whole %.1f, loudest ten %.1f, peak %.2f, %.0f kbit/s' % (m['goal'], a.whole, a.ten, a.peak, m['kbit']))
        x = read(os.path.join(out, m['name'] + '.ogg'))
        specs = aud.Sound(os.path.join(out, m['name'] + '.ogg')).specs
        check(m['name'] + ' form', specs[0] == RATE and specs[1] == 2 and np.abs(x[:4410]).max() > 1e-4, '%.0f Hz, %d channels, sound from the first tenth' % specs)
    check('size', 100 <= by['dense_i']['kbit'] <= 150, 'a dense piece takes %.0f kbit/s' % by['dense_i']['kbit'])
    b, f = by['title_c']['before'], by['title_c']['after']
    # Its loudest ten seconds stand further above the whole than allowed: they decide, and the whole stays that much under its goal.
    above = b.ten - b.whole
    check('finale', above > TEN_ABOVE + 0.5 and abs(f.ten - (CALM + TEN_ABOVE)) < 0.3 and abs(f.whole - (CALM + TEN_ABOVE - above)) < 0.3,
          'loudest ten %.1f, %.1f above the whole, which stays at %.1f' % (f.ten, above, f.whole))
    check('cut', abs(by['calm_a']['seconds'] - 40) < 0.3 and abs(by['calm_a']['raw'] - 45) < 0.3, '45 seconds became %.2f' % by['calm_a']['seconds'])
    check('fight skips', 5.5 < by['fight_b']['start'] < 6.0 and 3 < by['fight_b']['end'] < 9, 'start %.1f (soft for 6), end %.1f (fades for 10)' % (by['fight_b']['start'], by['fight_b']['end']))
    e = by['close_e']
    # The last chord strikes at 20 seconds: the closing has to begin there.
    check('closing', abs(e['start'] - 20) < 0.15 and e['seconds'] - e['end'] - e['start'] <= 6.05, 'begins at %.2f (the chord strikes at 20), lasts %.1f s' % (e['start'], e['seconds'] - e['end'] - e['start']))
    check('strokes', by['big_d']['limit'] < -1 and by['big_d']['limit'] >= -MOST_LIMIT - 1.5, '%.1f dB pushed down' % by['big_d']['limit'])
    with open(os.path.join(out, 'tracks.txt'), encoding='ascii') as f:
        text = f.read()
    lines = [line for line in text.splitlines() if line and not line.startswith('#')]
    check('tracks.txt', len(lines) == 7 and 'by_hand | radio_0 | 0.8 | 1 | 2' in lines and 'boss\n' not in text.replace('fight_big, boss', ''),
          'six new lines, the line made by hand stays, the old one of calm_a went')
    run(source, table, out, ['calm_a'])
    with open(os.path.join(out, 'tracks.txt'), encoding='ascii') as f:
        again = [line for line in f.read().splitlines() if line and not line.startswith('#')]
    check('one piece alone', sorted(again) == sorted(lines), 'the other lines stay')
    print('SELF TEST ' + ('FAILED: ' + ', '.join(bad) if bad else 'OK'))
    return not bad


def main():
    args = sys.argv[sys.argv.index('--') + 1:] if '--' in sys.argv else []
    if len(args) == 2 and args[0] == '--selftest':
        return 0 if selftest(args[1]) else 1
    if len(args) < 3:
        print(__doc__)
        return 2
    made, wrong = run(args[0], args[1], args[2], args[3:])
    return 0 if made or not wrong else 1


if __name__ == '__main__':
    sys.exit(main())
