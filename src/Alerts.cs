using System;
using System.Collections.Generic;
using System.IO;
using LibreHardwareMonitor.Hardware;

namespace MonitorVentoinhas
{
    /// <summary>Dispara avisos quando um sensor ultrapassa o limite e when volta ao normal.</summary>
    public static class AlertEngine
    {
        public static void Check(
            IList<AlertRule> rules,
            Func<string, ISensor> resolver,
            IDictionary<string, bool> active,
            Action<AlertRule, double, string> notify)
        {
            if (rules == null) return;
            foreach (AlertRule rule in rules)
            {
                if (rule == null || !rule.Enabled || string.IsNullOrEmpty(rule.SensorId)) continue;
                ISensor sensor = resolver(rule.SensorId);
                if (sensor == null || !sensor.Value.HasValue) continue;

                double value = sensor.Value.Value;
                bool wasActive = active.ContainsKey(rule.SensorId) && active[rule.SensorId];
                double hysteresis = Math.Max(1.0, Math.Abs(rule.Limit) * 0.02);

                if (!wasActive && value >= rule.Limit)
                {
                    active[rule.SensorId] = true;
                    notify(rule, value, "ALTO");
                }
                else if (wasActive && value <= rule.Limit - hysteresis)
                {
                    active[rule.SensorId] = false;
                    notify(rule, value, "NORMAL");
                }
            }
        }
    }

    /// <summary>Registro simples em CSV, com cabecalho criado na primeira linha.</summary>
    public static class CsvLogger
    {
        private const string Header = "data;origem;valor;unidade;evento";

        public static void Append(string path, string source, double value, string unit, string eventName)
        {
            try
            {
                bool writeHeader = !File.Exists(path) || new FileInfo(path).Length == 0;
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                using (StreamWriter w = new StreamWriter(path, true, System.Text.Encoding.UTF8))
                {
                    if (writeHeader) w.WriteLine(Header);
                    w.WriteLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + ";" +
                                Clean(source) + ";" +
                                value.ToString("0.##", System.Globalization.CultureInfo.InvariantCulture) + ";" +
                                Clean(unit) + ";" +
                                Clean(eventName));
                }
            }
            catch { }
        }

        private static string Clean(string text)
        {
            if (text == null) return "";
            return text.Replace(";", ",").Replace("\r", " ").Replace("\n", " ");
        }
    }
}
