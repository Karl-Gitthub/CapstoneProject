using System;
using System.Collections.Generic;
using System.Configuration;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using CapstoneProject.Services;

namespace CapstoneProject.Presentation
{
    internal sealed class IdleSessionGuard : IMessageFilter, IDisposable
    {
        private readonly Form owner;
        private readonly UserSession user;
        private readonly Timer timer = new Timer { Interval = 1000 };
        private readonly TimeSpan timeout;
        private bool showing, disposed;
        public IdleSessionGuard(Form owner, UserSession user)
        {
            this.owner = owner; this.user = user;
            int minutes;
            if (!int.TryParse(ConfigurationManager.AppSettings["IdleLockMinutes"], out minutes) || minutes < 1 || minutes > 240) minutes = 15;
            timeout = TimeSpan.FromMinutes(minutes);
            user.Touch();
            timer.Tick += (s, e) => { if (!showing && user.LockIfIdle(DateTime.UtcNow, timeout)) Lock(); };
            Application.AddMessageFilter(this);
            timer.Start();
        }
        private bool BelongsToSession(Form form)
        {
            while (form != null) { if (form == owner) return true; form = form.Owner; }
            return false;
        }
        public bool PreFilterMessage(ref Message message)
        {
            bool input = message.Msg >= 0x100 && message.Msg <= 0x109 || message.Msg >= 0x200 && message.Msg <= 0x20E || message.Msg >= 0xA0 && message.Msg <= 0xAD;
            if (!input || showing || disposed) return false;
            var control = Control.FromChildHandle(message.HWnd);
            if (control == null || !BelongsToSession(control.FindForm())) return false;
            if (user.LockIfIdle(DateTime.UtcNow, timeout)) { Lock(); return true; }
            user.Touch();
            return false;
        }
        private void Lock()
        {
            if (disposed || showing || owner.IsDisposed) return;
            showing = true;
            var forms = Application.OpenForms.Cast<Form>().Where(BelongsToSession).ToDictionary(f => f, f => f.Opacity);
            try
            {
                // Conceal records in the workspace and all of its open reports/editors.
                // Controls and bound edits stay alive; locking never reloads or saves them.
                foreach (var form in forms.Keys) form.Opacity = 0;
                while (!owner.IsDisposed && user.IsLocked)
                using (var dialog = new SessionLockForm(user))
                {
                    if (dialog.ShowDialog() == DialogResult.Abort)
                        owner.Close(); // Existing unsaved-work prompts remain authoritative.
                }
            }
            finally
            {
                foreach (var entry in forms) if (!entry.Key.IsDisposed) entry.Key.Opacity = entry.Value;
                showing = false;
            }
        }
        public void Dispose()
        {
            if (disposed) return;
            disposed = true;
            timer.Stop(); timer.Dispose(); Application.RemoveMessageFilter(this);
        }
    }
    internal sealed class SessionLockForm : Form
    {
        private bool unlocking;
        public SessionLockForm(UserSession user)
        {
            Text = "Workspace locked · Student Records";
            Font = new Font("Segoe UI", 10);
            AutoScaleDimensions = new SizeF(96, 96); AutoScaleMode = AutoScaleMode.Dpi;
            ClientSize = new Size(580, 300); StartPosition = FormStartPosition.CenterScreen;
            BackColor = Theme.Surface; MinimizeBox = false; MaximizeBox = false;
            var stack = Theme.Stack(); stack.Padding = new Padding(24); Controls.Add(stack);
            stack.Controls.Add(Theme.Label("Workspace locked", 21, true));
            stack.Controls.Add(Theme.Label("Enter your password to return. Your unsaved work is retained.", 9));
            var password = new TextBox { UseSystemPasswordChar = true, MaxLength = 32767 };
            Theme.Field(stack, "Password", password);
            var status = Theme.Label("", 9); status.MaximumSize = new Size(510, 0); stack.Controls.Add(status);
            var bar = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Top };
            var unlock = Theme.Button("Unlock", true); var signOut = Theme.Button("Sign out");
            bar.Controls.Add(unlock); bar.Controls.Add(signOut); stack.Controls.Add(bar);
            AcceptButton = unlock;
            unlock.Click += async (s, e) => {
                unlocking = true; unlock.Enabled = false; signOut.Enabled = false; password.Enabled = false;
                string value = password.Text; password.Clear();
                try
                {
                    if (await Task.Run(() => user.Unlock(value))) { DialogResult = DialogResult.OK; Close(); }
                    else status.Text = "Unable to unlock. Check your password or wait one minute. Changed account access requires signing out.";
                }
                catch (Exception error) { Infrastructure.SafeDiagnostics.Error("Unlock", error); status.Text = Infrastructure.Database.FailureMessage; }
                finally { unlocking = false; if (!IsDisposed) { unlock.Enabled = true; signOut.Enabled = true; password.Enabled = true; password.Focus(); } }
            };
            signOut.Click += (s, e) => { DialogResult = DialogResult.Abort; Close(); };
            FormClosing += (s, e) => { if (unlocking && user.IsLocked || DialogResult != DialogResult.OK && DialogResult != DialogResult.Abort) e.Cancel = true; };
            Load += (s, e) => ReportViewer.FitToWorkingArea(this, Screen.FromControl(this).WorkingArea, Screen.FromControl(this).WorkingArea);
        }
    }
}
