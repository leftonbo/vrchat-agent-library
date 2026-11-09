"""Conservative review aid; findings require review, not blanket deletion of copy calls."""
import argparse
import json
from pathlib import Path
import re


def scan(root: Path):
    if not root.is_dir():
        raise NotADirectoryError(f"Expected an existing source directory: {root}")
    findings = []
    for path in sorted(root.rglob("*.cs")):
        if "Editor" not in path.parts or "LocalOnly" in path.parts:
            continue
        for number, line in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
            code = line.split("//", 1)[0]
            if re.search(r"\b(CopyProxyToUdon|CopyUdonToProxy|ApplyProxyModifications|UpdateProxy)\s*\(", code):
                findings.append({"path": str(path), "line": number, "kind": "review_copy",
                                 "message": "Review execution context. In integrated UdonSharp 1.x, edit serialized fields on the C# component. Check Play, build or migration context before changing copy calls."})
            if re.search(r"\.SyncMethod\s*(?:[=;,)])", code):
                findings.append({"path": str(path), "line": number, "kind": "review_sync",
                                 "message": "SDK 3.10.6 can resolve Unknown on read or change siblings on write. Check the installed implementation for a read-only audit."})
    return findings


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    args = parser.parse_args()
    print(json.dumps({"reviewRequired": scan(args.root), "staticOnly": True}, ensure_ascii=False, indent=2))
