"""Static structure/provenance/link validation; does not install or execute Unity code."""
import hashlib
import json
from pathlib import Path
import re
import sys
from urllib.parse import unquote, urlsplit
import yaml

from plan_copy import ROOT, make_plan, contained

EVIDENCE_FIELDS = ('status', 'execution_layer', 'limitations', 'runtime_revalidated', 'evidence_kinds')


def metadata(text, path, problems):
    match = re.match(r'^---\n(.*?)\n---', text, re.S)
    try:
        front = yaml.safe_load(match.group(1)) if match else None
        if not isinstance(front, dict):
            raise ValueError('frontmatter must be a mapping')
        return front
    except (yaml.YAMLError, ValueError) as exc:
        problems.append(f'Invalid reference YAML: {path}: {exc}')
        return None


def check_source_ids(front, path, ids, problems):
    values = front.get('source_ids')
    if not isinstance(values, list) or not values or not all(isinstance(v, str) and v.strip() for v in values):
        problems.append(f'source_ids must be a nonempty string list: {path}')
        return
    for source_id in values:
        if source_id not in ids:
            problems.append(f'Unknown source {source_id}: {path}')


def check_reference_evidence(root, registry, ids):
    """Check that migrated history remains intact and provenance exports retain its scope."""
    problems = []
    records = registry.get('reference_evidence')
    if not isinstance(records, list) or not records:
        return ['Missing reference evidence registry']
    references, archives = set(), set()
    for entry in records:
        try:
            reference = contained(root, entry['reference'])
            archive = contained(root, entry['record'])
            if not entry['reference'].startswith('skills/') or reference.parent.name != 'references' or not reference.is_file():
                raise ValueError(f'Invalid evidence consumer reference: {entry["reference"]}')
            if not entry['record'].startswith('docs/evidence/') or not archive.is_file():
                raise ValueError(f'Missing evidence record: {entry["record"]}')
            if reference in references or archive in archives:
                problems.append(f'Duplicate reference evidence mapping: {entry["reference"]}')
            references.add(reference)
            archives.add(archive)
            if not re.fullmatch(r'[0-9a-f]{40}', entry.get('archived_from_commit', '')):
                problems.append(f'Invalid evidence archive commit: {entry["record"]}')
            digest = entry.get('archived_normalized_sha256', '')
            if (not re.fullmatch(r'[0-9a-f]{64}', digest)
                    or hashlib.sha256(archive.read_bytes().replace(b'\r\n', b'\n')).hexdigest() != digest):
                problems.append(f'Evidence archive hash mismatch: {entry["record"]}')
            front = metadata(archive.read_text(encoding='utf-8'), entry['record'], problems)
            if front is None:
                continue
            if entry.get('metadata') != front:
                problems.append(f'Evidence metadata differs from archive: {entry["record"]}')
            for field in ('created_at', 'updated_at', *EVIDENCE_FIELDS):
                if field not in front:
                    problems.append(f'Missing evidence {field}: {entry["record"]}')
            check_source_ids(front, entry['record'], ids, problems)
            if front.get('status') not in ('conditional', 'unverified', 'verified'):
                problems.append(f'Unknown evidence status: {entry["record"]}')
            if not isinstance(front.get('runtime_revalidated'), bool):
                problems.append(f'runtime_revalidated must be boolean: {entry["record"]}')
            for field in ('evidence_kinds', 'limitations'):
                values = front.get(field)
                if not isinstance(values, list) or not values or not all(isinstance(v, str) and v.strip() for v in values):
                    problems.append(f'{field} must be a nonempty string list: {entry["record"]}')
        except (KeyError, ValueError, OSError) as exc:
            problems.append(f'Reference evidence: {exc}')
    return problems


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


def shared_markdown(root):
    excluded = {'.git', 'work', 'LocalOnly', '.venv', 'venv', '.vscode', '.idea'}
    for entry in sorted(root.iterdir()):
        if entry.name in excluded:
            continue
        if entry.is_dir():
            yield from sorted(entry.rglob('*.md'))
        elif entry.suffix == '.md':
            yield entry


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
    problems.extend(check_reference_evidence(root, registry, ids))
    for path in shared_markdown(root):
        text = path.read_text(encoding='utf-8')
        relative = path.relative_to(root)
        skill_root = root / 'skills' / relative.parts[1] if relative.parts[0] == 'skills' else None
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
            elif skill_root and not target.is_relative_to(skill_root):
                problems.append(f'Outside skill payload in {path.relative_to(root)}: {link}')
        if path.name == 'SKILL.md':
            front = metadata(text, path, problems) or {}
            if front.get('name') != path.parent.name:
                problems.append(f'Skill name/folder mismatch: {path}')
            if not isinstance(front.get('description'), str) or not front['description'].strip():
                problems.append(f'Missing skill description: {path}')
            linked = {unquote(m.group(1).split('#')[0]) for m in re.finditer(r'\[[^\]\n]*\]\(([^)\n]+)\)', prose)}
            for reference in (path.parent / 'references').glob('*.md'):
                if reference.relative_to(path.parent).as_posix() not in linked:
                    problems.append(f'Reference not routed from SKILL.md: {reference.relative_to(root)}')
        needs_metadata = path.relative_to(root).parts[0] == 'skills' and path.parent.name == 'references'
        if needs_metadata:
            front = metadata(text, path, problems)
            if front is None:
                continue
            for field in ('created_at', 'updated_at'):
                if not isinstance(front.get(field), str) or not front[field].strip():
                    problems.append(f'Missing {field}: {path}')
            check_source_ids(front, path, ids, problems)
            if any(field in front for field in (*EVIDENCE_FIELDS, 'measured_at')):
                problems.append(f'Evidence metadata belongs in source records: {path}')
    plans = {}
    for profile in ('none','core','core-with-unityskills'):
        try:
            plans[profile] = len(make_plan(root, profile)['files'])
        except (ValueError, OSError, KeyError) as exc:
            problems.append(f'Plan {profile}: {exc}')
    return dict(passed=not problems, layer='static-only', imported_files=len(baseline['files']), revised_imports=len(json.loads((root / 'docs/import-revisions.json').read_text(encoding='utf-8'))['revisions']), sources=len(ids), evidence_records=len(registry.get('reference_evidence', [])), checked_local_links=checked_links, payload_files=plans, problems=problems)


if __name__ == '__main__':
    result = validate()
    print(json.dumps(result, ensure_ascii=False, indent=2))
    sys.exit(0 if result['passed'] else 1)
