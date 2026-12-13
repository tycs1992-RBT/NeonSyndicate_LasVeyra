"""Mutation regressions for the Crystal War lineage: only the complete exact reviewed edit replays to the original,
and every pinned addition is exact. No Unity execution."""
import hashlib
import subprocess
import tempfile
import unittest
from pathlib import Path

import crystal_war_lineage as lineage

ROOT = Path(__file__).resolve().parents[1]


class ReplayTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(prefix='cw1-lineage-')
        self.root = Path(self.temp.name)
        self.git('init', '-q')
        self.git('config', 'user.name', 'Guard regression')
        self.git('config', 'user.email', 'guard@example.invalid')
        self.path = 'Assets/Owner.cs'
        self.before = b'class Owner\n{\n    void Boot()\n    {\n        Step("Wilds");\n    }\n}\n'
        (self.root / 'Assets').mkdir()
        (self.root / self.path).write_bytes(self.before)
        self.git('add', '.')
        self.git('commit', '-qm', 'baseline')
        self.base = self.git('rev-parse', 'HEAD').strip()
        self.edit = {'before': '        Step("Wilds");\n', 'after': '        Step("Wilds");\n        Step("Crystal war");\n'}
        self.after = self.before.replace(self.edit['before'].encode(), self.edit['after'].encode())
        self.contract = {'baseline': self.base, 'paths': {self.path: {
            'before_sha256': hashlib.sha256(self.before).hexdigest(), 'after_sha256': hashlib.sha256(self.after).hexdigest(),
            'edits': [self.edit], 'decision': 'B'}}}

    def tearDown(self):
        self.temp.cleanup()

    def git(self, *args):
        return subprocess.check_output(['git', *args], cwd=self.root, text=True)

    def view(self, current):
        return lineage.original_view(self.root, self.path, current, self.contract, self.base)

    def test_the_complete_exact_edit_replays_to_the_original(self):
        self.assertEqual(self.view(self.after), self.before)

    def test_an_extra_edit_stays_visible(self):
        self.assertEqual(self.view(self.after + b'// unreviewed\n'), self.after + b'// unreviewed\n')

    def test_a_partial_edit_stays_visible(self):
        partial = self.before.replace(b'        Step("Wilds");\n', b'        Step("Wilds");\n        Step("Crystal");\n')
        self.assertEqual(self.view(partial), partial)

    def test_an_unlisted_path_is_never_normalized(self):
        self.assertEqual(lineage.original_view(self.root, 'Assets/Other.cs', self.after, self.contract, self.base), self.after)

    def test_a_changed_baseline_is_never_normalized(self):
        row = dict(self.contract['paths'][self.path])
        row['before_sha256'] = '0' * 64
        contract = {'baseline': self.base, 'paths': {self.path: row}}
        self.assertEqual(lineage.original_view(self.root, self.path, self.after, contract, self.base), self.after)

    def test_a_literal_that_is_not_unique_refuses_to_replay(self):
        self.assertIsNone(lineage.replay(b'a\na\n', {'edits': [{'before': 'a\n', 'after': 'b\n'}]}))
        self.assertIsNone(lineage.replay(b'a\n', {'edits': [{'before': '', 'after': 'b\n'}]}))

    def test_a_forged_contract_is_refused(self):
        forged = self.root / 'forged.json'
        forged.write_text('{"baseline": "' + lineage.BASELINE + '", "paths": {}}')
        with self.assertRaises(ValueError):
            lineage.load_contract(forged)


class RealTreeTests(unittest.TestCase):
    def test_the_shipped_contract_loads(self):
        data = lineage.load_contract()
        self.assertEqual(data['baseline'], lineage.BASELINE)

    def test_every_pinned_addition_is_exact(self):
        self.assertTrue(lineage.ADDITIONS)
        for path, digest in lineage.ADDITIONS.items():
            with self.subTest(path=path):
                self.assertEqual(hashlib.sha256((ROOT / path).read_bytes()).hexdigest(), digest)

    def test_a_changed_addition_would_not_match(self):
        path = sorted(p for p in lineage.ADDITIONS if p.endswith('.cs'))[0]
        changed = (ROOT / path).read_bytes() + b'// unreviewed\n'
        self.assertNotEqual(hashlib.sha256(changed).hexdigest(), lineage.ADDITIONS[path])

    def test_additions_are_split_cleanly(self):
        self.assertEqual(set(lineage.sources()) | set(lineage.non_sources()), set(lineage.ADDITIONS))
        self.assertTrue(all(p.startswith('Assets/') for p in lineage.ADDITIONS))


if __name__ == '__main__':
    unittest.main()
