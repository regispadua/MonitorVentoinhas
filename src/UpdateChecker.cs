using System;
using System.Collections.Generic;
using System.Diagnostics;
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
        [DataMember(Order = 4)] public string DownloadUrl = "";
        [DataMember(Order = 5)] public string AssetName = "";
        [DataMember(Order = 6)] public long Size;
    }

    [DataContract]
    internal class GitHubRelease
    {
        [DataMember(Name = "tag_name")] public string TagName = null;
        [DataMember(Name = "body")] public string Body = null;
        [DataMember(Name = "html_url")] public string HtmlUrl = null;
        [DataMember(Name = "assets")] public List<GitHubAsset> Assets = null;
    }

    [DataContract]
    internal class GitHubAsset
    {
        [DataMember(Name = "name")] public string Name = null;
        [DataMember(Name = "browser_download_url")] public string BrowserDownloadUrl = null;
        [DataMember(Name = "size")] public long Size = 0;
    }

    /// <summary>WebClient com timeout para nao travar a interface quando a rede falha.</summary>
    internal class TimeoutWebClient : WebClient
    {
        private readonly int timeoutMs;
        public TimeoutWebClient(int timeoutMs) { this.timeoutMs = timeoutMs; }

        protected override WebRequest GetWebRequest(Uri address)
        {
            WebRequest request = base.GetWebRequest(address);
            if (request != null)
            {
                request.Timeout = timeoutMs;
                HttpWebRequest http = request as HttpWebRequest;
                if (http != null) http.ReadWriteTimeout = timeoutMs;
            }
            return request;
        }
    }

    public static class UpdateChecker
    {
        public const string AppVersion = "1.1.12";
        public const string AppDate = "28/11/2026";
        public const string AppAuthor = "Regis Padua";

        public const string GitHubOwner = "regispadua";
        public const string GitHubRepo = "MonitorVentoinhas";

        /// <summary>Consulta sempre a release mais recente publicada no GitHub.</summary>
        public static UpdateInfo Check()
        {
            try
            {
                // GitHub exige TLS 1.2 em Windows 10/11.
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
                string api = "https://api.github.com/repos/" + GitHubOwner + "/" + GitHubRepo + "/releases/latest";
                using (TimeoutWebClient client = new TimeoutWebClient(10000))
                {
                    client.Headers[HttpRequestHeader.UserAgent] = "MonitorVentoinhas/" + AppVersion;
                    client.Headers[HttpRequestHeader.Accept] = "application/vnd.github+json";
                    string json = client.DownloadString(api);
                    return ParseGitHub(json);
                }
            }
            catch (Exception ex)
            {
                Program.LogError(ex);
                return null;
            }
        }

        public static bool IsNewer(UpdateInfo info)
        {
            if (info == null || string.IsNullOrEmpty(info.Version)) return false;
            return ParseVersion(info.Version) > ParseVersion(AppVersion);
        }

        /// <summary>Baixa o instalador do GitHub e o executa com elevacao.</summary>
        public static bool DownloadAndInstall(UpdateInfo info, IWin32Window owner)
        {
            if (info == null || string.IsNullOrEmpty(info.DownloadUrl)) return false;
            string dest = Path.Combine(Path.GetTempPath(),
                "MonitorVentoinhas-Setup-" + info.Version + ".exe");
            using (UpdateProgressForm form = new UpdateProgressForm(info.DownloadUrl, dest, info.Version))
            {
                if (form.ShowDialog(owner) != DialogResult.OK) return false;
            }
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(dest);
                psi.Arguments = "/SILENT /SUPPRESSMSGBOXES /NORESTART /CLOSEAPPLICATIONS";
                psi.UseShellExecute = true;
                psi.Verb = "runas";
                Process.Start(psi);
                return true;
            }
            catch (Exception ex)
            {
                Program.LogError(ex);
                return false;
            }
        }

        private static UpdateInfo ParseGitHub(string json)
        {
            try
            {
                GitHubRelease release;
                using (MemoryStream ms = new MemoryStream(System.Text.Encoding.UTF8.GetBytes(json)))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(GitHubRelease));
                    release = ser.ReadObject(ms) as GitHubRelease;
                }
                if (release == null || string.IsNullOrEmpty(release.TagName)) return null;

                UpdateInfo info = new UpdateInfo();
                info.Version = NormalizeVersion(release.TagName);
                info.Url = release.HtmlUrl;
                info.Notes = string.IsNullOrEmpty(release.Body)
                    ? "Sem notas de versão."
                    : release.Body.Trim();
                if (info.Notes.Length > 1200) info.Notes = info.Notes.Substring(0, 1200) + "...";

                if (release.Assets != null)
                {
                    foreach (GitHubAsset asset in release.Assets)
                    {
                        if (asset == null || string.IsNullOrEmpty(asset.BrowserDownloadUrl)) continue;
                        string name = asset.Name ?? "";
                        if (name.StartsWith("MonitorVentoinhas-Setup", StringComparison.OrdinalIgnoreCase)
                            && name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                        {
                            info.DownloadUrl = asset.BrowserDownloadUrl;
                            info.AssetName = name;
                            info.Size = asset.Size;
                            break;
                        }
                    }
                }
                return info;
            }
            catch (Exception ex)
            {
                Program.LogError(ex);
                return null;
            }
        }

        private static string NormalizeVersion(string tag)
        {
            if (tag == null) return "0.0.0";
            string v = tag.Trim();
            if (v.StartsWith("v", StringComparison.OrdinalIgnoreCase)) v = v.Substring(1);
            int dash = v.IndexOf('-');
            if (dash >= 0) v = v.Substring(0, dash);
            return v;
        }

        private static int ParseVersion(string version)
        {
            string v = NormalizeVersion(version);
            string[] parts = v.Split('.');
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
