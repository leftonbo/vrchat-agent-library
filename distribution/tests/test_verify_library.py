"""Regression checks for lost references, invalid provenance and silent import drift."""
import json
from pathlib import Path
import re
import shutil
import sys
import tempfile
import unittest
import yaml

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / 'distribution/scripts'))
import verify_library as verifier


class VerificationTests(unittest.TestCase):
    def setUp(self):
        self.tmp = tempfile.TemporaryDirectory()
        self.addCleanup(self.tmp.cleanup)
        self.root = Path(self.tmp.name) / 'library'
        shutil.copytree(ROOT, self.root, ignore=shutil.ignore_patterns('.git', 'LocalOnly', 'work', '.venv', 'venv', '.vscode', '.idea', '__pycache__'))

    def rewrite_frontmatter(self, path, updates):
        text = path.read_text(encoding='utf-8')
        match = re.match(r'^---\n(.*?)\n---\n', text, re.S)
        front = yaml.safe_load(match[1])
        front.update(updates)
        path.write_text('---\n' + yaml.safe_dump(front, sort_keys=False) + '---\n' + text[match.end():], encoding='utf-8')

    def test_local_report_does_not_affect_shared_validation(self):
        report = self.root / 'LocalOnly/reviews/machine-note.md'
        report.parent.mkdir(parents=True)
        report.write_text('[local machine only](missing-file.md)', encoding='utf-8')
        self.assertTrue(verifier.validate(self.root)['passed'])

    def test_declared_revisions_pass(self):
        self.assertTrue(verifier.validate(self.root)['passed'])

    def test_undeclared_import_change_is_rejected(self):
        baseline = json.loads((self.root / 'docs/import-manifest.json').read_text(encoding='utf-8'))
        ledger = json.loads((self.root / 'docs/import-revisions.json').read_text(encoding='utf-8'))
        revised = {entry['path'] for entry in ledger['revisions']}
        path = self.root / next(entry['path'] for entry in baseline['files'] if entry['path'] not in revised)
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
        self.rewrite_frontmatter(path, {'source_ids': ['MISSING-SOURCE']})
        self.assertTrue(any('Unknown source MISSING-SOURCE' in p for p in verifier.validate(self.root)['problems']))

    def test_reference_without_route_is_rejected(self):
        path = self.root / 'skills/vrchat-world-troubleshooting/references/orphan.md'
        path.write_text('# Orphan\n', encoding='utf-8')
        self.assertTrue(any('Reference not routed' in p for p in verifier.validate(self.root)['problems']))

    def test_missing_listed_skill_is_rejected(self):
        (self.root / 'skills/udon-performance-reference/SKILL.md').unlink()
        self.assertTrue(any('Broken/outside link' in p for p in verifier.validate(self.root)['problems']))

    def test_single_skill_has_no_undistributed_link(self):
        entry = self.root / 'skills/udon-performance-reference/SKILL.md'
        entry.write_text(entry.read_text(encoding='utf-8') + '\n[Other](../udonsharp-authoring/SKILL.md)\n', encoding='utf-8')
        self.assertTrue(any('Outside skill payload' in p for p in verifier.validate(self.root)['problems']))

    def test_lightweight_reference_does_not_require_runtime_metadata(self):
        skill = self.root / 'skills/udon-performance-reference'
        reference = skill / 'references/example.md'
        reference.write_text('---\ncreated_at: "2026-10-25"\nupdated_at: "2026-10-25"\nsource_ids:\n- LAB-MEMBER\n---\n\n# Example procedure\n', encoding='utf-8')
        entry = skill / 'SKILL.md'
        entry.write_text(entry.read_text(encoding='utf-8') + '\n[Example](references/example.md)\n', encoding='utf-8')
        self.assertTrue(verifier.validate(self.root)['passed'])

    def test_runtime_metadata_in_consumer_reference_is_rejected(self):
        path = self.root / 'skills/udon-performance-reference/references/interdata-t174.md'
        self.rewrite_frontmatter(path, {'runtime_revalidated': False})
        self.assertTrue(any('Evidence metadata belongs in source records' in p for p in verifier.validate(self.root)['problems']))

    def test_malformed_source_ids_are_rejected(self):
        path = self.root / 'skills/udon-performance-reference/references/interdata-t174.md'
        self.rewrite_frontmatter(path, {'source_ids': 'LAB-INTERDATA'})
        self.assertTrue(any('source_ids must be a nonempty string list' in p for p in verifier.validate(self.root)['problems']))

    def test_migrated_evidence_cannot_silently_change(self):
        registry = json.loads((self.root / 'docs/sources.json').read_text(encoding='utf-8'))
        archive = self.root / registry['reference_evidence'][0]['record']
        archive.write_bytes(archive.read_bytes() + b'\nUnexpected historical edit\n')
        self.assertTrue(any('Evidence archive hash mismatch' in p for p in verifier.validate(self.root)['problems']))

    def test_exported_evidence_cannot_claim_a_new_runtime_test(self):
        path = self.root / 'docs/sources.json'
        registry = json.loads(path.read_text(encoding='utf-8'))
        registry['reference_evidence'][0]['metadata']['runtime_revalidated'] = True
        path.write_text(json.dumps(registry), encoding='utf-8')
        self.assertTrue(any('Evidence metadata differs from archive' in p for p in verifier.validate(self.root)['problems']))

    def test_missing_evidence_archive_is_rejected(self):
        registry = json.loads((self.root / 'docs/sources.json').read_text(encoding='utf-8'))
        (self.root / registry['reference_evidence'][0]['record']).unlink()
        self.assertTrue(any('Missing evidence record' in p for p in verifier.validate(self.root)['problems']))

    def test_plan_exports_history_without_putting_archives_in_skills(self):
        plan = verifier.make_plan(self.root, 'none')
        source = next(item for item in plan['files'] if item['kind'] == 'provenance')
        registry = json.loads((self.root / source['source']).read_text(encoding='utf-8'))
        records = registry['reference_evidence']
        self.assertTrue(records)
        self.assertTrue(all(record['metadata']['runtime_revalidated'] is False for record in records))
        self.assertTrue(all(record['metadata']['execution_layer'] for record in records))
        self.assertFalse(any(item['source'].startswith('docs/evidence/') for item in plan['files']))


if __name__ == '__main__':
    unittest.main()
