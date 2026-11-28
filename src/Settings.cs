using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;
using System.Text;

namespace MonitorVentoinhas
{
    [DataContract]
    public class CurveDto
    {
        [DataMember(Order = 1)] public float T;
        [DataMember(Order = 2)] public float S;
    }

    [DataContract]
    public class ChannelDto
    {
        [DataMember(Order = 1)] public string Id;
        [DataMember(Order = 2)] public int Mode;
        [DataMember(Order = 3)] public float Manual;
        [DataMember(Order = 4)] public string TempSource;
        [DataMember(Order = 5)] public List<CurveDto> Curve;
    }

    [DataContract]
    public class AlertRule
    {
        [DataMember(Order = 1)] public string SensorId;
        [DataMember(Order = 2)] public string Name;
        [DataMember(Order = 3)] public string Unit;
        [DataMember(Order = 4)] public double Limit;
        [DataMember(Order = 5)] public bool Enabled = true;
    }

    [DataContract]
    public class AppProfileRule
    {
        [DataMember(Order = 1)] public string ProcessName;
        [DataMember(Order = 2)] public string Profile = "Desempenho";
        [DataMember(Order = 3)] public bool Enabled = true;
    }

    [DataContract]
    public class AppSettings
    {
        [DataMember(Order = 1)] public int IntervalMs = 1000;
        [DataMember(Order = 2)] public bool ThermalGuard = true;
        [DataMember(Order = 3)] public float ThermalCpuLimit = 92f;
        [DataMember(Order = 4)] public float ThermalGpuLimit = 88f;
        [DataMember(Order = 5)] public bool StartWithWindows = false;
        [DataMember(Order = 6)] public string Profile = "Balanceado";
        [DataMember(Order = 7)] public bool DarkMode = false;
        [DataMember(Order = 8)] public List<ChannelDto> Channels = new List<ChannelDto>();
        [DataMember(Order = 9)] public bool ReadOnlyMode = false;
        [DataMember(Order = 10)] public bool CsvLogging = false;
        [DataMember(Order = 11)] public List<AlertRule> Alerts = new List<AlertRule>();
        [DataMember(Order = 12)] public bool? AutoGameProfile;
        [DataMember(Order = 13)] public List<AppProfileRule> AppProfiles = new List<AppProfileRule>();
        [DataMember(Order = 14)] public bool NotifyAlerts = true;
        [DataMember(Order = 15)] public bool HistoryEnabled = false;
        [DataMember(Order = 16)] public int HistoryDays = 30;
        [DataMember(Order = 17)] public bool OsdEnabled = false;
        [DataMember(Order = 18)] public bool MaintenanceReminders = true;
        [DataMember(Order = 19)] public string LastMaintenanceDate;
        [DataMember(Order = 20)] public int MaintenanceIntervalDays = 90;

        public AppSettings() { }

        public static string FilePath()
        {
            string dir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
                "MonitorVentoinhas");
            Directory.CreateDirectory(dir);
            return Path.Combine(dir, "settings.json");
        }

        public static AppSettings Load()
        {
            try
            {
                string path = FilePath();
                if (!File.Exists(path)) return new AppSettings();
                // File.ReadAllText remove o BOM que editores de texto costumam adicionar.
                string json = File.ReadAllText(path, Encoding.UTF8);
                using (MemoryStream ms = new MemoryStream(Encoding.UTF8.GetBytes(json)))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AppSettings));
                    AppSettings s = (AppSettings)ser.ReadObject(ms);
                    if (s == null) return new AppSettings();
                    if (s.IntervalMs < 250) s.IntervalMs = 250;
                    if (s.IntervalMs > 10000) s.IntervalMs = 10000;
                    if (s.ThermalCpuLimit < 60 || s.ThermalCpuLimit > 100) s.ThermalCpuLimit = 92;
                    if (s.ThermalGpuLimit < 60 || s.ThermalGpuLimit > 100) s.ThermalGpuLimit = 88;
                    if (string.IsNullOrEmpty(s.Profile)) s.Profile = "Balanceado";
                    if (s.Channels == null) s.Channels = new List<ChannelDto>();
                    if (s.Alerts == null) s.Alerts = new List<AlertRule>();
                    if (s.AppProfiles == null) s.AppProfiles = new List<AppProfileRule>();
                    if (!s.AutoGameProfile.HasValue) s.AutoGameProfile = true;
                    if (s.HistoryDays <= 0) s.HistoryDays = 30;
                    if (s.MaintenanceIntervalDays <= 0) s.MaintenanceIntervalDays = 90;
                    return s;
                }
            }
            catch (Exception ex)
            {
                Program.LogError(ex);
                return new AppSettings();
            }
        }

        public void Save()
        {
            try
            {
                using (FileStream fs = File.Create(FilePath()))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(AppSettings));
                    ser.WriteObject(fs, this);
                }
            }
            catch { }
        }

        public ChannelDto Find(string id)
        {
            foreach (ChannelDto c in Channels)
            {
                if (c.Id == id) return c;
            }
            return null;
        }
    }
}
