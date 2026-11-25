using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using LibreHardwareMonitor.Hardware;

namespace MonitorVentoinhas
{
    /// <summary>Diagnostico sem interface: lista os sensores e testa o controle de cada ventoinha.</summary>
    public static class SelfTest
    {
        public static int Run(string outPath)
        {
            StringBuilder sb = new StringBuilder();
            sb.AppendLine("Monitor de Ventoinhas - autoteste");
            sb.AppendLine("Data: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("Admin: " + IsAdmin());
            sb.AppendLine();

            SensorHost host = new SensorHost();
            try
            {
                host.Open();
                host.Refresh();

                sb.AppendLine("== HARDWARE ==");
                foreach (IHardware hw in host.Hardware)
                {
                    sb.AppendLine("  " + hw.Name + " [" + hw.HardwareType + "] id=" + hw.Identifier);
                }
                sb.AppendLine();

                sb.AppendLine("== SENSORES DE TEMPERATURA ==");
                foreach (IHardware hw in host.Hardware)
                {
                    foreach (ISensor s in hw.Sensors)
                    {
                        if (s.SensorType == SensorType.Temperature)
                        {
                            sb.AppendLine("  " + hw.Name + " | " + s.Name + " | " + Fmt(s.Value) + " | id=" + s.Identifier);
                        }
                    }
                }
                sb.AppendLine();

                sb.AppendLine("== SENSORES DE ROTACAO ==");
                foreach (IHardware hw in host.Hardware)
                {
                    foreach (ISensor s in hw.Sensors)
                    {
                        if (s.SensorType == SensorType.Fan)
                        {
                            sb.AppendLine("  " + hw.Name + " | " + s.Name + " | " + Fmt(s.Value) + " RPM | id=" + s.Identifier);
                        }
                    }
                }
                sb.AppendLine();

                sb.AppendLine("== CONTROLE (teste de escrita) ==");
                foreach (IHardware hw in host.Hardware)
                {
                    foreach (ISensor s in hw.Sensors)
                    {
                        if (s.SensorType != SensorType.Control || s.Control == null) continue;
                        IControl c = s.Control;
                        sb.AppendLine("  " + hw.Name + " | " + s.Name + " | modo=" + c.ControlMode +
                                      " | sw=" + Fmt(c.SoftwareValue) +
                                      " | min=" + Fmt(c.MinSoftwareValue) +
                                      " | max=" + Fmt(c.MaxSoftwareValue));
                        try
                        {
                            float before = c.SoftwareValue;
                            float probe = 50f;
                            if (probe < c.MinSoftwareValue) probe = c.MinSoftwareValue;
                            if (probe > c.MaxSoftwareValue) probe = c.MaxSoftwareValue;

                            c.SetSoftware(probe);
                            hw.Update();
                            Thread.Sleep(1200);
                            hw.Update();

                            ISensor tach = FindTach(hw, s);
                            sb.AppendLine("      apos SetSoftware(50): modo=" + c.ControlMode +
                                          " sw=" + Fmt(c.SoftwareValue) +
                                          " rotacao=" + (tach != null ? Fmt(tach.Value) : "n/d"));
                            bool ok = c.ControlMode == ControlMode.Software &&
                                      Math.Abs(c.SoftwareValue - probe) < 1.5f;
                            sb.AppendLine("      resultado=" + (ok ? "CONTROLAVEL" : "SEM RESPOSTA"));

                            c.SetDefault();
                            hw.Update();
                            Thread.Sleep(400);
                            hw.Update();
                            sb.AppendLine("      apos SetDefault: modo=" + c.ControlMode + " sw=" + Fmt(c.SoftwareValue));
                        }
                        catch (Exception ex)
                        {
                            sb.AppendLine("      ERRO: " + ex.Message);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine("ERRO GERAL: " + ex);
            }
            finally
            {
                try { host.Dispose(); } catch { }
            }

            File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);
            return 0;
        }

        private static ISensor FindTach(IHardware hw, ISensor control)
        {
            foreach (ISensor s in hw.Sensors)
            {
                if (s.SensorType != SensorType.Fan) continue;
                if (s.Name == control.Name) return s;
            }
            foreach (ISensor s in hw.Sensors)
            {
                if (s.SensorType == SensorType.Fan && s.Index == control.Index) return s;
            }
            return null;
        }

        private static string Fmt(float? v)
        {
            return v.HasValue ? v.Value.ToString("0.0", CultureInfo.InvariantCulture) : "n/d";
        }

        private static bool IsAdmin()
        {
            try
            {
                System.Security.Principal.WindowsPrincipal p =
                    new System.Security.Principal.WindowsPrincipal(System.Security.Principal.WindowsIdentity.GetCurrent());
                return p.IsInRole(System.Security.Principal.WindowsBuiltInRole.Administrator);
            }
            catch { return false; }
        }
    }
}
