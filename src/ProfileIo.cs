using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace MonitorVentoinhas
{
    [DataContract]
    public class ProfileChannelDto
    {
        [DataMember(Order = 1)] public string Id;
        [DataMember(Order = 2)] public string Title;
        [DataMember(Order = 3)] public int Mode;
        [DataMember(Order = 4)] public float Manual;
        [DataMember(Order = 5)] public string TempSource;
        [DataMember(Order = 6)] public List<CurveDto> Curve = new List<CurveDto>();
    }

    [DataContract]
    public class ProfileFileDto
    {
        [DataMember(Order = 1)] public string Name = "Balanceado";
        [DataMember(Order = 2)] public int Version = 1;
        [DataMember(Order = 3)] public List<ProfileChannelDto> Channels = new List<ProfileChannelDto>();
    }

    public static class ProfileIo
    {
        public static void Export(string path, string profileName, IList<FanChannel> channels)
        {
            ProfileFileDto file = new ProfileFileDto();
            file.Name = profileName;
            foreach (FanChannel ch in channels)
            {
                ProfileChannelDto c = new ProfileChannelDto();
                c.Id = ch.Key;
                c.Title = ch.Title;
                c.Mode = (int)ch.Mode;
                c.Manual = ch.Manual;
                c.TempSource = ch.TempSourceId;
                foreach (CurvePoint p in ch.Curve) c.Curve.Add(new CurveDto { T = p.Temp, S = p.Speed });
                file.Channels.Add(c);
            }
            Write(path, file);
        }

        public static bool Import(string path, IList<FanChannel> channels, out string profileName)
        {
            profileName = null;
            ProfileFileDto file = Read(path);
            if (file == null || file.Channels == null || file.Channels.Count == 0) return false;

            profileName = string.IsNullOrEmpty(file.Name) ? "Balanceado" : file.Name;
            int applied = 0;
            for (int i = 0; i < file.Channels.Count && i < channels.Count; i++)
            {
                ProfileChannelDto dto = file.Channels[i];
                FanChannel target = null;
                foreach (FanChannel ch in channels)
                {
                    if (ch.Key == dto.Id) { target = ch; break; }
                }
                if (target == null) target = channels[i];
                if (target == null) continue;

                target.Mode = (FanMode)Math.Max(0, Math.Min(2, dto.Mode));
                target.Manual = Math.Max(0f, Math.Min(100f, dto.Manual));
                if (!string.IsNullOrEmpty(dto.TempSource)) target.TempSourceId = dto.TempSource;
                if (dto.Curve != null && dto.Curve.Count >= 2)
                {
                    target.Curve.Clear();
                    foreach (CurveDto p in dto.Curve) target.Curve.Add(new CurvePoint(p.T, p.S));
                    FanCurves.Normalize(target.Curve);
                }
                applied++;
            }
            return applied > 0;
        }

        private static void Write(string path, ProfileFileDto file)
        {
            using (FileStream fs = File.Create(path))
            {
                DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(ProfileFileDto));
                ser.WriteObject(fs, file);
            }
        }

        private static ProfileFileDto Read(string path)
        {
            try
            {
                using (FileStream fs = File.OpenRead(path))
                {
                    DataContractJsonSerializer ser = new DataContractJsonSerializer(typeof(ProfileFileDto));
                    return ser.ReadObject(fs) as ProfileFileDto;
                }
            }
            catch
            {
                return null;
            }
        }
    }
}
