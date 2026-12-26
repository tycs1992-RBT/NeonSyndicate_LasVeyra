"""Chooses the recordings for the effects by their title, tags, description and ratings, from the lists of the FSD50K collection.

    python -I sound_pick.py names.tsv lists_folder clips_pick.tsv [--most 300] [--hand sound_hand.txt] [--not words.txt] [--drop ids.txt]

Only recordings given to the public domain (CC0) count, and nothing made by a synthesizer. --not names a list of words that must
not be in a title (a brand, a song), --hand the list of what was chosen by hand (those kinds get exactly these), --drop a list of ids that were heard or looked at and are not wanted. Every kind of sound_sources.py gets at
least one, the ones the game needs most get more. The result is read by the downloader and by sound_mix.py, nothing is fetched here."""
import collections
import json
import os
import re
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sound_sources import SOURCES, layers_of, source_of

MADE = re.compile(r'synth|electronic|generated|8.?bit|chiptune|retro|sci.?fi|laser|robot|glitch|\bbeep|\bblip|csound|supercollider|puredata|pure data|reaktor|\bvst\b|plugin|virtual|video ?game|arcade|remix|\bloop\b.*\bbpm|\bbpm\b|vocoder|text to speech')
HOW = {'always': 8, 'often': 4, 'sometimes': 2, 'rare': 1}


def words(group):
    """'step|walk ' as a pattern: every word is the beginning of a word."""
    return re.compile(r'\b(?:%s)' % '|'.join(re.escape(w.strip()) if not w.endswith(' ') else re.escape(w.strip()) + r'\b' for w in group.split('|')))


def free(licence):
    return 'publicdomain/zero' in licence.lower() or 'cc0' in licence.lower()


def score(kind, title, tags, text):
    """How well a recording fits a kind, None when it does not."""
    groups, better, out, _ = kind
    if out and (words(out).search(title) or words(out).search(tags)): return None
    s = 0.0
    for g in groups:
        w = words(g)
        hit = 3.0 if w.search(title) else 2.0 if w.search(tags) else 1.0 if w.search(text) else 0.0
        if hit == 0.0: return None
        s += hit
    s /= len(groups)
    if better:
        w = words(better)
        s += 0.8 * min(2, len(set(w.findall(title)))) + 0.3 * min(2, len(set(w.findall(tags))))
    if out and words(out).search(text): s -= 0.7
    return s


def listed(name):
    """The rows of the text file an option names, in small letters."""
    if name not in sys.argv: return []
    return [l.strip().lower() for l in open(sys.argv[sys.argv.index(name) + 1], encoding='utf-8') if l.strip() and not l.startswith('#')]


def field(clip, *names):
    """A field of a clip whatever its exact name is ('license', 'clip license', 'License')."""
    for k, v in clip.items():
        if any(n in str(k).lower() for n in names): return v
    return ''


def sure(votes):
    """How sure the listeners were that the sound is really there: more when it stands in front, less when it only plays along."""
    each = votes.values() if isinstance(votes, dict) else [votes]
    each = [v if isinstance(v, (list, tuple)) else [v] for v in each]
    each = [sum(map(float, v)) / len(v) for v in each if v and all(isinstance(x, (int, float)) for x in v)]
    return 0.0 if not each else 0.6 if max(each) >= 0.75 else -0.6


def entries(data):
    """The clips of a list with their ids, whether the list is a table by id or a plain row of clips."""
    if isinstance(data, dict): return [(str(k), c) for k, c in data.items() if isinstance(c, dict)]
    return [(str(field(c, 'fname', 'id')), c) for c in data if isinstance(c, dict)]


def read(folder):
    """Every free, recorded clip: (from, id, title, author, licence, title, tags, text in small letters, sure)."""
    path = os.path.join(folder, 'pp_pnp_ratings_FSD50K.json')
    votes = json.load(open(path, encoding='utf-8')) if os.path.exists(path) else {}
    if not isinstance(votes, dict): votes = {}
    clips, bad, drop = [], listed('--not'), set(listed('--drop'))
    sure_ones = {i for v in by_hand().values() for i in v}
    for part in ('dev', 'eval'):
        path = os.path.join(folder, part + '_clips_info_FSD50K.json')
        if not os.path.exists(path): continue
        for k, c in entries(json.load(open(path, encoding='utf-8'))):
            name, maker, licence, tag = str(field(c, 'title')), str(field(c, 'uploader', 'user')), str(field(c, 'licen')), field(c, 'tag')
            if k in drop or not free(licence): continue
            title = re.sub(r'[_\-.]+', ' ', name).lower()
            tags = ' '.join(str(t).replace('-', ' ') for t in tag).lower() if isinstance(tag, (list, tuple)) else str(tag).lower()
            text = re.sub(r'<[^>]+>|https?://\S+', ' ', str(field(c, 'descr'))).lower()[:400]
            if (part, k) not in sure_ones and (MADE.search(title) or MADE.search(tags) or MADE.search(text) or any(b in title or b in tags for b in bad)): continue
            clips.append((part, k, name, maker, licence, title, tags, text, sure(votes.get(k, {}))))
    return clips


def need(names):
    """How much the game needs each kind: every layer counts by how often it is heard."""
    n = collections.Counter()
    for l in open(names, encoding='ascii').read().splitlines()[1:]:
        c = l.split('\t')
        for t, w in layers_of(c[9]):
            if source_of(t): n[source_of(t)] += HOW[c[7]] * min(1.0, w + 0.3)
    return n


def by_hand():
    """The kinds with a choice made by hand: kind = [(part, id)]."""
    out = {}
    for l in listed('--hand'):
        k, ids = l.split(':')
        out[k.strip()] = [({'d': 'dev', 'e': 'eval'}[i[0]], i[1:]) for i in ids.split()]
    return out


def main():
    args = sys.argv[1:4]
    most = int(sys.argv[sys.argv.index('--most') + 1]) if '--most' in sys.argv else 300
    names, folder, out = args[:3]
    clips, n, hand = read(folder), need(names), by_hand()
    known = {(c[0], c[1]): c for c in clips}
    lost = [k + ' ' + i[1] for k, v in hand.items() for i in v if i not in known]
    if lost: print('chosen by hand but not free, not recorded or not in the lists:', lost)
    print('free recordings to choose from:', len(clips))
    best = {}
    for k, kind in SOURCES.items():
        if k in hand:
            best[k] = [(9.0, known[i]) for i in hand[k] if i in known]; continue
        if not n[k]: continue
        r = []
        for c in clips:
            s = score(kind, c[5], c[6], c[7])
            if s is not None: r.append((s + c[8], c))
        r.sort(key=lambda x: (-x[0], x[1][1]))
        a, keep = collections.Counter(), []
        for s, c in r:
            if a[c[3]] >= max(2, (kind[3] + 1) // 2): continue
            a[c[3]] += 1; keep.append((s, c))
        best[k] = keep
    taken, got = {(k, j + 1): c for k in hand for j, c in enumerate(best.get(k, []))}, collections.Counter({k: len(best.get(k, [])) for k in hand})
    files = lambda: len({(c[0], c[1]) for _, c in taken.values()})
    for k in hand: best.pop(k, None)
    while files() < most:
        # who gets the next one: first everybody once, then by need divided by what is there already
        k = max((k for k in best if got[k] < min(SOURCES[k][3], len(best[k]))), key=lambda k: (got[k] == 0, n[k] ** 0.5 / (got[k] + 1)), default=None)
        if k is None: break
        s, c = best[k][got[k]]
        got[k] += 1; taken[(k, got[k])] = (s, c)
    with open(out, 'w', encoding='utf-8', newline='\n') as f:
        f.write('slug\ttake\tfrom\tid\ttitle\tauthor\tlicense\tscore\n')
        for (k, i), (s, c) in sorted(taken.items()): f.write('\t'.join([k, str(i), c[0], c[1], re.sub(r'\s+', ' ', c[2]), re.sub(r'\s+', ' ', c[3]), c[4], '%.2f' % s]) + '\n')
    print('chosen:', len(taken), 'recordings for', len(got), 'kinds, different files:', files())
    print('kinds with nothing:', [k for k in best if not best[k]] or 'none')


if __name__ == '__main__': main()
