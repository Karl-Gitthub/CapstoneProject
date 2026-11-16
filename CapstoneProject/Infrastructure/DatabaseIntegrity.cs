using System;
using System.Collections.Generic;
using System.Data;
using System.Data.OleDb;
using System.IO;
using System.Linq;

namespace CapstoneProject.Infrastructure
{
    public static class DatabaseIntegrity
    {
        private static readonly string[][] Required = {
            new[] { "app_enrollments", "student_id:TEXT(255)", "school_year:TEXT(30)", "semester_name:TEXT(30)", "enrollment_state:TEXT(30)" },
            new[] { "app_offerings", "program_code:TEXT(10)", "course_code:TEXT(255)", "school_year:TEXT(30)", "semester_name:TEXT(30)", "section_name:TEXT(80)", "faculty_id:TEXT(255)", "day_codes:TEXT(60)", "start_minute:LONG", "end_minute:LONG", "record_version:LONG" },
            new[] { "app_enrollment_lines", "enrollment_id:LONG", "offering_id:LONG" },
            new[] { "app_course_metadata", "course_id:LONG", "offering_id:LONG", "enrollment_id:LONG" }
        };
        public static DataTable Inspect()
        {
            var result = new DataTable(); result.Columns.Add("Issue"); result.Columns.Add("Count", typeof(int));
            Action<string, string, string> check = (file, label, sql) => {
                int count = Database.Query(file, sql).Rows.Count;
                if (count > 0) result.Rows.Add(label, count);
            };
            check(SchemaMigrator.Academic, "Enrollment lines missing their enrollment", "SELECT l.line_id FROM app_enrollment_lines l LEFT JOIN app_enrollments e ON l.enrollment_id=e.enrollment_id WHERE e.enrollment_id IS NULL");
            check(SchemaMigrator.Academic, "Enrollment lines missing their offering", "SELECT l.line_id FROM app_enrollment_lines l LEFT JOIN app_offerings o ON l.offering_id=o.offering_id WHERE o.offering_id IS NULL");
            check(SchemaMigrator.Academic, "Duplicate enrollment selections", "SELECT enrollment_id,offering_id FROM app_enrollment_lines GROUP BY enrollment_id,offering_id HAVING COUNT(*)>1");
            foreach (var parent in new[] { new[] { "course_id", "tbl_Course", "course_id" }, new[] { "offering_id", "app_offerings", "offering_id" }, new[] { "enrollment_id", "app_enrollments", "enrollment_id" } })
                check(SchemaMigrator.Academic, "Course metadata missing " + parent[0], "SELECT m.course_id FROM app_course_metadata m LEFT JOIN " + parent[1] + " p ON m." + parent[0] + "=p." + parent[2] + " WHERE p." + parent[2] + " IS NULL");
            check(SchemaMigrator.Academic, "Offerings missing their faculty", "SELECT o.offering_id FROM app_offerings o LEFT JOIN tbl_FacultyDetail f ON o.faculty_id=f.fac_id WHERE f.fac_id IS NULL");
            foreach (var table in Required)
                check(SchemaMigrator.Academic, table[0] + " has missing required values", "SELECT * FROM " + table[0] + " WHERE " + string.Join(" OR ", table.Skip(1).Select(c => c.Split(':')[0] + " IS NULL")));
            check(SchemaMigrator.Accounts, "Duplicate account names", "SELECT login_user FROM tbl_UserLogin GROUP BY login_user HAVING COUNT(*)>1");
            check(SchemaMigrator.Accounts, "Missing account names", "SELECT ID FROM tbl_UserLogin WHERE login_user IS NULL OR Trim(login_user)=''");
            foreach (var spec in new[] { new[] { SchemaMigrator.Accounts, "tbl_UserLogin", "login_user" }, new[] { SchemaMigrator.Academic, "tbl_FacultyDetail", "fac_id" } })
            {
                using (var db = Database.Open(spec[0]))
                    if (db.GetSchema("Columns").AsEnumerable().Any(r => Convert.ToString(r["TABLE_NAME"]) == spec[1] && Convert.ToString(r["COLUMN_NAME"]) == spec[2] && Convert.ToInt32(r["DATA_TYPE"]) == 203))
                        result.Rows.Add("Legacy Memo key needs a separately reviewed typed migration: " + spec[1] + "." + spec[2], 1);
            }
            // Cross-file relationships cannot be foreign keys in this Access layout.
            // Inspect them explicitly without changing or displaying personal records.
            var identities = new HashSet<string>(Database.Query(SchemaMigrator.Students, "SELECT studid FROM tbl_BSITStud_Detail").AsEnumerable().Select(r => Convert.ToString(r[0])), StringComparer.OrdinalIgnoreCase);
            int missing = Database.Query(SchemaMigrator.Academic, "SELECT student_id FROM app_enrollments").AsEnumerable().Count(r => !identities.Contains(Convert.ToString(r[0])));
            if (missing > 0) result.Rows.Add("Enrollments missing a primary student identity", missing);
            return result;
        }
        public static string ApplyConstraints()
        {
            using (DataMaintenance.Lease(true))
            {
                if (Inspect().Rows.Count > 0) throw new InvalidOperationException("Integrity inspection found inconsistent data. No repair or migration was performed. Review the inspection counts first.");
                string backup = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(Database.DirectoryPath)), "maintenance-backups", Guid.NewGuid().ToString("N"));
                DataMaintenance.BackupUnderLease(backup);
                using (var db = Database.Open(SchemaMigrator.Academic))
                {
                    foreach (var table in Required)
                    foreach (var column in table.Skip(1))
                    {
                        var parts = column.Split(':');
                        RequireColumn(db, table[0], parts[0], parts[1]);
                    }
                    AddIndex(db, "UX_enrollment_selection", "CREATE UNIQUE INDEX UX_enrollment_selection ON app_enrollment_lines(enrollment_id,offering_id)");
                    AddIndex(db, "IX_metadata_offering", "CREATE INDEX IX_metadata_offering ON app_course_metadata(offering_id)");
                    AddIndex(db, "IX_metadata_enrollment", "CREATE INDEX IX_metadata_enrollment ON app_course_metadata(enrollment_id)");
                    AddIndex(db, "IX_offerings_term", "CREATE INDEX IX_offerings_term ON app_offerings(program_code,school_year,semester_name)");
                    foreach (var spec in new[] {
                        new[] { "FK_line_enrollment", "app_enrollment_lines", "enrollment_id", "app_enrollments", "enrollment_id" },
                        new[] { "FK_line_offering", "app_enrollment_lines", "offering_id", "app_offerings", "offering_id" },
                        new[] { "FK_meta_course", "app_course_metadata", "course_id", "tbl_Course", "course_id" },
                        new[] { "FK_meta_offering", "app_course_metadata", "offering_id", "app_offerings", "offering_id" },
                        new[] { "FK_meta_enrollment", "app_course_metadata", "enrollment_id", "app_enrollments", "enrollment_id" },
                        new[] { "FK_offering_faculty", "app_offerings", "faculty_id", "tbl_FacultyDetail", "fac_id" }
                    })
                    {
                        var constraints = db.GetOleDbSchemaTable(OleDbSchemaGuid.Foreign_Keys, null);
                        if (!constraints.AsEnumerable().Any(r => Convert.ToString(r["FK_NAME"]) == spec[0]))
                            Database.Execute(db, null, "ALTER TABLE " + spec[1] + " ADD CONSTRAINT " + spec[0] + " FOREIGN KEY (" + spec[2] + ") REFERENCES " + spec[3] + "(" + spec[4] + ")");
                    }
                }
                using (var db = Database.Open(SchemaMigrator.Accounts))
                {
                    RequireColumn(db, "tbl_UserLogin", "login_user", "TEXT(255)");
                    AddIndex(db, "UX_login_user", "CREATE UNIQUE INDEX UX_login_user ON tbl_UserLogin(login_user)");
                }
                return backup;
            }
        }
        private static void AddIndex(OleDbConnection db, string name, string sql)
        {
            if (!db.GetSchema("Indexes").AsEnumerable().Any(r => Convert.ToString(r["INDEX_NAME"]) == name)) Database.Execute(db, null, sql);
        }
        private static void RequireColumn(OleDbConnection db, string table, string column, string type)
        {
            if (db.GetSchema("Columns").AsEnumerable().Any(r => Convert.ToString(r["TABLE_NAME"]) == table && Convert.ToString(r["COLUMN_NAME"]) == column && Convert.ToBoolean(r["IS_NULLABLE"])))
                Database.Execute(db, null, "ALTER TABLE " + table + " ALTER COLUMN " + column + " " + type + " NOT NULL");
        }
    }
}
