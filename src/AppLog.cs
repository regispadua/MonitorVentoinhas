using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace MonitorVentoinhas
{
    public static class AppLog
    {
        private static readonly object gate = new object();
        private static string LogDir()
        {
            string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "MonitorVentoinhas", "logs");
            Directory.CreateDirectory(dir);
            return dir;
        }

        public static void Event(string type, string message, string data = null)
        {
            try
            {
                string line = "{" +
                    "\"ts\":\"" + Esc(DateTime.Now.ToString("yyyy-MM-ddTHH:mm:ss.fffK")) + "\"," +
                    "\"type\":\"" + Esc(type ?? "event") + "\"," +
                    "\"message\":\"" + Esc(message ?? "") + "\"" +
                    (data != null ? ",\"data\":\"" + Esc(data) + "\"" : "") +
                    "}";
                lock (gate)
                {
                    string file = Path.Combine(LogDir(), DateTime.Now.ToString("yyyy-MM-dd") + ".jsonl");
                    File.AppendAllText(file, line + Environment.NewLine, Encoding.UTF8);
                }
            }
            catch { }
        }

        public static void Error(string where, Exception ex)
        {
            Event("error", where, ex != null ? ex.ToString() : "erro");
        }

        private static string Esc(string s)
        {
            if (s == null) return "";
            StringBuilder sb = new StringBuilder(s.Length + 8);
            foreach (char c in s)
            {
                switch (c)
                {
                    case '\\': sb.Append("\\\\"); break;
                    case '"': sb.Append("\\\""); break;
                    case '\n': sb.Append("\\n"); break;
                    case '\r': sb.Append("\\r"); break;
                    case '\t': sb.Append("\\t"); break;
                    default:
                        if (c < 32) sb.Append("\\u" + ((int)c).ToString("x4"));
                        else sb.Append(c);
                        break;
                }
            }
            return sb.ToString();
        }
    }
}
