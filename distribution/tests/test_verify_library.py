"""Regression checks for lost references, invalid provenance and silent import drift."""
import json
from pathlib import Path
import shutil
import sys
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'distribution/scripts'))
import verify_library as verifier


class VerificationTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name) / 'library'
        shutil.copytree(ROOT, self.root, ignore=shutil.ignore_patterns('.git', 'LocalOnly', 'work', '.venv', 'venv', '.vscode', '.idea', '__pycache__'))

    def test_local_report_does_not_affect_shared_validation(self):
        report = self.root / 'LocalOnly/reviews/machine-note.md'
        report.parent.mkdir(parents=True)
        report.write_text('[local machine only](missing-file.md)', encoding='utf-8')
        self.assertTrue(verifier.validate(self.root)['passed'])

    def test_declared_revisions_pass(self):
        self.assertTrue(verifier.validate(self.root)['passed'])

    def test_undeclared_import_change_is_rejected(self):
        path = self.root / 'skills/udonsharp-authoring/assets/Editor/UdonSharpAuthoring.cs'
        path.write_bytes(path.read_bytes() + b'\n// unexpected change\n')
        self.assertTrue(any('Undeclared imported' in p for p in verifier.validate(self.root)['problems']))

    def test_stale_declared_revision_is_rejected(self):
        path = self.root / 'docs/import-revisions.json'
        data = json.loads(path.read_text(encoding='utf-8'))
        data['revisions'][0]['current_normalized_sha256'] = '0' * 64
        path.write_text(json.dumps(data), encoding='utf-8')
        self.assertTrue(any('Invalid/stale' in p for p in verifier.validate(self.root)['problems']))

    def test_multiline_unknown_source_is_rejected(self):
        path = self.root / 'skills/udon-performance-reference/references/interdata-t174.md'
        text = path.read_text(encoding='utf-8').replace('source_ids: ["LAB-INTERDATA"]', 'source_ids:\n  - MISSING-SOURCE')
        path.write_text(text, encoding='utf-8')
        self.assertTrue(any('Unknown source MISSING-SOURCE' in p for p in verifier.validate(self.root)['problems']))

    def test_reference_without_route_is_rejected(self):
        path = self.root / 'skills/vrchat-world-troubleshooting/references/orphan.md'
        path.write_text('# Orphan\n', encoding='utf-8')
        self.assertTrue(any('Reference not routed' in p for p in verifier.validate(self.root)['problems']))

    def test_missing_sibling_skill_is_rejected(self):
        (self.root / 'skills/udon-performance-reference/SKILL.md').unlink()
        self.assertTrue(any('Broken/outside link' in p for p in verifier.validate(self.root)['problems']))


if __name__ == '__main__':
    unittest.main()
