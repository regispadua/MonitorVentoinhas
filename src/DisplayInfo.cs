using System;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;

namespace MonitorVentoinhas
{
    public static class DisplayInfo
    {
        public static string GetHdrStatus()
        {
            try
            {
                uint pathCount = 0, modeCount = 0;
                if (GetDisplayConfigBufferSizes(2, out pathCount, out modeCount) != 0) return "N/D";
                var paths = new DISPLAYCONFIG_PATH_INFO[pathCount];
                var modes = new DISPLAYCONFIG_MODE_INFO[modeCount];
                if (QueryDisplayConfig(2, ref pathCount, paths, ref modeCount, modes, IntPtr.Zero) != 0) return "N/D";
                for (int i = 0; i < pathCount; i++)
                {
                    var get = new DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO();
                    get.header.type = 9; // DISPLAYCONFIG_DEVICE_INFO_GET_ADVANCED_COLOR_INFO
                    get.header.size = (uint)Marshal.SizeOf(typeof(DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO));
                    get.header.adapterId = paths[i].targetInfo.adapterId;
                    get.header.id = paths[i].targetInfo.id;
                    if (DisplayConfigGetDeviceInfo(ref get) == 0)
                    {
                        bool supported = (get.value & 0x1) != 0;
                        bool enabled = (get.value & 0x2) != 0;
                        if (enabled) return "Ligado";
                        if (supported) return "Desligado";
                    }
                }
                return "Não suportado";
            }
            catch { return "N/D"; }
        }

        public static int GetFps()
        {
            try
            {
                using (var mmf = MemoryMappedFile.OpenExisting("Global\\RTSSSharedMemoryV2", MemoryMappedFileRights.Read))
                using (var acc = mmf.CreateViewAccessor(0, 0, MemoryMappedFileAccess.Read))
                {
                    uint sig = acc.ReadUInt32(0);
                    if (sig != 0x52545353) return 0; // 'RTSS'
                    uint appOffset = acc.ReadUInt32(16);
                    uint appSize = acc.ReadUInt32(20);
                    uint appCount = acc.ReadUInt32(24);
                    for (uint i = 0; i < appCount && i < 64; i++)
                    {
                        long off = appOffset + (long)i * appSize;
                        if (off < 0 || appSize < 900) continue;
                        uint pid = acc.ReadUInt32((int)off);
                        if (pid == 0) continue;
                        // RTSS v2: dwFramerate at 0x344 (836) is FPS * 1000
                        uint fpsK = acc.ReadUInt32((int)(off + 836));
                        if (fpsK > 0 && fpsK < 500000) return (int)Math.Round(fpsK / 1000.0);
                        // fallback: some layouts use 328 as FPS*1000
                        uint fpsK2 = acc.ReadUInt32((int)(off + 328));
                        if (fpsK2 > 0 && fpsK2 < 500000) return (int)Math.Round(fpsK2 / 1000.0);
                    }
                }
            }
            catch { }
            return 0;
        }

        [DllImport("user32.dll")] private static extern int GetDisplayConfigBufferSizes(uint flags, out uint pathCount, out uint modeCount);
        [DllImport("user32.dll")] private static extern int QueryDisplayConfig(uint flags, ref uint pathCount, [Out] DISPLAYCONFIG_PATH_INFO[] paths, ref uint modeCount, [Out] DISPLAYCONFIG_MODE_INFO[] modes, IntPtr currentTopologyId);
        [DllImport("user32.dll")] private static extern int DisplayConfigGetDeviceInfo(ref DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO requestPacket);

        [StructLayout(LayoutKind.Sequential)] private struct LUID { public uint LowPart; public int HighPart; }
        [StructLayout(LayoutKind.Sequential)] private struct DISPLAYCONFIG_PATH_SOURCE_INFO { public LUID adapterId; public uint id; public uint modeInfoIdx; public uint statusFlags; }
        [StructLayout(LayoutKind.Sequential)] private struct DISPLAYCONFIG_PATH_TARGET_INFO { public LUID adapterId; public uint id; public uint modeInfoIdx; public uint outputTechnology; public uint rotation; public uint scaling; public DISPLAYCONFIG_RATIONAL refreshRate; public uint scanLineOrdering; public bool targetAvailable; public uint statusFlags; }
        [StructLayout(LayoutKind.Sequential)] private struct DISPLAYCONFIG_RATIONAL { public uint Numerator; public uint Denominator; }
        [StructLayout(LayoutKind.Sequential)] private struct DISPLAYCONFIG_PATH_INFO { public DISPLAYCONFIG_PATH_SOURCE_INFO sourceInfo; public DISPLAYCONFIG_PATH_TARGET_INFO targetInfo; public uint flags; }
        [StructLayout(LayoutKind.Sequential)] private struct DISPLAYCONFIG_MODE_INFO { public uint infoType; public uint id; public LUID adapterId; public ulong dummy1; public ulong dummy2; public ulong dummy3; public ulong dummy4; public ulong dummy5; public ulong dummy6; }
        [StructLayout(LayoutKind.Sequential)] private struct DISPLAYCONFIG_DEVICE_INFO_HEADER { public uint type; public uint size; public LUID adapterId; public uint id; }
        [StructLayout(LayoutKind.Sequential)] private struct DISPLAYCONFIG_GET_ADVANCED_COLOR_INFO { public DISPLAYCONFIG_DEVICE_INFO_HEADER header; public uint value; public uint colorEncoding; public uint bitsPerColorChannel; public uint redPrimaryX; public uint redPrimaryY; public uint greenPrimaryX; public uint greenPrimaryY; public uint bluePrimaryX; public uint bluePrimaryY; public uint whitePointX; public uint whitePointY; public uint minLuminance; public uint maxLuminance; public uint maxAverageFullFrameLuminance; public uint sdrWhiteLevel; }
    }
}
