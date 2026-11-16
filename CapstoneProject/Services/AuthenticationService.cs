using System;
using System.Security.Cryptography;
using System.Linq;
using CapstoneProject.Infrastructure;

namespace CapstoneProject.Services
{
    public sealed class UserSession
    {
        public string Username
        {
            get; private set;
        }
        public string Role
        {
            get; private set;
        }
        public int AccountId
        {
            get; internal set;
        }
        public int Version
        {
            get; internal set;
        }
        public bool MustChangePassword
        {
            get; internal set;
        }
        public bool IsLocked { get; internal set; }
        public DateTime LastActivityUtc { get; private set; } = DateTime.UtcNow;
        public void Touch() { if (!IsLocked) LastActivityUtc = DateTime.UtcNow; }
        public bool LockIfIdle(DateTime now, TimeSpan timeout)
        {
            if (timeout <= TimeSpan.Zero) throw new ArgumentOutOfRangeException(nameof(timeout));
            if (now - LastActivityUtc >= timeout) IsLocked = true;
            return IsLocked;
        }
        public bool Unlock(string password)
        {
            var verified = new AuthenticationService().SignIn(Username, password);
            if (verified == null || verified.AccountId != AccountId || verified.Version != Version || verified.Role != Role || verified.FacultyId != FacultyId)
                return false;
            IsLocked = false;
            Touch();
            return true;
        }
        public string FacultyId
        {
            get; internal set;
        }
        public UserSession(string username, string role)
        {
            Username = username;
            Role = role;
        }
    }
    public sealed class AuthenticationService
    {
        public UserSession SignIn(string username, string password)
        {
            if (string.IsNullOrWhiteSpace(username) || username.Trim().Length > 255 || string.IsNullOrEmpty(password))
                return null;
            username = username.Trim();
            string key;
            using (var hash = SHA256.Create())
                key = BitConverter.ToString(hash.ComputeHash(System.Text.Encoding.UTF8.GetBytes(username.ToUpperInvariant()))).Replace("-", "");
            using (var connection = Database.Open("dbUserManagement.accdb"))
            using (var transaction = connection.BeginTransaction())
            {
                Database.Execute(connection, transaction, "UPDATE app_security_lock SET revision=revision+1 WHERE lock_key='authentication'");
                var attempts = Database.Query(connection, transaction, "SELECT failed_count,locked_until FROM app_login_attempts WHERE login_key=?", key);
                if (attempts.Rows.Count == 1 && attempts.Rows[0]["locked_until"] != DBNull.Value && Convert.ToDateTime(attempts.Rows[0]["locked_until"]) > DateTime.UtcNow)
                    return null;
                int id, version;
                string stored, role, faculty;
                bool disabled, mustChange;
                using (var command = Database.Command(connection, transaction, "SELECT ID,login_password,login_usertype,app_disabled,app_must_change,app_faculty_id,app_version FROM tbl_UserLogin WHERE login_user = ?", username))
                using (var reader = command.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        reader.Close();
                        Failed(connection, transaction, key, attempts);
                        return null;
                    }
                    id = Convert.ToInt32(reader[0]);
                    stored = Convert.ToString(reader[1]);
                    role = Convert.ToString(reader[2]);
                    disabled = reader[3] != DBNull.Value && Convert.ToBoolean(reader[3]);
                    mustChange = reader[4] != DBNull.Value && Convert.ToBoolean(reader[4]);
                    faculty = Convert.ToString(reader[5]);
                    version = reader[6] == DBNull.Value ? 0 : Convert.ToInt32(reader[6]);
                    if (reader.Read())
                    {
                        reader.Close();
                        Failed(connection, transaction, key, attempts);
                        return null; // Ambiguous account names fail closed.
                    }
                }
                if (disabled || !PasswordHash.Verify(password, stored) || !AccountAdministration.Roles.Contains(role))
                {
                    Failed(connection, transaction, key, attempts);
                    return null;
                }
                if (!stored.StartsWith("pbkdf2$", StringComparison.Ordinal))
                    Database.Execute(connection, transaction, "UPDATE tbl_UserLogin SET login_password = ? WHERE ID = ? AND login_password = ?", PasswordHash.Create(password), id, stored);
                Database.Execute(connection, transaction, "DELETE FROM app_login_attempts WHERE login_key=?", key);
                transaction.Commit();
                return new UserSession(username, role) { AccountId = id, Version = version, MustChangePassword = mustChange, FacultyId = string.IsNullOrWhiteSpace(faculty) ? username : faculty };
            }
        }
        private static void Failed(System.Data.OleDb.OleDbConnection db, System.Data.OleDb.OleDbTransaction transaction, string key, System.Data.DataTable attempts)
        {
            int count = attempts.Rows.Count == 0 || attempts.Rows[0]["locked_until"] != DBNull.Value ? 1 : Convert.ToInt32(attempts.Rows[0]["failed_count"]) + 1;
            object until = count >= 5 ? (object)DateTime.UtcNow.AddMinutes(1) : DBNull.Value;
            if (attempts.Rows.Count == 0)
                Database.Execute(db, transaction, "INSERT INTO app_login_attempts(login_key,failed_count,locked_until) VALUES (?,?,?)", key, count, until);
            else
                Database.Execute(db, transaction, "UPDATE app_login_attempts SET failed_count=?,locked_until=? WHERE login_key=?", count, until, key);
            transaction.Commit();
        }
    }
    public static class PasswordHash
    {
        private const int Iterations = 210000;
        public static string Create(string password)
        {
            byte[] salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
                rng.GetBytes(salt);
            using (var derive = new Rfc2898DeriveBytes(password, salt, Iterations, HashAlgorithmName.SHA256))
                return "pbkdf2$" + Iterations + "$" + Convert.ToBase64String(salt) + "$" + Convert.ToBase64String(derive.GetBytes(32));
        }
        public static bool Verify(string password, string stored)
        {
            if (password == null || stored == null)
                return false;
            if (!stored.StartsWith("pbkdf2$", StringComparison.Ordinal))
                return ConstantEquals(System.Text.Encoding.UTF8.GetBytes(password), System.Text.Encoding.UTF8.GetBytes(stored));
            try
            {
                var parts = stored.Split('$');
                int iterations;
                if (parts.Length != 4 || !int.TryParse(parts[1], out iterations) || iterations < 100000 || iterations > 1000000)
                    return false;
                using (var derive = new Rfc2898DeriveBytes(password, Convert.FromBase64String(parts[2]), iterations, HashAlgorithmName.SHA256))
                    return ConstantEquals(derive.GetBytes(32), Convert.FromBase64String(parts[3]));
            }
            catch (FormatException) { return false; }
            catch (ArgumentException) { return false; }
        }
        private static bool ConstantEquals(byte[] a, byte[] b)
        {
            int difference = a.Length ^ b.Length;
            for (int i = 0; i < Math.Min(a.Length, b.Length); i++)
                difference |= a[i] ^ b[i];
            return difference == 0;
        }
    }
}
