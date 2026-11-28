using System;
using System.Collections.Generic;

namespace MonitorVentoinhas
{
    public static class ProfileService
    {
        public static AppProfileRule MatchRule(IEnumerable<AppProfileRule> rules, string processName, string processPath)
        {
            AppProfileRule best = null;
            int bestPriority = int.MinValue;
            if (rules == null) return null;
            foreach (AppProfileRule rule in rules)
            {
                if (rule == null || !rule.Enabled || string.IsNullOrEmpty(rule.ProcessName)) continue;
                bool nameMatch = !string.IsNullOrEmpty(processName) && string.Equals(processName, rule.ProcessName, StringComparison.OrdinalIgnoreCase);
                bool pathOk = string.IsNullOrEmpty(rule.PathContains) || (!string.IsNullOrEmpty(processPath) && processPath.IndexOf(rule.PathContains, StringComparison.OrdinalIgnoreCase) >= 0);
                if (!nameMatch || !pathOk) continue;
                if (rule.Priority < bestPriority) continue;
                bestPriority = rule.Priority;
                best = rule;
            }
            return best;
        }
    }

    public static class FanControlService
    {
        public static float ComputeAutoSpeed(List<CurvePoint> curve, float temp, float minPct, float maxPct)
        {
            float speed = FanCurves.Evaluate(curve, temp);
            if (speed < minPct) speed = minPct;
            if (speed > maxPct) speed = maxPct;
            if (speed < 0f) speed = 0f;
            return speed;
        }
    }

    public static class UpdateService
    {
        public static bool IsNewer(string remote, string local)
        {
            Func<string, int> parse = delegate(string v)
            {
                if (v == null) return 0; v = v.Trim();
                if (v.StartsWith("v", StringComparison.OrdinalIgnoreCase)) v = v.Substring(1);
                int dash = v.IndexOf('-'); if (dash >= 0) v = v.Substring(0, dash);
                string[] parts = v.Split('.'); int r = 0;
                for (int i = 0; i < 3; i++) { int val = 0; if (i < parts.Length) int.TryParse(parts[i], out val); r = r * 1000 + Math.Max(0, Math.Min(999, val)); }
                return r;
            };
            return parse(remote) > parse(local);
        }
    }
}
