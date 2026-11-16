# Local demonstration verification — 16 November 2026

The engineering verification for the local Windows demonstration completed successfully. The report-window issue that interrupted the registrar's review is fixed. Institutional deployment and user acceptance are still pending.

## Report-window correction

ReportViewer now uses an explicit 96-DPI baseline and constrains its complete window to the working area of the owner's monitor after scaling. It also handles monitors with negative coordinates and minimum sizes larger than the available screen. The heading and internal-copy note wrap to the available width.

The report has a visible **Close** button and an **Escape** shortcut. Closing it leaves the owning workspace open. Print preview also fits the monitor's working area. These changes apply to both Copy of grades and Curriculum evaluation. Reopen the application with **Start Demo.cmd** or **Start Main.cmd** to build and use the revised windows.

## Results

| Verification | Result | Evidence |
|---|---|---|
| Complete regression run | 253 checks passed; exit 0 | Local `artifacts/verification-20261116.log` |
| Application checks | 210 passed, including four new window/Close/Escape checks | Local `artifacts/verification/747e0f41b4c7499ea5576175fd8b7821/test-results.txt` |
| Prerequisites, setup, demo safety, profiles and visible launch windows | 43 passed | Same verification directory |
| Release build and both program workflows | 27 rehearsal checks passed; exit 0 | Local `artifacts/acceptance/f6f5c63b4c264d3a96a640d5b1726df0/` |
| Export read-back | Both CSVs independently reopened; student, course, year, semester, 95.5/1.25 and 0/5.00 matched | Rehearsal `evidence/BSIT-internal-grades.csv` and `BSBA-internal-grades.csv` |
| Rehearsal fixture protection | Populated fixture rejected with exit 1; every fixture database hash preserved | Rehearsal `nonempty-rejection.log` |
| Existing presentation data | All five database SHA-256 hashes preserved across verification | Local `artifacts/presentation-hashes-20261116-before.json` |
| Native report display | Title-bar ×, Close action, complete identifiers and internal-copy notice visible at this workstation's scaling | Database-free review harness under local `artifacts/report-review-20261116/` |
| Native print preview | Preview fitted on screen; identifiers, grades and internal-copy footer visible; no physical printing | Same review harness |

The full regression includes role navigation and direct service denials, student-profile validation and rollback, review sequencing, enrollment transactions, assignment conflicts, grade ranges, decimal persistence across cultures, stale-write handling, unsaved grade changes, migration, demo/reset isolation and first-run/visible-window startup. The Release rehearsal independently exercises registration, correction, coordinator forwarding, registrar approval, enrollment drafts, confirmation, faculty grades, evaluation, exports and audit events for BSIT and BSBA.

The desktop helper could inspect the owned Print preview dialog but could not dismiss its Close control. The database-free review process was closed after its executable path was verified. This is recorded as an automation limitation; it does not establish that the preview Close action fails for a person. The report's own Close action and Escape behavior passed executable regression checks.

The two existing unused-field warnings in the legacy faculty form remain. No test failures remain in these runs. The first attempted test build exposed an internal-helper access error in the new tests; it was corrected before the successful complete run.

## Acceptance record

The two explicit user confirmations from 13 November remain historical evidence against baseline `e227220`: **AUTH-02** and **IT-08** passed. **BA-08** was interrupted because the evaluation report's × was outside the visible area. Its code defect is corrected here, and the BSBA service rehearsal passes, but its human retest has not occurred.

The 26-case manual template remains unchanged. Automation does not fill in staff/adviser answers. The local review register retains the original confirmations and the interruption; final acceptance remains **Pending**. Hardware not available in this session, including a second computer and a physical printer, has not been certified.

## Before wider use

For a controlled demonstration on this configured Windows machine, use the documented launchers and fictional data. Before an external handoff, complete the remaining staff/adviser acceptance, physical printing where required, a clean second-computer launch and an actual display-scaling/keyboard matrix.

Before real student records or shared institutional operation, complete the items in [release readiness](READINESS.md): database relationship/uniqueness enforcement with reconciled migration, credential remediation, authentication and recovery hardening, backup/restore rehearsal, approved academic correction/locking rules, official report templates, and central authorization. The installer and Azure API/database deployment remain future work. No cloud resources were created by this verification.
