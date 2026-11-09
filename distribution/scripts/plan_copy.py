"""Read-only source inventory for skills and optional distribution attachments. Standard library only."""
import argparse
import hashlib
import json
from pathlib import Path, PurePosixPath
import subprocess


ROOT = Path(__file__).resolve().parents[2]


def contained(root, relative):
    """Validate both portable syntax and resolved containment (including symlinks)."""
    if not isinstance(relative, str) or not relative or '\\' in relative or ':' in relative:
        raise ValueError(f'Invalid relative path: {relative!r}')
    path = PurePosixPath(relative)
    if path.is_absolute() or any(p in ('', '.', '..') for p in relative.split('/')):
        raise ValueError(f'Escaping or ambiguous path: {relative!r}')
    result = (root / relative).resolve()
    if not result.is_relative_to(root.resolve()):
        raise ValueError(f'Path escapes root: {relative!r}')
    return result


def normalized_hash(path):
    # All current payloads are UTF-8 text. Reject undeclared binary payloads.
    raw = path.read_bytes()
    raw.decode('utf-8')
    return hashlib.sha256(raw.replace(b'\r\n', b'\n')).hexdigest()


def make_plan(root=ROOT, profile='none'):
    root = root.resolve()
    manifest = json.loads((root / 'distribution/manifest.json').read_text(encoding='utf-8'))
    if profile not in manifest['profiles']:
        raise ValueError(f'Unknown profile: {profile}')
    entries = []
    targets = set()

    def add(source, target, kind):
        source_path = contained(root, source)
        contained(root, target)  # Validate target syntax; no target directory is touched.
        if target.casefold() in targets:
            raise ValueError(f'Duplicate target: {target}')
        targets.add(target.casefold())
        entries.append(dict(source=source, target=target, kind=kind, sha256=normalized_hash(source_path)))

    for skill in manifest['skills']:
        folder = contained(root, skill['source'])
        if not (folder / 'SKILL.md').is_file():
            raise ValueError(f'Missing skill: {skill["name"]}')
        for path in sorted(folder.rglob('*')):
            if not path.is_file():
                continue
            rel = path.relative_to(folder)
            if any(part in manifest['exclude'] for part in rel.parts) or path.suffix in manifest['exclude']:
                continue
            add(path.relative_to(root).as_posix(), skill['target'] + '/' + rel.as_posix(), 'skill')
    for item in manifest['profiles'][profile]:
        add(item['source'], item['target'], 'editor-tool')
    provenance = manifest['provenance_export']
    add(provenance['source'], provenance['target'], 'provenance')
    states = [skill['target'] + '/' + manifest['state_filename'] for skill in manifest['skills']]
    for state in states:
        contained(root, state)
    try:
        commit = subprocess.check_output(['git', '-C', str(root), 'rev-parse', '--verify', 'HEAD'], text=True, stderr=subprocess.DEVNULL).strip()
        dirty = bool(subprocess.check_output(['git', '-C', str(root), 'status', '--porcelain=v1'], text=True))
    except (subprocess.CalledProcessError, FileNotFoundError):
        commit, dirty = None, True
    return dict(library=manifest['library'], candidate_version=manifest['candidate_version'], source_commit=commit,
                source_dirty=dirty, releasable=bool(commit and not dirty and manifest['state'] == 'released'),
                deployment_implemented=manifest['deployment_implemented'], profile=profile, hash_policy='sha256-crlf-to-lf-v1', files=entries,
                state_targets=states)


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--profile', choices=['none', 'core', 'core-with-unityskills'], default='none')
    args = parser.parse_args()
    print(json.dumps(make_plan(profile=args.profile), ensure_ascii=False, indent=2))
