"""Writes Effects/words.txt: what every sound and every piece of music is for, in plain words, for the settings page "Sounds".

    python -I sound_words.py names.tsv Resources/Sound/Effects/index.txt Resources/Sound/Music/tracks.txt Resources/Sound/Effects/words.txt

A row is a name, a tab and the words. All versions of a sound (step_1, step_2 ...) share one row; when they are for different
things, the words they have in common stay. The words come from the column what_for of names.tsv, without the remarks that
were only for the sound design."""
import csv
import os
import re
import sys

NOTES = re.compile(r'\s*\((?:[^)]*\b(?:loop|made one|gone while|by ear|beep|nags|different ones|at most every|soft signal|places in the game)\b[^)]*)\)')
PLACES = [('title', 'on the title screen'), ('fight_big', 'in a big fight'), ('fight', 'in a fight'), ('boss', 'against a boss'), ('breach', 'in a breach'), ('home', 'at home'), ('veil', 'in the Veil'),
          ('underheart', 'in the Underheart'), ('frost', 'in the Frostline'), ('strip', 'on the Strip'), ('wilds', 'in the wilds'), ('day', 'by day'), ('night', 'by night'), ('defeat', 'after a defeat'),
          ('street_0', 'behind the door of a club')]
SPECIAL = {'step': 'Footsteps on every ground', 'phonering_loop': 'A phone rings at the roadside', 'footstep': 'A plain step', 'caralarm': 'The alarm of a car', 'siren': 'The siren of the watch',
           'sirenyelp': 'The siren of the watch, fast', 'place_matter': 'Stone, metal, ice or fire answers his touch', 'arm_shatter': 'The crystal shield on his arm breaks'}
SIMPLER = [(r'^plain (punch|swing) when .*', r'a plain \1'), (r'^gun of the maker (\w+), extra layer', r'gun by \1, an extra sound'), (r'^shot of the maker (\w+), own layer', r'shot of a gun by \1'),
           (r'(heavy|light) blow of a family lands', r'\1 blow with crystal power lands'), (r'special move or burst of a family', 'special move or burst'), (r'^the own tone of', 'the tone of'),
           (r'^that does not go now', 'not possible now')]


def family(slug):
    """The name all versions of a sound share, the same rule as SoundMemory.Family in the game."""
    slug = re.sub(r'(_+\d+)+$', '', slug)
    return re.sub(r'(?<=[a-z])\d+$', '', slug) if '_' in slug else slug


def plain(text):
    s = NOTES.sub('', text)
    s = re.sub(r',?\s*take \d+ of \d+', '', s)
    s = re.sub(r', family (Ember|Storm|Void|Glass)\b', r', \1', s)
    for a, b in SIMPLER: s = re.sub(a, b, s)
    return re.sub(r'\s+', ' ', s).strip(' ,;')


def common(texts):
    """What several descriptions have in common at their beginning, whole parts only."""
    parts = [re.split(r'(?<=[,:])\s', t) for t in texts]; n = 0
    while all(len(p) > n for p in parts) and len({p[n].rstrip(',:') for p in parts}) == 1: n += 1
    return ' '.join(parts[0][:n]).rstrip(',: ') if n else texts[0]


def main():
    names, index, tracks, out = sys.argv[1:5]
    listed = [l.split()[0] for l in open(index, encoding='utf-8') if l.strip() and l[0] != '#']
    what = {r['slug']: r['what_for'] for r in csv.DictReader(open(names, encoding='utf-8'), delimiter='\t')}
    groups = {}
    for slug in listed + ['heartbeat']:
        if slug in what: groups.setdefault(family(slug), []).append(plain(what[slug]))
    rows = {}
    for f, texts in groups.items():
        s = SPECIAL.get(f) or (common(texts) if len(set(texts)) > 1 else texts[0]); rows[f] = s[0].upper() + s[1:]
    for line in open(tracks, encoding='utf-8'):
        part = [p.strip() for p in line.split('|')]
        if line[0] == '#' or len(part) < 2: continue
        roles = re.split(r'[\s,]+', part[1]); where = [w for r, w in PLACES if r in roles][:2]
        if any(r.startswith('radio_') for r in roles): where.append('on the radio')
        # the titles and the composers stand in CREDITS.txt; here the place tells more
        rows['music:' + part[0]] = 'Music %s, piece %s' % (' and '.join(where[:2]), part[0].split('_')[-1])
    text = '# What every sound is for, in plain words, for the settings page "Sounds". Written by tools/sound/sound_words.py: name, tab, words.\n'
    text += ''.join('%s\t%s\n' % (k, rows[k]) for k in sorted(rows))
    bad = sorted({c for c in text if ord(c) > 126 or (ord(c) < 32 and c not in '\n\t')})
    if bad: sys.exit('not plain ASCII: %r' % bad)
    with open(out, 'w', encoding='ascii', newline='\n') as f: f.write(text)
    long = sorted(rows.values(), key=len)[-3:]
    print('%s: %d rows, %d KB, longest %d: %s' % (os.path.basename(out), len(rows), len(text) // 1024, len(long[-1]), long)); twice = {}
    for k, v in rows.items(): twice.setdefault(v, []).append(k)
    print('the same words for several:', [(v, k) for v, k in twice.items() if len(k) > 1][:60])


main()
