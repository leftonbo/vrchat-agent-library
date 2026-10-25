"""Conservative review aid; findings require review, not blanket deletion of copy calls."""
import argparse
import json
from pathlib import Path
import re


def scan(root: Path):
    findings = []
    for path in sorted(root.rglob("*.cs")):
        if "Editor" not in path.parts or "LocalOnly" in path.parts:
            continue
        for number, line in enumerate(path.read_text(encoding="utf-8-sig").splitlines(), 1):
            code = line.split("//", 1)[0]
            if re.search(r"\b(CopyProxyToUdon|CopyUdonToProxy|ApplyProxyModifications|UpdateProxy)\s*\(", code):
                findings.append({"path": str(path), "line": number, "kind": "review_copy",
                                 "message": "Review execution context. Edit-mode authoring must edit the C# proxy directly; runtime/build/official migration calls can be valid."})
            if re.search(r"\.SyncMethod\s*(?:[=;,)])", code):
                findings.append({"path": str(path), "line": number, "kind": "review_sync",
                                 "message": "SyncMethod getter writes Unknown; setter changes siblings. Audit via SerializedObject raw _syncMethod."})
    return findings


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument("root", type=Path)
    args = parser.parse_args()
    print(json.dumps({"reviewRequired": scan(args.root), "staticOnly": True}, ensure_ascii=False, indent=2))
