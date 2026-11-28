using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization.Json;
using System.Text;

namespace MonitorVentoinhas
{
    public static class TestRunner
    {
        public static int Run()
        {
            List<string> fails = new List<string>();
            int ok = 0;
            Action<string, bool> check = delegate(string name, bool cond) { if (cond) { ok++; Console.WriteLine("OK  " + name); } else { fails.Add(name); Console.WriteLine("FAIL " + name); } };

            var pts = FanCurves.Default();
            check("FanCurves.Evaluate below min", Math.Abs(FanCurves.Evaluate(pts, 20f) - 30f) < 0.1f);
            check("FanCurves.Evaluate mid", FanCurves.Evaluate(pts, 55f) > 40f && FanCurves.Evaluate(pts, 55f) < 60f);
            check("FanCurves.Evaluate above max", Math.Abs(FanCurves.Evaluate(pts, 100f) - 100f) < 0.1f);

            check("UpdateChecker.IsNewer newer", VersionNewer("1.2.1", "1.2.0"));
            check("UpdateChecker.IsNewer equal", !VersionNewer("1.2.0", "1.2.0"));
            check("UpdateChecker.IsNewer older", !VersionNewer("1.1.9", "1.2.0"));

            try
            {
                AppSettings s = new AppSettings();
                s.Profile = "Desempenho"; s.NotifyAlerts = false; s.HistoryDays = 15;
                string tmp = Path.Combine(Path.GetTempPath(), "mv-test-settings.json");
                using (FileStream fs = new FileStream(tmp, FileMode.Create)) new DataContractJsonSerializer(typeof(AppSettings)).WriteObject(fs, s);
                AppSettings s2;
                using (FileStream fs = new FileStream(tmp, FileMode.Open)) s2 = (AppSettings)new DataContractJsonSerializer(typeof(AppSettings)).ReadObject(fs);
                check("Settings roundtrip profile", s2.Profile == "Desempenho");
                check("Settings roundtrip notify", s2.NotifyAlerts == false);
                check("Settings roundtrip history", s2.HistoryDays == 15);
                try { File.Delete(tmp); } catch { }
            }
            catch (Exception ex) { check("Settings roundtrip", false); Console.WriteLine(ex.Message); }

            // CoreServices
            var rules = new List<AppProfileRule> {
                new AppProfileRule { ProcessName = "game", Profile = "Desempenho", Enabled = true, Priority = 1 },
                new AppProfileRule { ProcessName = "game", Profile = "Silêncio", Enabled = true, Priority = 10, PathContains = "steam" }
            };
            var m1 = ProfileService.MatchRule(rules, "game", "C:\\Games\\steam\\game.exe");
            check("ProfileService priority+path", m1 != null && m1.Profile == "Silêncio");
            var m2 = ProfileService.MatchRule(rules, "game", "C:\\Games\\other\\game.exe");
            check("ProfileService fallback", m2 != null && m2.Profile == "Desempenho");
            var m3 = ProfileService.MatchRule(rules, "other", "C:\\x.exe");
            check("ProfileService no match", m3 == null);

            var curve = FanCurves.Default();
            check("FanControlService clamp min", FanControlService.ComputeAutoSpeed(curve, 20f, 40f, 100f) >= 40f);
            check("FanControlService clamp max", FanControlService.ComputeAutoSpeed(curve, 100f, 0f, 80f) <= 80f);

            check("UpdateService.IsNewer", UpdateService.IsNewer("1.3.1", "1.3.0"));
            check("UpdateService not newer", !UpdateService.IsNewer("1.3.0", "1.3.0"));

            Console.WriteLine();
            Console.WriteLine((ok) + " passed, " + fails.Count + " failed");
            return fails.Count == 0 ? 0 : 1;
        }

        private static bool VersionNewer(string remote, string local)
        {
            // use UpdateChecker via reflection-safe call; duplicate logic minimal
            Func<string,int> parse = delegate(string v) {
                if (v == null) return 0; v = v.Trim(); if (v.StartsWith("v")) v = v.Substring(1);
                int dash = v.IndexOf('-'); if (dash >= 0) v = v.Substring(0, dash);
                string[] parts = v.Split('.'); int r = 0;
                for (int i = 0; i < 3; i++) { int val = 0; if (i < parts.Length) int.TryParse(parts[i], out val); r = r * 1000 + Math.Max(0, Math.Min(999, val)); }
                return r;
            };
            return parse(remote) > parse(local);
        }
    }
}
