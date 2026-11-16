# Local operation, recovery and packaging

## Launch the source checkout

Open the repository folder and double-click **Start Demo.cmd** for the existing presentation demo or **Start Main.cmd** for the separate working installation. These source launchers require the documented build tools and x64 ACE provider. They build Release by default. They preserve existing accounts and records.

Equivalent demo command from the repository folder:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Start-Demo.ps1
```

The command-scoped execution policy does not change the machine policy. Existing demo credentials remain only in the ignored local account list. Fresh installations have no default password.

## Security and diagnostics

The account database upgrades additively to schema v4 on the next normal launch. The prior file backup is preserved; no password reset or credential rotation is performed. Five failed logins for the same normalized account name impose a persisted one-minute cooldown. Account-name keys in the throttle table are hashed. Successful login after expiry clears the attempt record. This is a local control, not protection against a filesystem owner or a replacement hosted identity service.

Inactivity locks after 15 minutes. The configuration key `IdleLockMinutes` in the executable's config accepts 1–240; invalid or absent values use 15. The guard conceals the workspace and its owned forms without reloading, saving or discarding edits. Unlock verifies the same current account/version. Sign out follows the existing unsaved-work prompts; canceling returns to the lock.

Failures in sign-in, workspace operations, form commits and report export record UTC time, a fixed operation label and exception type in `data/diagnostics/errors.log`. Messages, input, SQL and passwords are omitted. The log is bounded to approximately 1 MB and clears when that limit is reached; it is diagnostic evidence, not an immutable security audit.

Migration subprocesses stop after 120 seconds. Only that launched child is stopped. Failure logs remain in the reported temporary directory. Preserve backups and inspect the entire matching database set before retrying; timeout is not proof that every DDL step was rolled back.

## Offline inspection and constraints

Close application and Access windows first. Build a maintenance executable:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Build.ps1 -Configuration Release -OutputDirectory .\artifacts\local-build
```

Inspect the working installation (change `-DataDirectory` explicitly to inspect another set):

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Maintain-Data.ps1 -Action Inspect -ApplicationPath .\artifacts\local-build\CapstoneProject.exe -DataDirectory .\CapstoneProject\bin\x64\Debug\Data
```

The executable returns 0 for a clean inspection, 2 for findings, and 1 for an operational failure. The wrapper treats nonzero exits as a failure and provides log paths containing the inspection counts. Reports omit student/account values. A lease file may be created, but inspection does not update database records.

Constraint application is **opt-in** through the same wrapper with `-Action ApplyConstraints`. It is not performed by normal startup. It refuses orphan/null relationship keys, duplicate or missing account names, and unsupported legacy Memo keys. It adds required fields, relationship constraints, unique enrollment selections/account names and lookup indexes. Cross-file student relationships remain inspection checks because Access cannot enforce those foreign keys across the separate files.

A verified five-database backup is made under the data directory's sibling `maintenance-backups` folder before DDL. No inconsistent records are automatically removed or rewritten. DDL across the files is not atomic: if a later step fails, preserve the backup, inspect the reported failure and restore into a new directory. The guarded operation is repeatable after a reviewed correction. Real-data repair and legacy datatype conversion need separate approval.

## Backup and restore

Use a **new** backup directory each time:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Maintain-Data.ps1 -Action Backup -ApplicationPath .\artifacts\local-build\CapstoneProject.exe -DataDirectory .\CapstoneProject\bin\x64\Debug\Data -Destination .\artifacts\backups\manual-20261116-01
```

All five source files must be present and available. Application leases and database write-sharing conflicts block the operation. Files are copied with a checksum manifest only after the whole set is available.

Restore into a **new** directory:

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Maintain-Data.ps1 -Action Restore -ApplicationPath .\artifacts\local-build\CapstoneProject.exe -BackupDirectory .\artifacts\backups\manual-20261116-01 -Destination .\artifacts\restored\manual-20261116-01
```

Restore validates the exact five-file manifest and hashes before creating the destination. Backup format v2 also records demo classification. Demo restores require a new empty session directory ending in `data` and recreate its demo marker; working data cannot be restored into a demo session. It verifies copied files and writes `restore-complete.json` only after success. It never replaces working files. Test the restored set with the application before deciding to switch data locations. Preserve incomplete destinations for diagnosis; do not mix their files with another set.

Backups include account hashes and student records. Store them under appropriate Windows permissions and establish off-device retention. Checksums detect corruption but are not a signature or an encryption mechanism. Protection against malicious backup replacement requires an independently trusted storage/verification process.

## Portable demonstration package

```powershell
powershell.exe -NoProfile -ExecutionPolicy Bypass -File .\scripts\Publish-Local.ps1 -Version 1.0.0-local
```

The command returns a new package folder, ZIP and archive SHA-256. `package.json` records the source commit, whether the checkout has changes and per-file hashes. Only explicitly allowed compiled runtime/config, scripts and fictional profile definitions are shipped. Existing databases, role-account lists, backups and record exports are excluded.

Extract the complete ZIP into a writable directory. Use its **Start Demo.cmd** or **Start Main.cmd**. Packaged launchers do not build and do not require Visual Studio. The target still needs Windows x64, Windows PowerShell 5.1, .NET Framework 4.7.2 or a compatible 4.x runtime, and x64 ACE OleDb. Dependencies are not installed automatically.

Packaged data defaults to `%LOCALAPPDATA%\KarlStudentRecords\Demo\data` or `Main\data`. First launch creates fictional samples and opens administrator setup. Reviewers must provision their own administrator and approve requested staff roles; there are no distributed passwords. The package is unsigned, and its local smoke test is not certification of another computer.
