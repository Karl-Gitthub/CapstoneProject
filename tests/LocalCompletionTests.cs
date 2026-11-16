using System;
using System.Data;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using CapstoneProject.Infrastructure;
using CapstoneProject.Services;
using CapstoneProject.Presentation;

internal static class LocalCompletionTests
{
    private const string Password = "DisposableCompletion2026!";
    private static void Require(bool value, string message) { if (!value) throw new Exception(message); }
    private static void Reject<T>(Action action) where T : Exception { try { action(); } catch (T) { return; } throw new Exception("Expected " + typeof(T).Name); }
    private static string Hash(string path) { using (var hash = SHA256.Create()) using (var stream = File.OpenRead(path)) return BitConverter.ToString(hash.ComputeHash(stream)); }
    public static void Integration(Action<string, Action> check, string seed, string repo)
    {
        string previous = Environment.GetEnvironmentVariable("CAPSTONE_DATA_DIR");
        string previousDemo = Environment.GetEnvironmentVariable("CAPSTONE_DEMO_ROOT");
        Environment.SetEnvironmentVariable("CAPSTONE_DEMO_ROOT", null);
        string root = Path.Combine(repo, "artifacts", "completion-tests", Guid.NewGuid().ToString("N"));
        string data = Path.Combine(root, "data"); Directory.CreateDirectory(data);
        foreach (var name in DataMaintenance.Files) File.Copy(Path.Combine(seed, name), Path.Combine(data, name));
        Environment.SetEnvironmentVariable("CAPSTONE_DATA_DIR", data);
        try
        {
            SchemaMigrator.Ensure();
            AccountAdministration.Bootstrap("completion.admin", "Fictional tester", Password);
            check("five failed logins persist across service instances and username case", () => {
                for (int i = 0; i < 5; i++) Require(new AuthenticationService().SignIn(i % 2 == 0 ? "completion.admin" : "COMPLETION.ADMIN", "wrong") == null, "Wrong password authenticated");
                Require(new AuthenticationService().SignIn("completion.admin", Password) == null, "Cooldown was bypassed");
                var attempt = Database.Query(SchemaMigrator.Accounts, "SELECT failed_count,locked_until,login_key FROM app_login_attempts").Rows[0];
                Require(Convert.ToInt32(attempt[0]) == 5 && attempt[1] != DBNull.Value && Convert.ToString(attempt[2]).Length == 64, "Cooldown was not stored without plaintext identifiers");
            });
            check("expired cooldown allows login and clears failed attempts", () => {
                using (var db = Database.Open(SchemaMigrator.Accounts)) Database.Execute(db, null, "UPDATE app_login_attempts SET locked_until=?", DateTime.UtcNow.AddSeconds(-5));
                Require(new AuthenticationService().SignIn("completion.admin", Password) != null, "Expired cooldown prevented login");
                Require(Database.Query(SchemaMigrator.Accounts, "SELECT login_key FROM app_login_attempts").Rows.Count == 0, "Success did not clear attempts");
            });
            check("idle lock denies service access until the same current account unlocks", () => {
                var user = new AuthenticationService().SignIn("completion.admin", Password);
                Require(user.LockIfIdle(user.LastActivityUtc.AddMinutes(16), TimeSpan.FromMinutes(15)), "Idle session stayed open");
                Reject<UnauthorizedAccessException>(() => new SchoolService(user).Audit());
                Require(!user.Unlock("wrong") && user.IsLocked, "Wrong password unlocked session");
                Require(user.Unlock(Password) && !user.IsLocked, "Valid password did not unlock");
                new SchoolService(user).Audit();
            });
            check("account access changes invalidate a locked session", () => {
                var user = new AuthenticationService().SignIn("completion.admin", Password);
                user.LockIfIdle(user.LastActivityUtc.AddMinutes(16), TimeSpan.FromMinutes(15));
                using (var db = Database.Open(SchemaMigrator.Accounts)) Database.Execute(db, null, "UPDATE tbl_UserLogin SET app_version=app_version+1 WHERE login_user=?", user.Username);
                Require(!user.Unlock(Password) && user.IsLocked, "Changed session unlocked");
            });
            check("idle guard conceals owned windows and unlocks without losing edits", () => {
                var user = new AuthenticationService().SignIn("completion.admin", Password);
                using (var owner = new System.Windows.Forms.Form())
                using (var editor = new System.Windows.Forms.Form())
                using (var timer = new System.Windows.Forms.Timer { Interval = 50 })
                {
                    var input = new System.Windows.Forms.TextBox { Text = "Unsaved fictional edit" }; editor.Controls.Add(input);
                    owner.ShowInTaskbar = false; editor.ShowInTaskbar = false;
                    owner.Show(); editor.Show(owner);
                    var type = typeof(ReportViewer).Assembly.GetType("CapstoneProject.Presentation.IdleSessionGuard");
                    using (var guard = (IDisposable)Activator.CreateInstance(type, new object[] { owner, user }))
                    {
                        bool inspected = false, concealed = false; int ticks = 0;
                        user.LockIfIdle(user.LastActivityUtc.AddMinutes(16), TimeSpan.FromMinutes(15));
                        timer.Tick += (s, e) => {
                            var dialog = System.Windows.Forms.Application.OpenForms.Cast<System.Windows.Forms.Form>().FirstOrDefault(f => f.Text == "Workspace locked · Student Records");
                            if (dialog == null) return;
                            if (!inspected)
                            {
                                inspected = true;
                                concealed = owner.Opacity == 0 && editor.Opacity == 0 && input.Text == "Unsaved fictional edit";
                                var stack = dialog.Controls[0];
                                stack.Controls.OfType<System.Windows.Forms.TextBox>().Single().Text = Password;
                                stack.Controls.OfType<System.Windows.Forms.FlowLayoutPanel>().Single().Controls.OfType<System.Windows.Forms.Button>().Single(b => b.Text == "Unlock").PerformClick();
                            }
                            if (++ticks > 200)
                            {
                                timer.Stop(); user.Unlock(Password); dialog.DialogResult = System.Windows.Forms.DialogResult.OK; dialog.Close();
                            }
                        };
                        timer.Start();
                        type.GetMethod("Lock", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic).Invoke(guard, null);
                        timer.Stop();
                        Require(inspected && concealed && ticks <= 200 && !user.IsLocked && owner.Visible && owner.Opacity > 0 && editor.Opacity > 0 && input.Text == "Unsaved fictional edit", "Lock/unlock lost edits or exposed a session window");
                    }
                    editor.Close(); owner.Close();
                }
            });
            check("null request fields produce validation errors rather than null reference failures", () => {
                var accounts = new AccountAdministration();
                Reject<ArgumentException>(() => accounts.Request("completion.request", "Fictional", null, null, "Rehearsal", Password));
                Reject<ArgumentException>(() => accounts.RequestRecovery(null, null));
                Reject<ArgumentException>(() => AccountAdministration.Bootstrap("another.admin", null, Password));
            });
            check("CSV export handles permission failures and locked files without losing the report", () => {
                var table = new DataTable(); table.Columns.Add("Value"); table.Rows.Add("=1+1");
                string message, path = Path.Combine(root, "report.csv");
                Require(!ReportViewer.TryExport(root, table, out message) && message != null, "Directory write did not fail safely");
                using (var stream = File.Open(path, FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None))
                    Require(!ReportViewer.TryExport(path, table, out message), "Locked destination was overwritten");
                Require(ReportViewer.TryExport(path, table, out message) && File.ReadAllText(path).Contains("'=1+1") && table.Rows.Count == 1, "Report was not retained/exported safely");
            });
            check("diagnostics omit exception messages and record values", () => {
                SafeDiagnostics.Error("Fixture", new IOException("PRIVATE-RECORD-AND-PASSWORD"));
                string log = File.ReadAllText(Path.Combine(data, "diagnostics", "errors.log"));
                Require(log.Contains("IOException") && !log.Contains("PRIVATE-RECORD-AND-PASSWORD"), "Sensitive exception message reached log");
            });
            string backup = Path.Combine(root, "backup"), restored = Path.Combine(root, "restored");
            check("whole-set backup and restore preserve every database hash", () => {
                DataMaintenance.Backup(backup); DataMaintenance.Restore(backup, restored);
                Require(DataMaintenance.Files.All(name => Hash(Path.Combine(data, name)) == Hash(Path.Combine(restored, name))), "Restore differs from original set");
                Reject<IOException>(() => DataMaintenance.Restore(backup, restored));
            });
            check("backup refuses an open application lease without creating a destination", () => {
                string target = Path.Combine(root, "blocked-backup");
                using (DataMaintenance.Lease(false)) Reject<IOException>(() => DataMaintenance.Backup(target));
                Require(!Directory.Exists(target), "Blocked backup created files");
            });
            check("restore preserves demo classification and rejects working data in a demo session", () => {
                string demoRoot = Path.Combine(root, "sample-demo"), demoData = Path.Combine(demoRoot, "data");
                Directory.CreateDirectory(demoData); File.WriteAllText(Path.Combine(demoRoot, ".demo-session"), DemoSession.Marker);
                foreach (var name in DataMaintenance.Files) File.Copy(Path.Combine(data, name), Path.Combine(demoData, name));
                string demoBackup = Path.Combine(root, "demo-backup"), demoRestored = Path.Combine(root, "restored-demo", "data");
                Environment.SetEnvironmentVariable("CAPSTONE_DATA_DIR", demoData);
                DataMaintenance.Backup(demoBackup); DataMaintenance.Restore(demoBackup, demoRestored);
                Environment.SetEnvironmentVariable("CAPSTONE_DATA_DIR", demoRestored);
                Require(DemoSession.Enabled, "Restored demo lost its classification");
                Reject<InvalidDataException>(() => DataMaintenance.Restore(backup, Path.Combine(demoRoot, "other-working-data")));
                Reject<InvalidDataException>(() => DataMaintenance.Restore(demoBackup, Path.Combine(root, "unlabelled-restore")));
                Environment.SetEnvironmentVariable("CAPSTONE_DATA_DIR", data);
                Environment.SetEnvironmentVariable("CAPSTONE_DEMO_ROOT", demoRoot);
                Reject<InvalidOperationException>(() => DataMaintenance.Backup(Path.Combine(root, "mislabeled-backup")));
                Environment.SetEnvironmentVariable("CAPSTONE_DEMO_ROOT", null);
            });
            check("tampered backup is rejected before any restore files are written", () => {
                using (var stream = File.Open(Path.Combine(backup, DataMaintenance.Files[0]), FileMode.Append)) stream.WriteByte(1);
                string target = Path.Combine(root, "rejected-restore");
                Reject<InvalidDataException>(() => DataMaintenance.Restore(backup, target));
                Require(!Directory.Exists(target), "Invalid backup created restore files");
            });
            check("integrity inspection detects an orphan and constraint application preserves inconsistent data", () => {
                using (var db = Database.Open(SchemaMigrator.Academic)) Database.Execute(db, null, "INSERT INTO app_enrollment_lines(enrollment_id,offering_id) VALUES (9999,9999)");
                string before = Hash(Path.Combine(data, SchemaMigrator.Academic));
                Require(DatabaseIntegrity.Inspect().Rows.Count > 0, "Orphan was not reported");
                Reject<InvalidOperationException>(() => DatabaseIntegrity.ApplyConstraints());
                Require(before == Hash(Path.Combine(data, SchemaMigrator.Academic)), "Inspection changed academic records");
                using (var db = Database.Open(SchemaMigrator.Academic)) Database.Execute(db, null, "DELETE FROM app_enrollment_lines WHERE enrollment_id=9999");
            });
            check("guarded constraints are repeatable and reject orphan and null relationship writes", () => {
                Require(DatabaseIntegrity.Inspect().Rows.Count == 0, "Clean fixture has integrity findings");
                Require(File.Exists(Path.Combine(DatabaseIntegrity.ApplyConstraints(), "backup.json")), "Constraint backup missing");
                DatabaseIntegrity.ApplyConstraints();
                using (var db = Database.Open(SchemaMigrator.Academic))
                {
                    Reject<System.Data.OleDb.OleDbException>(() => Database.Execute(db, null, "INSERT INTO app_enrollment_lines(enrollment_id,offering_id) VALUES (9999,9999)"));
                    Reject<System.Data.OleDb.OleDbException>(() => Database.Execute(db, null, "INSERT INTO app_enrollment_lines(enrollment_id,offering_id) VALUES (NULL,NULL)"));
                }
                using (var db = Database.Open(SchemaMigrator.Accounts))
                    Reject<System.Data.OleDb.OleDbException>(() => Database.Execute(db, null, "INSERT INTO tbl_UserLogin(login_user) VALUES ('completion.admin')"));
            });
            check("restored account database opens and authenticates independently", () => {
                Environment.SetEnvironmentVariable("CAPSTONE_DATA_DIR", restored);
                SchemaMigrator.Ensure();
                Require(new AuthenticationService().SignIn("completion.admin", Password) != null, "Restored account cannot authenticate");
                Environment.SetEnvironmentVariable("CAPSTONE_DATA_DIR", data);
            });
        }
        finally { Environment.SetEnvironmentVariable("CAPSTONE_DATA_DIR", previous); Environment.SetEnvironmentVariable("CAPSTONE_DEMO_ROOT", previousDemo); }
    }
}
