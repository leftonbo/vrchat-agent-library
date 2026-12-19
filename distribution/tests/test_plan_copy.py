"""Path/manifest safety checks for the read-only planner, without consumer writes."""
import importlib.util
import json
from pathlib import Path
import tempfile
import unittest

ROOT = Path(__file__).resolve().parents[2]
spec = importlib.util.spec_from_file_location('plan_copy', ROOT / 'distribution/scripts/plan_copy.py')
planner = importlib.util.module_from_spec(spec)
spec.loader.exec_module(planner)


class PlanTests(unittest.TestCase):
    def test_rejects_escaping_and_windows_absolute_paths(self):
        for value in ('../outside', '/outside', 'C:/outside', 'a/../b', 'a\\b', 'a//b'):
            with self.subTest(value=value), self.assertRaises(ValueError):
                planner.contained(ROOT, value)

    def test_profiles_only_add_declared_editor_files(self):
        base = planner.make_plan(profile='none')
        core = planner.make_plan(profile='core')
        full = planner.make_plan(profile='core-with-unityskills')
        self.assertEqual(len(core['files']) - len(base['files']), 2)
        self.assertEqual(len(full['files']) - len(base['files']), 3)
        self.assertFalse(base['releasable'])
        self.assertTrue(base['deployment_implemented'])
        self.assertIn('.agents/skills/vrchat-world-verification/install-state.json', base['state_targets'])
        self.assertEqual(len(base['state_targets']), len(json.loads(
            (ROOT / 'distribution/manifest.json').read_text(encoding='utf-8'))['skills']))

    def test_duplicate_targets_fail_before_plan_is_returned(self):
        with tempfile.TemporaryDirectory() as tmp:
            root = Path(tmp)
            (root / 'distribution').mkdir()
            (root / 'skills/example').mkdir(parents=True)
            (root / 'skills/example/SKILL.md').write_text('example', encoding='utf-8')
            skill = dict(name='example', source='skills/example', target='.agents/skills/example')
            manifest = dict(skills=[skill, skill], profiles={'core': []}, exclude=[])
            (root / 'distribution/manifest.json').write_text(json.dumps(manifest), encoding='utf-8')
            with self.assertRaisesRegex(ValueError, 'Duplicate target'):
                planner.make_plan(root, 'core')


if __name__ == '__main__':
    unittest.main()
