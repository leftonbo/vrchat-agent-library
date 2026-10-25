"""Static structure/provenance/link validation; does not install or execute Unity code."""
import hashlib
import json
from pathlib import Path
import re
import sys
from urllib.parse import unquote, urlsplit
import yaml

from plan_copy import ROOT, make_plan, contained


def check_imports(root, baseline):
    """Keep initial evidence immutable; accept only explicitly declared current revisions."""
    problems = []
    ledger = json.loads((root / 'docs/import-revisions.json').read_text(encoding='utf-8'))
    entries = ledger['revisions']
    revisions = {item['path']: item for item in entries}
    if len(entries) != len(revisions):
        problems.append('Duplicate import revision paths')
    originals = {item['path']: item for item in baseline['files']}
    for path in revisions.keys() - originals.keys():
        problems.append(f'Revision is not an imported file: {path}')
    for name, record in originals.items():
        path = contained(root, name)
        if not path.is_file():
            problems.append(f'Missing imported file: {name}')
            continue
        current = hashlib.sha256(path.read_bytes().replace(b'\r\n', b'\n')).hexdigest()
        revision = revisions.get(name)
        if revision:
            if (revision.get('baseline_normalized_sha256') != record['normalized_sha256']
                    or revision.get('current_normalized_sha256') != current
                    or not revision.get('reason', '').strip() or not revision.get('changed_at')
                    or current == record['normalized_sha256']):
                problems.append(f'Invalid/stale import revision: {name}')
        elif current != record['normalized_sha256']:
            problems.append(f'Undeclared imported content change: {name}')
    return problems


def validate(root=ROOT):
    root = root.resolve()
    problems = []
    checked_links = 0
    registry = json.loads((root / 'docs/sources.json').read_text(encoding='utf-8'))
    ids = [s['id'] for s in registry['sources']]
    if len(ids) != len(set(ids)):
        problems.append('Duplicate source IDs')
    for source in registry['sources']:
        if source['kind'] == 'local-git-snapshot':
            if not re.fullmatch(r'[0-9a-f]{40}', source['snapshot_commit']):
                problems.append(f'Invalid source commit: {source["id"]}')
            for record in source['files']:
                try:
                    contained(root, record['path'])
                except ValueError as exc:
                    problems.append(str(exc))
                if not re.fullmatch(r'[0-9a-f]{64}', record['sha256']):
                    problems.append(f'Invalid hash: {source["id"]}')
    baseline = json.loads((root / 'docs/import-manifest.json').read_text(encoding='utf-8'))
    problems.extend(check_imports(root, baseline))
    for path in sorted(root.rglob('*.md')):
        if path.relative_to(root).parts[0] in ('.git', 'work', 'LocalOnly', '.venv', 'venv', '.vscode', '.idea'):
            continue
        text = path.read_text(encoding='utf-8')
        # Ignore code fences; examples need not link to files in this checkout.
        prose = re.sub(r'^```.*?^```\s*$', '', text, flags=re.M | re.S)
        for match in re.finditer(r'!?\[[^\]\n]*\]\(([^)\n]+)\)', prose):
            link = match.group(1).strip().split(' "', 1)[0].strip('<>')
            if urlsplit(link).scheme or link.startswith('#'):
                continue
            filename = unquote(link.split('#')[0])
            target = (path.parent / filename).resolve()
            checked_links += 1
            if not target.is_relative_to(root.resolve()) or not target.exists():
                problems.append(f'Broken/outside link in {path.relative_to(root)}: {link}')
        if path.name == 'SKILL.md':
            match = re.match(r'^---\n(.*?)\n---', text, re.S)
            name = re.search(r'^name:\s*(\S+)', match.group(1), re.M) if match else None
            if not name or name.group(1).strip('"\'') != path.parent.name:
                problems.append(f'Skill name/folder mismatch: {path}')
            linked = {unquote(m.group(1).split('#')[0]) for m in re.finditer(r'\[[^\]\n]*\]\(([^)\n]+)\)', prose)}
            for reference in (path.parent / 'references').glob('*.md'):
                if reference.relative_to(path.parent).as_posix() not in linked:
                    problems.append(f'Reference not routed from SKILL.md: {reference.relative_to(root)}')
        needs_metadata = path.parent.name == 'references' and (
            path.parent.parent.name in ('vrchat-world-troubleshooting', 'udon-performance-reference')
            or path.name == 'current-sdk.md')
        if needs_metadata:
            match = re.match(r'^---\n(.*?)\n---', text, re.S)
            try:
                front = yaml.safe_load(match.group(1)) if match else None
                if not isinstance(front, dict):
                    raise ValueError('frontmatter must be a mapping')
            except (yaml.YAMLError, ValueError) as exc:
                problems.append(f'Invalid reference YAML: {path}: {exc}')
                continue
            for field in ('created_at','updated_at','status','source_ids','execution_layer','limitations','runtime_revalidated','evidence_kinds'):
                if field not in front:
                    problems.append(f'Missing {field}: {path}')
            if front.get('status') not in ('conditional', 'unverified', 'verified'):
                problems.append(f'Unknown evidence status: {path}')
            if not isinstance(front.get('runtime_revalidated'), bool):
                problems.append(f'runtime_revalidated must be boolean: {path}')
            for field in ('source_ids', 'evidence_kinds', 'limitations'):
                values = front.get(field)
                if not isinstance(values, list) or not values or not all(isinstance(v, str) and v.strip() for v in values):
                    problems.append(f'{field} must be a nonempty string list: {path}')
            if isinstance(front.get('source_ids'), list):
                for source_id in front['source_ids']:
                    if source_id not in ids:
                        problems.append(f'Unknown source {source_id}: {path}')
    plans = {}
    for profile in ('none','core','core-with-unityskills'):
        try:
            plans[profile] = len(make_plan(root, profile)['files'])
        except (ValueError, OSError, KeyError) as exc:
            problems.append(f'Plan {profile}: {exc}')
    return dict(passed=not problems, layer='static-only', imported_files=len(baseline['files']), revised_imports=len(json.loads((root / 'docs/import-revisions.json').read_text(encoding='utf-8'))['revisions']), sources=len(ids), checked_local_links=checked_links, payload_files=plans, problems=problems)


if __name__ == '__main__':
    result = validate()
    print(json.dumps(result, ensure_ascii=False, indent=2))
    sys.exit(0 if result['passed'] else 1)
