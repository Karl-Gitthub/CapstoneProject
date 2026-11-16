using System;
using System.IO;
using System.Text;

namespace CapstoneProject.Infrastructure
{
    public static class SafeDiagnostics
    {
        private static readonly object Gate = new object();
        public static void Error(string operation, Exception error)
        {
            // Never persist exception messages, SQL, credentials, input or record values.
            try
            {
                var folder = Path.Combine(Database.DirectoryPath, "diagnostics");
                lock (Gate)
                {
                    Directory.CreateDirectory(folder);
                    var path = Path.Combine(folder, "errors.log");
                    if (File.Exists(path) && new FileInfo(path).Length > 1024 * 1024)
                        File.WriteAllText(path, "", Encoding.UTF8);
                    File.AppendAllText(path, DateTime.UtcNow.ToString("o") + " " + operation + " " + error.GetType().Name + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
            catch (System.Security.SecurityException) { }
            catch (ArgumentException) { }
            catch (NotSupportedException) { }
        }
    }
}
