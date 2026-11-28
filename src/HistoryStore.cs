using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace MonitorVentoinhas
{
    public class HistorySample
    {
        public DateTime Time;
        public float Cpu;
        public float Gpu;
        public float Rpm;
    }

    public static class HistoryStore
    {
        private static long ToUnix(DateTimeOffset dto) { return (long)(dto.UtcDateTime - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds; }
        private static DateTime FromUnix(long s) { return new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddSeconds(s).ToLocalTime(); }
        public static string Dir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MonitorVentoinhas", "history");
        }

        private static string DbPath() { return Path.Combine(Dir(), "history.db"); }

        private static SqliteMini OpenDb()
        {
            try
            {
                Directory.CreateDirectory(Dir());
                SqliteMini db = SqliteMini.Open(DbPath());
                if (db == null) return null;
                db.Exec("CREATE TABLE IF NOT EXISTS samples(ts INTEGER NOT NULL,cpu REAL,gpu REAL,rpm REAL); CREATE INDEX IF NOT EXISTS idx_samples_ts ON samples(ts);");
                return db;
            }
            catch { return null; }
        }

        public static void Append(AppSettings settings, float cpu, float gpu, float rpm)
        {
            if (settings == null || !settings.HistoryEnabled) return;
            try
            {
                using (SqliteMini db = OpenDb())
                {
                    if (db != null)
                    {
                        IntPtr stmt = db.Prepare("INSERT INTO samples(ts,cpu,gpu,rpm) VALUES(?,?,?,?)");
                        if (stmt != IntPtr.Zero)
                        {
                            db.BindLong(stmt, 1, ToUnix(DateTimeOffset.Now));
                            db.BindDouble(stmt, 2, cpu);
                            db.BindDouble(stmt, 3, gpu);
                            db.BindDouble(stmt, 4, rpm);
                            db.Done(stmt);
                            db.Finalize(stmt);
                        }
                        return;
                    }
                }
            }
            catch { }
            // fallback CSV
            try
            {
                string dir = Dir(); Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, DateTime.Now.ToString("yyyy-MM-dd") + ".csv");
                bool head = !File.Exists(file);
                using (StreamWriter w = new StreamWriter(file, true, Encoding.UTF8))
                {
                    if (head) w.WriteLine("time;cpu;gpu;rpm");
                    w.WriteLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + ";" + cpu.ToString("0.##", CultureInfo.InvariantCulture) + ";" + gpu.ToString("0.##", CultureInfo.InvariantCulture) + ";" + rpm.ToString("0.##", CultureInfo.InvariantCulture));
                }
            }
            catch { }
        }

        public static void Prune(AppSettings settings)
        {
            if (settings == null) return;
            try
            {
                int days = Math.Max(1, settings.HistoryDays);
                long cutoff = ToUnix(DateTimeOffset.Now.AddDays(-days));
                using (SqliteMini db = OpenDb())
                {
                    if (db != null)
                    {
                        IntPtr stmt = db.Prepare("DELETE FROM samples WHERE ts < ?");
                        if (stmt != IntPtr.Zero) { db.BindLong(stmt, 1, cutoff); db.Done(stmt); db.Finalize(stmt); }
                    }
                }
                // also prune old CSV files
                string dir = Dir();
                if (Directory.Exists(dir))
                {
                    DateTime c = DateTime.Now.Date.AddDays(-days);
                    foreach (string f in Directory.GetFiles(dir, "*.csv"))
                    {
                        string name = Path.GetFileNameWithoutExtension(f);
                        DateTime dt;
                        if (DateTime.TryParseExact(name, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                            if (dt < c) try { File.Delete(f); } catch { }
                    }
                }
            }
            catch { }
        }

        public static List<HistorySample> LoadDays(int days)
        {
            List<HistorySample> list = new List<HistorySample>();
            try
            {
                long from = ToUnix(new DateTimeOffset(DateTime.Now.Date.AddDays(-Math.Max(1, days) + 1)));
                using (SqliteMini db = OpenDb())
                {
                    if (db != null)
                    {
                        IntPtr stmt = db.Prepare("SELECT ts,cpu,gpu,rpm FROM samples WHERE ts >= ? ORDER BY ts ASC");
                        if (stmt != IntPtr.Zero)
                        {
                            db.BindLong(stmt, 1, from);
                            while (db.Step(stmt))
                            {
                                HistorySample s = new HistorySample();
                                s.Time = FromUnix(db.ColLong(stmt, 0));
                                s.Cpu = (float)db.ColDouble(stmt, 1);
                                s.Gpu = (float)db.ColDouble(stmt, 2);
                                s.Rpm = (float)db.ColDouble(stmt, 3);
                                list.Add(s);
                            }
                            db.Finalize(stmt);
                        }
                        if (list.Count > 0) return list;
                    }
                }
            }
            catch { }

            // fallback read CSV
            try
            {
                string dir = Dir();
                if (!Directory.Exists(dir)) return list;
                DateTime from = DateTime.Now.Date.AddDays(-Math.Max(1, days) + 1);
                string[] files = Directory.GetFiles(dir, "*.csv");
                Array.Sort(files);
                foreach (string f in files)
                {
                    string name = Path.GetFileNameWithoutExtension(f);
                    DateTime dt;
                    if (!DateTime.TryParseExact(name, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt)) continue;
                    if (dt < from) continue;
                    foreach (string line in File.ReadAllLines(f))
                    {
                        if (string.IsNullOrWhiteSpace(line) || line.StartsWith("time;")) continue;
                        string[] p = line.Split(';');
                        if (p.Length < 4) continue;
                        HistorySample s = new HistorySample();
                        DateTime t;
                        if (!DateTime.TryParse(p[0], CultureInfo.InvariantCulture, DateTimeStyles.AssumeLocal, out t)) continue;
                        s.Time = t; float v;
                        if (float.TryParse(p[1], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) s.Cpu = v;
                        if (float.TryParse(p[2], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) s.Gpu = v;
                        if (float.TryParse(p[3], NumberStyles.Float, CultureInfo.InvariantCulture, out v)) s.Rpm = v;
                        list.Add(s);
                    }
                }
            }
            catch { }
            return list;
        }
    }
}
