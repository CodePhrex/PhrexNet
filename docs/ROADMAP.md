# Delivery roadmap

- Sprint 01: merged; Windows publish passed.
- Sprint 02: merged; Windows publish passed.
- Sprint 03: local adapter inventory (read-only) and fixture tests; merged; Windows CI passed.
- Sprint 04: offline scope planning merged; Windows CI run 45751658545 passed; active discovery remains pending.
- Sprint 05: offline scope preview UI and exclusion validation (merged; Windows CI 46090517916 passed); scoped service inventory remains pending.
- Sprint 06: local audit logging for offline operations; merged; Windows CI 46100187632 passed.
- Sprint 07: fixture-only scoped service inventory foundation (PR #7); audit and UI integration remain pending. Windows CI 46151896023 passed on the initial code revision; subsequent revisions require fresh CI.
- Sprint 07 follow-up: device identification and local persistent inventory.
- Sprint 08: evidence-labelled topology.
- Sprint 09: takeover wizard.
- Sprint 10: validated alpha packaging.

Later phases follow BLUEPRINT.md. No production scan until scope approval and lab validation.

## Current delivery evidence
- Sprint 10: PR #10 merged; Windows CI #83 passed on PR head; manual acceptance pending.
- Sprint 11: grouped synthetic address inventory; CI pending. Persistent inventory and topology remain outstanding.

- Offline fixture snapshot JSON codec and scope-revalidated import added; CI pending. Disk persistence, SQLite and UI integration remain pending.

- Sprint 12 candidate (stacked on Sprint 11): explicit-path offline fixture snapshot file store with bounded read and same-directory replacement, fresh scope confirmation, and regression tests. No automatic load/save, UI wiring, SQLite, real scan, or device identity assertion. Caller must choose a trusted local directory; mapped drives, reparse points, and OS filesystem policy remain the caller's responsibility. CI and manual acceptance pending.

- Sprint 12 follow-up: audited explicit local save/replace and load actions in the Network Discovery fixture panel; consumes fresh scope confirmation, labels imported rows as unverified, and uses a fixed application-data filename with conservative fixed-drive/reparse checks. UI must be manually accepted on Windows; no automatic file access, network probes or SQLite dependency. Local path checks are not a filesystem sandbox.

- Sprint 12 follow-up: read-only comparison of the current scoped built-in fixture rows against the existing local snapshot, with three explicit evidence sets (baseline-only, snapshot-only, shared), audited operation/outcome and bounded display. Scope exclusions apply to both inputs. Differences are not observed network changes, device identities or topology. No snapshot mutation or additional dependencies. CI and manual acceptance pending.
