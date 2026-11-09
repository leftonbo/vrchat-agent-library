import importlib.util
from pathlib import Path
import tempfile
import unittest

spec = importlib.util.spec_from_file_location("scan", Path(__file__).parents[1] / "scripts/check_editor_sources.py")
scan = importlib.util.module_from_spec(spec)
spec.loader.exec_module(scan)


class SourceScanTests(unittest.TestCase):
    def test_missing_source_is_not_a_clean_audit(self):
        with tempfile.TemporaryDirectory() as folder, self.assertRaises(NotADirectoryError):
            scan.scan(Path(folder) / "missing")

    def test_context_is_reviewed_not_assumed(self):
        with tempfile.TemporaryDirectory() as folder:
            root = Path(folder)
            (root / "Editor/LocalOnly").mkdir(parents=True)
            (root / "Editor/tool.cs").write_text("// CopyProxyToUdon(x);\nif (EditorApplication.isPlaying) CopyProxyToUdon(x);\nvar sync = b.SyncMethod;\n")
            (root / "Runtime.cs").write_text("CopyProxyToUdon(x);")
            (root / "Editor/LocalOnly/test.cs").write_text("CopyProxyToUdon(x);")
            findings = scan.scan(root)
            self.assertEqual([f["kind"] for f in findings], ["review_copy", "review_sync"])
            self.assertEqual([f["line"] for f in findings], [2, 3])


if __name__ == "__main__":
    unittest.main()
