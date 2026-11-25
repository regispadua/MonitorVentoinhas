using System;
using System.IO;
using System.Net;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Windows.Forms;

namespace MonitorVentoinhas
{
    [DataContract]
    public class UpdateInfo
    {
        [DataMember(Order = 1)] public string Version = "1.0.0";
        [DataMember(Order = 2)] public string Url = "";
        [DataMember(Order = 3)] public string Notes = "";
    }

    public static class UpdateChecker
    {
        public const string AppVersion = "1.1.8";
        public const string AppDate = "25/11/2026";
        public const string AppAuthor = "Regis Padua";

        public static UpdateInfo Check()
        {
            string urlFile = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "MonitorVentoinhas", "updateUrl.txt");
            if (File.Exists(urlFile))
            {
                string url = File.ReadAllText(urlFile).Trim();
                if (url.StartsWith("http", StringComparison.OrdinalIgnoreCase))
                {
                    try
                    {
                        using (WebClient client = new WebClient())
                            return Parse(client.DownloadString(url));
                    }
                    catch
                    {
                        return null;
                    }
                }
            }

            string[] paths = new string[] {
                Path.Combine(Application.StartupPath, "update.json"),
                Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                    "MonitorVentoinhas", "update.json")
            };
            foreach (string path in paths)
            {
                if (File.Exists(path)) return Parse(File.ReadAllText(path));
            }
            return null;
        }

        public static bool IsNewer(UpdateInfo info)
        {
            if (info == null || string.IsNullOrEmpty(info.Version)) return false;
            return ParseVersion(info.Version) > ParseVersion(AppVersion);
        }

        private static UpdateInfo Parse(string json)
        {
            try
            {
                using (MemoryStream ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json)))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(UpdateInfo));
                    return ser.ReadObject(ms) as UpdateInfo;
                }
            }
            catch
            {
                return null;
            }
        }

        private static int ParseVersion(string version)
        {
            string[] parts = version.Split('.');
            int result = 0;
            for (int i = 0; i < 3; i++)
            {
                int value = 0;
                if (i < parts.Length) int.TryParse(parts[i], out value);
                result = result * 1000 + Math.Max(0, Math.Min(999, value));
            }
            return result;
        }
    }
}
