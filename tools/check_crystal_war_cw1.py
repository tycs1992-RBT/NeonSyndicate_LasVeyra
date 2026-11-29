#!/usr/bin/env python3
"""CW1 Crystal War (Heartshard Siege) guard: exact pinned new files, the complete literal owner edits of decisions A, B
and C, a byte-frozen Game.cs, unchanged shipped quests, events, packages and project settings, no new world revision,
no dash characters in any changed text, and the keep catalog's references. Source evidence only, NOT native Unity
import, compile, play, save or visual acceptance."""
import argparse
import hashlib
import json
import re
import subprocess
from pathlib import Path

from crystal_war_lineage import ADDITIONS, BASELINE, MAX_DECISION_C_HOOKS, load_contract, replay

ROOT = Path(__file__).resolve().parents[1]
CATALOG = 'Assets/NeonSyndicate/Resources/CrystalWar/keeps_catalog.json'
FROZEN = ['Assets/NeonSyndicate/Scripts/Runtime/Core/Game.cs', 'Packages/manifest.json', 'Packages/packages-lock.json',
          'ProjectSettings/GraphicsSettings.asset', 'ProjectSettings/QualitySettings.asset', 'ProjectSettings/ProjectVersion.txt']
STRAINS = ['chainflare', 'overclock', 'event_horizon', 'mirrorskin', 'flarequartz', 'twin_roc', 'afterimage', 'tidemend']
STRAIN_FAMILY = {'chainflare': 'Ember', 'flarequartz': 'Ember', 'overclock': 'Storm', 'twin_roc': 'Storm',
                 'event_horizon': 'Void', 'afterimage': 'Void', 'mirrorskin': 'Glass', 'tidemend': 'Glass'}
KEEP_FIELDS = {'id', 'title', 'faction', 'family', 'power', 'strain', 'pylons', 'level', 'garrison', 'captain', 'turrets',
               'waveCreature', 'tributeMoney', 'tributeMaterial', 'tributeMaterialCount', 'anchors'}
ROLES = {'Rifleman', 'Rusher', 'Heavy', 'Marksman', 'Engineer'}
TEXT_SUFFIXES = ('.cs', '.md', '.json', '.py', '.txt', '.yml', '.ps1', '.cmd', '.meta', '.shader', '.c', '.h')


def git(*args, text=True):
    return subprocess.check_output(['git', *args], cwd=ROOT, text=text)


def blob(path):
    try:
        return subprocess.check_output(['git', 'show', BASELINE + ':' + path], cwd=ROOT, stderr=subprocess.DEVNULL)
    except subprocess.CalledProcessError:
        return None


def ids_in(path, pattern):
    return set(re.findall(pattern, (ROOT / path).read_text(encoding='utf-8')))


def line_changes(before, after):
    """(inserted lines, changed line pairs, removed lines) turning before into after, line by line."""
    import difflib
    b, a = before.split(b'\n'), after.split(b'\n')
    inserted, changed, removed = [], [], []
    for tag, i1, i2, j1, j2 in difflib.SequenceMatcher(None, b, a, autojunk=False).get_opcodes():
        if tag == 'insert':
            inserted += a[j1:j2]
        elif tag == 'delete':
            removed += b[i1:i2]
        elif tag == 'replace':
            pairs = list(zip(b[i1:i2], a[j1:j1 + (i2 - i1)]))
            changed += pairs
            inserted += a[j1 + (i2 - i1):j2]
            removed += b[i1 + len(pairs):i2]
    return inserted, changed, removed


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--report', type=Path, required=True)
    args = parser.parse_args()
    checks = []

    def check(name, ok, detail=''):
        checks.append({'name': name, 'passed': bool(ok), 'detail': detail})

    # 1. Every new file is exactly the reviewed one.
    for path, digest in sorted(ADDITIONS.items()):
        f = ROOT / path
        check('Exact pinned CW1 addition / ' + path, f.is_file() and hashlib.sha256(f.read_bytes()).hexdigest() == digest)
    committed = git('diff', '--name-only', '--diff-filter=A', BASELINE, '--', 'Assets').split()
    untracked = git('ls-files', '--others', '--exclude-standard', '--', 'Assets').split()
    stray = sorted(p for p in set(committed) | set(untracked) if p not in ADDITIONS and 'CrystalWar' in p)
    check('No unpinned Crystal War file under Assets', not stray, ', '.join(stray))
    for path in ADDITIONS:
        if path.endswith('.meta') or (ROOT / path).is_dir():
            continue
        check('Unity metadata beside ' + path, (ROOT / (path + '.meta')).is_file() and (path + '.meta') in ADDITIONS)

    # 2. Every edit to an inherited file is the complete literal transformation of an owner decision.
    try:
        contract = load_contract()
        check('Crystal War hook contract is the reviewed one', True)
    except (OSError, ValueError) as error:
        contract = {'paths': {}}
        check('Crystal War hook contract is the reviewed one', False, str(error))
    decision_c = 0
    for path, row in sorted(contract['paths'].items()):
        before = blob(path)
        current = (ROOT / path).read_bytes() if (ROOT / path).is_file() else b''
        expected = replay(before, row) if before is not None else None
        ok = (before is not None and hashlib.sha256(before).hexdigest() == row['before_sha256'] and expected is not None
              and hashlib.sha256(expected).hexdigest() == row['after_sha256'] and current == expected)
        check('Complete exact owner edit (decision ' + row.get('decision', '?') + ') / ' + path, ok)
        inserted, changed, removed = line_changes(before or b'', expected or b'') if ok else ([], [], [b'?'])
        decision = row.get('decision')
        # Decision A may close the previous freeze list entry with a comma; nothing else may change or go.
        commas = all(new == old + b',' for old, new in changed)
        check('Owner edit only adds lines / ' + path, ok and not removed and (not changed or (decision == 'A' and commas)),
              str(len(inserted)) + ' added, ' + str(len(changed)) + ' changed, ' + str(len(removed)) + ' removed')
        if decision == 'A':
            check('Decision A adds the CrystalWar save field or its freeze entry / ' + path,
                  any(b'CrystalWar' in line for line in inserted) and len(inserted) <= 2)
        elif decision == 'B':
            check('Decision B adds exactly one line / ' + path, len(inserted) == 1 and not changed)
        elif decision == 'C':
            decision_c += 1
            check('Decision C is one one-line hook / ' + path, len(inserted) == 1 and not changed)
        else:
            check('Owner edit names its decision / ' + path, False, str(decision))
    check('At most ' + str(MAX_DECISION_C_HOOKS) + ' decision C hooks', decision_c <= MAX_DECISION_C_HOOKS, str(decision_c))
    changed = [p for p in git('diff', '--name-only', BASELINE, '--', 'Assets').split() if blob(p) is not None]
    unexplained = sorted(p for p in changed if p not in contract['paths'])
    check('Every changed inherited Assets file is a pinned owner decision', not unexplained, ', '.join(unexplained))

    # 3. Frozen owners and content.
    for path in FROZEN:
        before = blob(path)
        check('Byte frozen since the CW1 baseline / ' + path, before is not None and (ROOT / path).read_bytes() == before)
    shipped = [p for p in git('ls-tree', '-r', '--name-only', BASELINE, '--', 'Assets/NeonSyndicate/Resources/Quests',
                              'Assets/NeonSyndicate/Resources/Events').split() if p.endswith('.json')]
    edited = [p for p in shipped if not (ROOT / p).is_file() or (ROOT / p).read_bytes() != blob(p)]
    check('Every shipped quest and event file is unchanged', not edited, ', '.join(edited))
    enum = re.search(r'enum CityRevision04O \{([^}]*)\}', (ROOT / 'Assets/NeonSyndicate/Scripts/Runtime/World/CityLayout.Rebirth04O.cs').read_text())
    check('No new world revision', enum is not None and max(int(v) for v in re.findall(r'=\s*(\d+)', enum.group(1))) == 10)
    check('Proof captures stay out of the repository', subprocess.run(['git', 'check-ignore', '-q', 'UserCaptures/CrystalWarProof/x.png'], cwd=ROOT).returncode == 0)

    # 4. No dash characters in anything this sprint touched.
    touched = sorted(set(git('diff', '--name-only', '--diff-filter=AM', BASELINE, '--').split()) | set(git('ls-files', '--others', '--exclude-standard').split()))
    dashed = [p for p in touched if p.lower().endswith(TEXT_SUFFIXES) and (ROOT / p).is_file()
              and (chr(0x2013) in (ROOT / p).read_text(encoding='utf-8', errors='replace') or chr(0x2014) in (ROOT / p).read_text(encoding='utf-8', errors='replace'))]
    check('No em dash or en dash in any added or changed text file', not dashed, ', '.join(dashed))

    # 5. The keep catalog and its references (the C# databases are read as text).
    factions = ids_in('Assets/NeonSyndicate/Scripts/Runtime/Gameplay/Factions.cs', r'Id = "([a-z_]+)"')
    species = ids_in('Assets/NeonSyndicate/Scripts/Runtime/Creatures/CreatureSpecies.cs', r'Id = "([a-z_]+)"')
    materials = ids_in('Assets/NeonSyndicate/Scripts/Runtime/Gameplay/MaterialStore.cs', r'M\("([a-z_]+)"')
    catalog = json.loads((ROOT / CATALOG).read_text(encoding='utf-8'))
    keeps = catalog.get('keeps', [])
    check('Catalog version and keep count', catalog.get('version') == 'CW1' and set(catalog) == {'version', 'keeps'} and len(keeps) == 3)
    check('Keep ids are the CW1 save contract', [k.get('id') for k in keeps] == ['keep_ember_court', 'keep_static_saints', 'keep_brass_union'])
    for k in keeps:
        kid = k.get('id', '?')
        check('Catalog fields known / ' + kid, set(k) <= KEEP_FIELDS and set(k) == KEEP_FIELDS, ', '.join(sorted(set(k) ^ KEEP_FIELDS)))
        check('Faction exists / ' + kid, k.get('faction') in factions)
        check('Strain is reserved and of the keep family / ' + kid, k.get('strain') in STRAINS and STRAIN_FAMILY[k['strain']] == k.get('family'))
        check('Wave creature exists / ' + kid, not k.get('waveCreature') or k.get('waveCreature') in species)
        check('Tribute material exists / ' + kid, k.get('tributeMaterialCount', 0) == 0 or k.get('tributeMaterial') in materials)
        check('Garrison roles / ' + kid, all(g.get('role') in ROLES and 1 <= g.get('count', 0) <= 4 for g in k.get('garrison', [])))
        check('Anchors in the outskirts band / ' + kid, all(max(abs(a['x']), abs(a['z'])) > 1070 and abs(a['x']) < 1510 and abs(a['z']) < 1510 for a in k.get('anchors', [])))
    check('Every keep has its own faction and Strain', len({k.get('faction') for k in keeps}) == len(keeps) and len({k.get('strain') for k in keeps}) == len(keeps))

    report = {'scope': __doc__, 'baseline': BASELINE, 'head': git('rev-parse', 'HEAD').strip(), 'passed': sum(c['passed'] for c in checks),
              'total': len(checks), 'checks': checks, 'native_unity': 'NOT RUN'}
    args.report.parent.mkdir(parents=True, exist_ok=True)
    args.report.write_text(json.dumps(report, indent=2) + '\n')
    print(json.dumps({'passed': report['passed'], 'total': report['total'], 'failed': [c['name'] for c in checks if not c['passed']]}))
    return int(report['passed'] != report['total'])


if __name__ == '__main__':
    raise SystemExit(main())
