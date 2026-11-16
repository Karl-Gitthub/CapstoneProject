# Local desktop requirements and acceptance criteria

This is the approved local Windows demonstration scope. It preserves Windows Forms, Microsoft Access, decimal averages, and the role responsibilities below. Azure integration is a separate future scope. Implementation and automated checks do not constitute school approval.

| ID | Requirement | Implementation / verification |
|---|---|---|
| ROLE-01 | Administrator manages accounts, access requests, password assistance and audit history; no academic access. | AccessPolicy, SchoolService, RoleAccessTests |
| ROLE-02 | Registrar maintains students, gives final registration approval after program review, confirms enrollment, evaluates records and produces internal reports. No grade entry or faculty loading. | SchoolWorkspace, SchoolService, RoleAccessTests |
| ROLE-03 | BSIT/BSBA coordinators review their own program, prepare drafts and assignments; student details are read-only. No final enrollment confirmation or grade saving. | AccessPolicy, SchoolService, RoleAccessTests |
| ROLE-04 | Faculty can access only assigned classes and save their period grades; computed grades are read-only. | GradeBatch, SchoolService, RoleAccessTests |
| REG-01 | Registration preserves all related fields atomically; corrections return to program review; registrar approval cannot skip coordinator forwarding. | StudentStore, StudentRepository, WorkspaceTests, AcceptanceRehearsal |
| ENR-01 | Drafts persist without creating grade rows; confirmed enrollment creates academic records atomically. | SchoolService, WorkspaceTests, AcceptanceRehearsal |
| ENR-02 | Instructor, section and student schedule conflicts are rejected; stale edits cannot silently overwrite current records. | WorkspaceTests, ApprovedBatchTests |
| GRD-01 | Grades accept 0–100; blank periods remain incomplete; averages retain decimals. | GradeCalculator, RegressionTests, AcceptanceRehearsal |
| GRD-02 | Preserve existing equal weighting and conversion thresholds. Display formatting must not round before conversion. | GradeCalculator, RegressionTests; institutional policy approval still pending |
| GRD-03 | Class switching protects unsaved input and prevents saving or printing against an unopened selection. | GradeContextTests |
| RPT-01 | Evaluation uses saved attempts; repeated courses are flagged for review. Reports identify student/term and are labelled internal copies. CSV cells neutralize formula prefixes. | ReportViewer, SchoolService, WorkspaceTests, AcceptanceRehearsal |
| RPT-02 | Report title bar and Close remain reachable; Escape dismisses only the report; export permission/locking failures retain source records. | ReportLayoutTests, LocalCompletionTests |
| SEC-01 | Credentials use salted password hashes; legacy credentials upgrade after valid login; disabled or changed accounts invalidate record access. | AuthenticationService, AccessPolicy, WorkspaceTests |
| SEC-02 | Five failed attempts impose a one-minute account-name cooldown that survives application restart. Correct login after expiry clears failed attempts. | Account schema v4, AuthenticationService, LocalCompletionTests |
| SEC-03 | Inactivity locks after 15 minutes by default, configurable from 1–240 minutes. Conceal owned windows and preserve unsaved edits. Unlock requires the same current account; changed account access requires sign-out. | IdleSessionGuard, UserSession, LocalCompletionTests |
| DATA-01 | Integrity inspection reports inconsistencies without repairing records. Explicit constraint application refuses inconsistent/unsupported keys and backs up the complete dataset first. | DatabaseIntegrity, LocalCompletionTests, AcceptanceRehearsal |
| DATA-02 | Backup covers all five databases; restore verifies checksums and creates a new destination without replacing existing files. Active application use blocks maintenance. | DataMaintenance, LocalCompletionTests |
| OPS-01 | Migration subprocesses have a deadline and actionable failure logs. Diagnostic logs omit exception messages, credentials and record contents. | Native-Process.ps1, SafeDiagnostics, LocalCompletionTests, LocalDelivery.Tests.ps1 |
| DEP-01 | Build a versioned local package with a file-hash manifest, runtime launchers and fictional seed definitions; no existing accounts, databases or exports. | Publish-Local.ps1, Start-Package.ps1, LocalDelivery.Tests.ps1 |
| ACC-01 | Staff/adviser record actual acceptance; second-computer launch, physical printing and actual OS scaling are separately verified. | UAT.md and local results register; pending |

## Decisions the school must supply

Do not invent approval for grade weights/conversion, submitted-grade locking and corrections, enrollment amendments/withdrawals, prerequisites, curriculum versions, repeated-course selection, official transcript/GWA layouts, backup retention, lost-administrator recovery or institutional identity. Keep current internal-demo behavior until those decisions are recorded and approved.

Photo uploads, student self-service, email delivery and a hosted API are outside the current implementation. Local Access accounts cannot prevent filesystem owners from changing database files. Shared institutional use requires central authorization and an operational security design.
