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
        public static string Dir()
        {
            return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MonitorVentoinhas", "history");
        }

        public static void Append(AppSettings settings, float cpu, float gpu, float rpm)
        {
            if (settings == null || !settings.HistoryEnabled) return;
            try
            {
                string dir = Dir();
                Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, DateTime.Now.ToString("yyyy-MM-dd") + ".csv");
                bool head = !File.Exists(file);
                using (StreamWriter w = new StreamWriter(file, true, Encoding.UTF8))
                {
                    if (head) w.WriteLine("time;cpu;gpu;rpm");
                    w.WriteLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + ";" +
                        cpu.ToString("0.##", CultureInfo.InvariantCulture) + ";" +
                        gpu.ToString("0.##", CultureInfo.InvariantCulture) + ";" +
                        rpm.ToString("0.##", CultureInfo.InvariantCulture));
                }
            }
            catch { }
        }

        public static void Prune(AppSettings settings)
        {
            if (settings == null) return;
            try
            {
                string dir = Dir();
                if (!Directory.Exists(dir)) return;
                int days = Math.Max(1, settings.HistoryDays);
                DateTime cutoff = DateTime.Now.Date.AddDays(-days);
                foreach (string f in Directory.GetFiles(dir, "*.csv"))
                {
                    string name = Path.GetFileNameWithoutExtension(f);
                    DateTime dt;
                    if (DateTime.TryParseExact(name, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out dt))
                    {
                        if (dt < cutoff) try { File.Delete(f); } catch { }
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
                        s.Time = t;
                        float v;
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
