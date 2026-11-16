# Approved local completion — verification on 17 November 2026

The authorized local completion plan is implemented. The Windows Forms application and role boundaries are retained; Microsoft Access remains the active database. Azure integration is planned and was not deployed. This is engineering verification for a controlled demonstration, not institutional acceptance.

## Changes delivered

- Retained the report-window fitting correction, visible Close action and Escape shortcut.
- Persisted the existing five-failure/one-minute login cooldown in account schema v4. Application restart does not bypass it; normalized account keys are hashed in the attempts table.
- Added configurable inactivity locking (15-minute default, 1–240 minutes). Owned workspace/report/editor windows are concealed. Unlock requires the same current account and retains unsaved controls and records; changed access requires sign-out.
- Handled CSV permission and locked-file failures while retaining report source records. Normalized null account-request inputs and validated administrator names.
- Added bounded, private diagnostics and migration-child deadlines. Only the child started by the timeout helper can be stopped.
- Added offline integrity inspection, guarded foreign keys/required fields/uniqueness/indexes, and five-database backups before opt-in constraints. No automatic record cleanup occurs.
- Added checksum-verified restore into a new directory. Backup format v2 preserves demo classification, rejects ambiguous demo destinations, and refuses working-data restores into demo sessions. Conflicting demo configuration cannot silently mislabel a backup.
- Added a versioned portable Release package with runtime launchers, an explicit content allowlist and per-file manifest. It contains no existing databases, staff account lists, backups or record exports.
- Consolidated [requirements and traceability](REQUIREMENTS.md), [operations/recovery](LOCAL-OPERATIONS.md), and [SDLC status](SDLC-STATUS.md). Added SEC-01/SEC-02 to the manual acceptance template.

## Final verification results

| Verification | Actual result | Local evidence |
|---|---|---|
| Full regression/delivery suite | **276 passed, exit 0** | `artifacts/sdlc-handoff-tests.log` |
| Application checks | **225 passed**, including 15 new local-completion checks and the prior report/layout checks | `artifacts/verification/58637256ad424e8fa9d72b43544292b3/test-results.txt` |
| Prerequisite/setup/demo/profile/visible launch checks | **43 passed** | Same verification directory |
| Package and native-process delivery checks | **8 passed** | Same verification directory, `delivery-test-results.txt` |
| Release acceptance rehearsal | **29 passed, exit 0**; constraints applied before both program workflows and integrity checked afterward | `artifacts/sdlc-handoff-acceptance.log`; `artifacts/acceptance/5661090b87964bf18eec0f0b1f05bf15/` |
| Real separate-process cooldown | First process stored failures; a second process was denied; a third authenticated after test-controlled expiry | `artifacts/sdlc/restart-Lock/`, `restart-Verify/`, `restart-Release/` |
| CSV read-back | Both files independently reopened; exact student/course/year/semester and 95.5/1.25, 0/5.00 matched | Final rehearsal `evidence/BSIT-internal-grades.csv` and `BSBA-internal-grades.csv` |
| Populated rehearsal refusal | Exit 1 with the expected rejection; all five constrained-fixture hashes preserved | Final rehearsal `nonempty-rejection.log` |
| Existing data preservation | All **10 working and presentation database hashes** matched the baseline | `artifacts/sdlc/baseline-hashes.json` |

The new application checks include the real managed WinForms idle-guard flow: open owner/editor windows become transparent during the lock, valid fixture authentication returns control, window opacity is restored, and the unsaved text remains. Other checks exercise blocked service access, invalidated sessions, safe export failures, private logs, complete restore/authentication, active-use refusal, tampering, demo provenance, orphan detection, repeatable constraints and rejected direct invalid writes.

Delivery checks validate packaged file hashes, exclusion of existing data/credentials, absence of developer build scripts, fresh Main and Demo data initialization, executable integrity inspection, timeout behavior and nonzero exit handling. They run on this configured machine. The earlier package smoke test caught a missing fictional-profile JSON dependency; that asset was added and the final complete run passed. Two pre-existing unused-field compiler warnings remain in the legacy faculty form.

## Local handoff

The validated candidate is:

`artifacts/packages/1.0.0-local-0c2526dd/StudentRecords-1.0.0-local.zip`

Its extracted staging folder is `artifacts/packages/1.0.0-local-0c2526dd/StudentRecords/`. Extract the complete ZIP and double-click **Start Demo.cmd** or **Start Main.cmd**. Packaged launchers do not require Visual Studio. Windows x64, PowerShell 5.1, the compatible .NET Framework runtime and x64 ACE OleDb remain prerequisites. First startup asks the reviewer to create administrator credentials; no default accounts or passwords are shipped.

The source checkout's existing presentation demo still opens through its root **Start Demo.cmd**. Its existing account list stays local. At package creation, these changes were uncommitted; the package manifest records baseline e227220 with local changes. No Git push, public release or cloud deployment was performed during verification.

## Remaining gates

- Staff/adviser acceptance remains **Pending**. The two explicit confirmations from 13 November remain historical against e227220. A fresh 28-case register is prepared locally for this revision with every case Not run; no engineering results were substituted for user answers.
- A clean second-computer launch, actual OS-scaling/accessibility matrix and physical printing remain unverified. The package is unsigned and is not a tested installer.
- Guarded constraints have been exercised on disposable data, not applied to the existing main/presentation sets. Actual legacy records and Memo keys require inspection/reconciliation before opting in. Cross-file references cannot be enforced with Access foreign keys.
- DDL across files is not atomic. Backups/checksums are neither encryption nor protection against malicious replacement. School-owned off-device retention, recovery drills and tamper-resistant auditing remain operational work.
- Academic lifecycle rules, official templates, lost-administrator recovery, historical credential remediation, volume testing and central authorization remain decisions/work before real school use. Credential rotation, destructive repairs and Git-history rewriting require separate authorization.

**Verdict:** local engineering completion and a portable demonstration candidate are delivered. Portfolio presentation can accurately describe these capabilities and limits. The overall institutional SDLC is not complete, and production/Azure readiness is not claimed.
