# vrchat-agent-library maintenance

- This is the source repository for personal Codex skills and conditional VRChat references. It is not a Unity project.
- Canonical skills are under `skills/`. Do not create a second copy under `.agents/skills/` just for discovery. Read the required SKILL.md by path while maintaining this repository.
- Use PowerShell 7 on Windows. Resolve the checkout at runtime; keep authored links relative.
- Read `docs/sources.md` and `docs/evidence-policy.md` before adding technical claims. Distinguish document-confirmed, source-confirmed, historical local measurement, community report, user report, and current runtime verification.
- Preserve imported code and upstream notices. `docs/import-manifest.json` records the initial snapshot; do not rewrite its hashes to conceal an intentional later change. Record intentional current hashes and reasons in docs/import-revisions.json and explain them in CHANGELOG.md. Do not regenerate the initial baseline.
- Put substantial task-specific knowledge in the owning skill's references. Do not repeat full rules in every skill or broaden one world's policy into a universal rule.
- Consumer references use created_at, updated_at and source_ids, with usual choices, exceptions and completion conditions in the body. Keep execution_layer, measured_at, evidence_kinds, status, limitations and runtime_revalidated in docs/evidence and sources.json reference_evidence. Do not change historical measurements or use evidence labels as permission gates.
- Run `python -B distribution/scripts/verify_library.py` and the relevant skill validator after edits. These are static checks, not Codex discovery or Unity/client tests.
- Existing worlds, global skill installations and the setup template are external consumers. Creation here does not authorize updates there. Distribution, commits and pushes require the user's explicit scope.
- Keep experiments, complete client logs, caches and source-world evidence in TonboUdonLabs. Keep repo-local reports/results under ignored `LocalOnly/` and scratch/backups under ignored `work/`; shared docs and validation must not require either folder. Preserve reusable test sources, source registries and import hash ledgers in Git.
