"""Evens out how loud the packed effects are and writes the result into Effects/levels.txt.

    python -I sound_even.py <folder with the mixed wav files> Resources/Sound/Effects/levels.txt [write]

Measured is the loudest fifth of a second of every sound, weighted like hearing (all takes together, times its level so far).
Two rules, and both only turn down:
1. The four crystal families of one kind of sound (battle_tell_ember, _storm, _void, _glass) are about equally loud: none
   stands more than 1.5 decibels over the middle of the four.
2. Nothing is louder than the ceiling of its kind: -12 for ordinary sounds, -9 for the few big ones (an explosion, a boss).
A factor that was set by hand stays in the list and is only turned down further where a rule asks for it."""
import math
import os
import re
import sys
import wave

import numpy as np

OVER_THE_FOUR, MOST, MOST_BIG, LEAST = 1.5, -12.0, -9.0, 0.25
BIG = re.compile(r'^(explosion|thunder|rain_thunder|boss_show_|horde_boss_|breach_(roar|open|close|boss)|crystal_war_(alarm|shatter|domeshatter|horizonboom|claim)|home_(horn|gatebreak|turretdown|wardfall)|creature_(roar|howl)|strain_twinroc|fusion_|hand_(pound|clapgreat|slam)|arm_(slam|bigbolt))')
HEAD = '# from here on: turned down by tools/sound/sound_even.py, so that the four families and all signals are evenly loud\n'


def loud(path):
    with wave.open(path, 'rb') as w:
        rate = w.getframerate()
        x = np.frombuffer(w.readframes(w.getnframes()), '<i2').astype(np.float64) / 32768
    f = np.fft.rfftfreq(len(x), 1 / rate)
    shelf = 1 + 0.585 * (f / 1681.0) ** 2 / (1 + (f / 1681.0) ** 2)
    y = np.fft.irfft(np.fft.rfft(x) * shelf * (f / 38.0) ** 2 / (1 + (f / 38.0) ** 2), len(x))
    n = int(0.2 * rate)
    c = np.concatenate([[0], np.cumsum(y * y)])
    return 10 * math.log10((np.max(c[n:] - c[:-n]) if len(y) > n else c[-1]) / n + 1e-9)


def main():
    folder, levels = sys.argv[1], sys.argv[2]
    lines = open(levels, encoding='utf-8').read().split('\n')
    if HEAD.strip() in lines: sys.exit('levels.txt was evened already; take its section out first')
    level = {}
    for i, l in enumerate(lines):
        p = l.split('#')[0].split()
        if len(p) >= 2:
            try: level[p[0]] = (float(p[1]), i)
            except ValueError: pass
    takes = {}
    for f in sorted(os.listdir(folder)):
        if f.endswith('.wav'): takes.setdefault(re.sub(r'__\d+$', '', f[:-4]), []).append(loud(os.path.join(folder, f)))
    now = {k: 10 * math.log10(sum(10 ** (v / 10) for v in vs) / len(vs)) + 20 * math.log10(max(0.001, level[k][0] if k in level else 1.0)) for k, vs in takes.items()}
    want = dict(now)
    sets = {}
    for k in now:
        m = re.match(r'^(.*)_(ember|storm|void|glass)$', k)
        if m: sets.setdefault(m.group(1), []).append(k)
    for ks in sets.values():
        if len(ks) != 4: continue
        middle = sorted(now[k] for k in ks)
        top = (middle[1] + middle[2]) / 2 + OVER_THE_FOUR
        for k in ks: want[k] = min(want[k], top)
    for k in want: want[k] = min(want[k], MOST_BIG if BIG.match(k) else MOST)
    new, changed = [], 0
    for k in sorted(want):
        down = want[k] - now[k]
        if down > -0.4: continue
        factor = max(LEAST, (level[k][0] if k in level else 1.0) * 10 ** (down / 20)); changed += 1
        if k in level: lines[level[k][1]] = re.sub(r'^(\s*\S+\s+)\S+', lambda m: m.group(1) + '%.2f' % factor, lines[level[k][1]])
        else: new.append('%s\t%.2f' % (k, factor))
        now[k] += 20 * math.log10(factor / (level[k][0] if k in level else 1.0))
    v = sorted(now.values())
    spread = [max(now[k] for k in ks) - min(now[k] for k in ks) for ks in sets.values() if len(ks) == 4]
    print('%d of %d turned down; middle %.1f dB, loudest tenth over %.1f, loudest %.1f; between the four families now %.1f at the middle, %.1f at most'
          % (changed, len(now), v[len(v) // 2], v[int(len(v) * 0.9)], v[-1], sorted(spread)[len(spread) // 2], max(spread)))
    if 'write' in sys.argv[3:]:
        text = '\n'.join(lines).rstrip('\n') + '\n' + HEAD + '\n'.join(new) + '\n'
        open(levels, 'w', encoding='utf-8', newline='\n').write(text)
        print('written:', len(new), 'new rows')
    else: print('\n'.join(new[:400]))


main()
