"""Writes the credits of all recorded sound: name, maker, source and licence of every piece that is really used.

    python -I sound_credits.py CREDITS.txt [--clips clips_pick.tsv mixed_folder] [--music music_pick.tsv ogg_folder] [--voices folder]

A recording is named only when a finished effect was built from it (used_*.txt of sound_mix.py), a piece of music only when its
file is there. Plain ASCII: letters the game's text files do not use are written without their marks."""
import csv
import glob
import os
import re
import sys
import unicodedata


# recordings whose own title names a product or a code: a plain title stands here instead (these makers ask for no credit)
TITLES = {'251759': 'Booming explosion, close', '155620': 'Big window pane smashed with a hammer', '192054': 'Yardstick swoosh 6', '354102': 'Small branch snapping, close up',
          '162258': '30mm gun, single shot', '182051': 'Sniper rifle shot'}


def plain(s):
    s = unicodedata.normalize('NFKD', s.replace('\u2013', '-').replace('\u2014', '-').replace('\u2019', "'").replace('\u00df', 'ss'))
    return re.sub(r'\s+', ' ', s.encode('ascii', 'ignore').decode()).strip()


def table(path):
    return csv.DictReader((l for l in open(path, encoding='utf-8') if l.strip() and not l.startswith('#')), delimiter='\t')


def main():
    a = sys.argv; opt = lambda n, i: a[a.index(n) + i] if n in a else None
    out = ['Recorded sound of the game: name, maker, source, licence.', '']
    if opt('--voices', 1):
        n = len(glob.glob(os.path.join(opt('--voices', 1), '*.ogg')))
        if n: out += ['SPEECH', '%d spoken lines, made with the free speech program Kokoro, version 1.0 (Apache License 2.0). No real person was recorded for this game.' % n, '']
    if opt('--music', 1):
        rows = [r for r in table(opt('--music', 1)) if os.path.exists(os.path.join(opt('--music', 2), r['slug'] + '.ogg'))]
        if rows: out += ['MUSIC', 'From the FreePD collection (copy in the Internet Archive, item freepd). The old site of the collection said that all its music is in the public domain. The copy in the archive names no licence itself. Pieces whose own labels said something else were left out.'] + sorted('%s, by %s' % (plain(r['title']), plain(r['author']) or 'unknown') for r in rows) + ['']
    if opt('--clips', 1):
        used = set()
        for f in glob.glob(os.path.join(opt('--clips', 2), 'used_*.txt')): used |= {l.split('\t')[0] for l in open(f, encoding='utf-8') if l.strip()}
        seen, fsd, notes = set(), [], []
        for r in table(opt('--clips', 1)):
            key = r['from'] + ' ' + r['id']
            if key in seen or key not in used: continue
            seen.add(key); (notes if r['from'] == 'notes' else fsd).append('%s, by %s (%s)' % (TITLES.get(r['id']) or plain(r['title']) or r['id'], plain(r['author']) or 'unknown', r['id']))
        if fsd: out += ['EFFECTS', 'Single recordings, each given to the public domain by its maker (CC0 1.0), found through the FSD50K collection of Fonseca, Favory, Pons, Font and Serra (the collection itself is CC BY). The number is the place on Freesound.'] + sorted(fsd, key=str.lower) + ['']
        if notes: out += ['SINGLE NOTES', 'From the VSCO 2 Community Edition orchestra (CC0 1.0).'] + sorted(notes, key=str.lower) + ['']
    open(a[1], 'w', encoding='ascii', newline='\n').write('\n'.join(out).rstrip() + '\n')
    print('credits:', len(out), 'rows')


main()
