using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Web.Script.Serialization;

namespace CapstoneProject.Infrastructure
{
    public static class DataMaintenance
    {
        public static readonly string[] Files = { SchemaMigrator.Students, SchemaMigrator.Accounts, SchemaMigrator.Academic, SchemaMigrator.Catalog, "db_Temp_RegForm.accdb" };
        public static IDisposable Lease(bool exclusive)
        {
            return new FileStream(Path.Combine(Database.DirectoryPath, ".capstone-use.lock"), FileMode.OpenOrCreate, FileAccess.ReadWrite, exclusive ? FileShare.None : FileShare.ReadWrite);
        }
        public sealed class Entry { public string name; public string sha256; }
        public sealed class Manifest { public string kind; public int version; public bool? demo; public string createdUtc; public Entry[] files; }
        private static string Hash(Stream stream)
        {
            stream.Position = 0;
            using (var hash = SHA256.Create()) return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "");
        }
        private static void NewDirectory(string path)
        {
            if (Directory.Exists(path) || File.Exists(path)) throw new IOException("Choose a new destination directory. Existing files were preserved.");
            Directory.CreateDirectory(path);
        }
        private static Dictionary<string, FileStream> OpenSet(string directory)
        {
            var result = new Dictionary<string, FileStream>();
            try
            {
                foreach (var name in Files)
                {
                    string path = Path.Combine(directory, name);
                    if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) throw new IOException("Database links are not supported for maintenance.");
                    result.Add(name, new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read));
                }
                return result;
            }
            catch { foreach (var stream in result.Values) stream.Dispose(); throw; }
        }
        private static void Copy(Stream source, string target)
        {
            source.Position = 0;
            using (var output = new FileStream(target, FileMode.CreateNew, FileAccess.Write, FileShare.None)) source.CopyTo(output);
        }
        public static void Backup(string destination)
        {
            using (Lease(true)) BackupUnderLease(destination);
        }
        internal static void BackupUnderLease(string destination)
        {
            using (DemoSession.Open())
            {
            var streams = OpenSet(Database.DirectoryPath);
            try
            {
                NewDirectory(destination);
                var entries = new List<Entry>();
                foreach (var pair in streams)
                {
                    Copy(pair.Value, Path.Combine(destination, pair.Key));
                    var expected = Hash(pair.Value);
                    using (var copy = File.OpenRead(Path.Combine(destination, pair.Key)))
                        if (Hash(copy) != expected) throw new IOException("Backup verification failed; this backup is incomplete.");
                    entries.Add(new Entry { name = pair.Key, sha256 = expected });
                }
                var manifest = new Manifest { kind = "capstone-five-database-backup", version = 2, demo = DemoSession.Enabled, createdUtc = DateTime.UtcNow.ToString("o"), files = entries.ToArray() };
                using (var output = new StreamWriter(new FileStream(Path.Combine(destination, "backup.json"), FileMode.CreateNew)))
                    output.Write(new JavaScriptSerializer().Serialize(manifest));
            }
            finally { foreach (var stream in streams.Values) stream.Dispose(); }
            }
        }
        public static void Restore(string backup, string destination)
        {
            var manifest = new JavaScriptSerializer().Deserialize<Manifest>(File.ReadAllText(Path.Combine(backup, "backup.json")));
            if (manifest == null || manifest.kind != "capstone-five-database-backup" || manifest.version != 2 || !manifest.demo.HasValue || manifest.files == null || manifest.files.Any(e => e == null) || manifest.files.Length != Files.Length || !manifest.files.Select(e => e.name).OrderBy(x => x).SequenceEqual(Files.OrderBy(x => x)))
                throw new InvalidDataException("The backup manifest does not describe the required database set.");
            destination = Path.GetFullPath(destination);
            string parent = Path.GetDirectoryName(destination), marker = Path.Combine(parent, ".demo-session");
            if (manifest.demo.Value)
            {
                if (!string.Equals(Path.GetFileName(destination), "data", StringComparison.OrdinalIgnoreCase) || Directory.Exists(parent) && Directory.EnumerateFileSystemEntries(parent).Any())
                    throw new InvalidDataException("Restore a demo into a new empty session directory ending in data. Demo classification must be preserved.");
            }
            else if (File.Exists(marker)) throw new InvalidDataException("Working data cannot be restored into a demo session. Choose a new separate destination.");
            var streams = OpenSet(backup);
            try
            {
                foreach (var entry in manifest.files)
                    if (Hash(streams[entry.name]) != entry.sha256) throw new InvalidDataException("Backup checksum mismatch. Existing files were preserved.");
                NewDirectory(destination);
                foreach (var entry in manifest.files)
                {
                    Copy(streams[entry.name], Path.Combine(destination, entry.name));
                    using (var copy = File.OpenRead(Path.Combine(destination, entry.name)))
                        if (Hash(copy) != entry.sha256) throw new IOException("Restored database verification failed. Do not use this incomplete destination.");
                }
                if (manifest.demo.Value)
                    using (var output = new StreamWriter(new FileStream(marker, FileMode.CreateNew))) output.Write(DemoSession.Marker);
                File.WriteAllText(Path.Combine(destination, "restore-complete.json"), new JavaScriptSerializer().Serialize(manifest));
            }
            finally { foreach (var stream in streams.Values) stream.Dispose(); }
        }
    }
}
