using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Management;
using LibreHardwareMonitor.Hardware;

namespace MonitorVentoinhas
{
    public enum DiagLevel { Ok, Atencao, Falha }

    public class DiagFinding
    {
        public DiagLevel Level;
        public string Title;
        public string Detail;
        public string Suggestion;
        public DiagFinding(DiagLevel level, string title, string detail, string suggestion)
        {
            Level = level; Title = title; Detail = detail; Suggestion = suggestion;
        }
    }

    public class DiagResult
    {
        public string Name;
        public DiagLevel Level = DiagLevel.Ok;
        public string Summary = "";
        public List<DiagFinding> Findings = new List<DiagFinding>();
        public DateTime Started;
        public DateTime Ended;
        public void Add(DiagFinding f)
        {
            Findings.Add(f);
            if (f.Level == DiagLevel.Falha) Level = DiagLevel.Falha;
            else if (f.Level == DiagLevel.Atencao && Level != DiagLevel.Falha) Level = DiagLevel.Atencao;
        }
    }

    public class DiagProgress
    {
        public string Test;
        public int Percent;
        public string Status;
        public double Temp;
        public double Load;
    }

    public class DiagContext
    {
        public SensorHost Sensors;
        public Action RefreshSensors;
        public Func<bool> IsCancelled;
        public Action<DiagProgress> Report;
        public int DurationSeconds = 120;
        public float CpuTempLimit = 95f;
        public float GpuTempLimit = 90f;
    }

    public static class DiagnosticsRunner
    {
        public static DiagResult RunCpu(DiagContext ctx)
        {
            DiagResult r = new DiagResult { Name = "CPU", Started = DateTime.Now };
            try
            {
                int workers = Math.Max(1, Environment.ProcessorCount);
                long ops = 0;
                bool stop = false;
                Thread[] threads = new Thread[workers];
                for (int i = 0; i < workers; i++)
                {
                    threads[i] = new Thread(delegate()
                    {
                        double x = 1.0001;
                        long local = 0;
                        while (!stop)
                        {
                            x = Math.Sin(x) * Math.Cos(x) + 1.0000001;
                            if (x > 1000000) x = 1.0001;
                            local++;
                            if ((local & 0xFFFFF) == 0) Interlocked.Add(ref ops, 0x100000);
                        }
                        Interlocked.Add(ref ops, local & 0xFFFFF);
                    });
                    threads[i].IsBackground = true;
                    threads[i].Start();
                }

                double maxTemp = 0, maxLoad = 0, minClock = double.MaxValue, maxClock = 0;
                bool throttled = false;
                Stopwatch sw = Stopwatch.StartNew();
                while (sw.Elapsed.TotalSeconds < ctx.DurationSeconds)
                {
                    if (ctx.IsCancelled()) { stop = true; break; }
                    if (ctx.RefreshSensors != null) ctx.RefreshSensors();
                    double temp = ReadSensor(ctx, HardwareType.Cpu, SensorType.Temperature, "package", "core max", "tctl");
                    double load = ReadSensor(ctx, HardwareType.Cpu, SensorType.Load, "total");
                    double clock = ReadSensor(ctx, HardwareType.Cpu, SensorType.Clock, "core #1", "core");
                    if (temp > maxTemp) maxTemp = temp;
                    if (load > maxLoad) maxLoad = load;
                    if (clock > 0) { if (clock < minClock) minClock = clock; if (clock > maxClock) maxClock = clock; }
                    if (temp >= ctx.CpuTempLimit) { throttled = true; r.Add(new DiagFinding(DiagLevel.Falha, "Temperatura limite atingida", "CPU atingiu " + temp.ToString("0") + " °C (limite " + ctx.CpuTempLimit.ToString("0") + " °C). Teste interrompido.", "Verifique pasta térmica, cooler, airflow, poeira e curva de ventoinha.")); stop = true; break; }
                    int pct = (int)(sw.Elapsed.TotalSeconds * 100 / ctx.DurationSeconds);
                    if (ctx.Report != null) ctx.Report(new DiagProgress { Test = "CPU", Percent = Math.Min(100, pct), Status = "Temp " + temp.ToString("0") + " °C, carga " + load.ToString("0") + "%", Temp = temp, Load = load });
                    Thread.Sleep(1000);
                }
                stop = true;
                foreach (Thread t in threads) try { t.Join(1500); } catch { }

                if (maxClock > 0 && minClock < maxClock * 0.75) { throttled = true; r.Add(new DiagFinding(DiagLevel.Atencao, "Possível throttling", "Clock variou de " + minClock.ToString("0") + " a " + maxClock.ToString("0") + " MHz sob carga.", "Verifique temperatura, limite de potência, BIOS e plano de energia.")); }
                if (maxTemp >= ctx.CpuTempLimit - 5) r.Add(new DiagFinding(DiagLevel.Atencao, "Temperatura alta", "Máxima: " + maxTemp.ToString("0") + " °C.", "Melhore airflow, revise pasta térmica e curva de ventoinha."));
                if (!throttled && maxTemp < ctx.CpuTempLimit - 5 && maxTemp > 0)
                    r.Add(new DiagFinding(DiagLevel.Ok, "CPU estável", "Máx " + maxTemp.ToString("0") + " °C, carga máx " + maxLoad.ToString("0") + "%.", "Sem ação necessária."));
                if (maxTemp <= 0) r.Add(new DiagFinding(DiagLevel.Atencao, "Sensor indisponível", "Não foi possível ler temperatura da CPU durante o teste.", "Execute como administrador e verifique o driver PawnIO/sensores."));
                r.Summary = "Máx " + maxTemp.ToString("0") + " °C, carga " + maxLoad.ToString("0") + "%.";
            }
            catch (Exception ex) { r.Add(new DiagFinding(DiagLevel.Falha, "Erro no teste", ex.Message, "Tente novamente e verifique permissões.")); }
            r.Ended = DateTime.Now;
            return r;
        }

        public static DiagResult RunMemory(DiagContext ctx)
        {
            DiagResult r = new DiagResult { Name = "Memória RAM", Started = DateTime.Now };
            try
            {
                long totalMb = GetTotalPhysicalMb();
                long testMb = Math.Min(512, Math.Max(64, totalMb / 8));
                int blockMb = 64;
                int blocks = (int)Math.Max(1, testMb / blockMb);
                byte[][] bufs = new byte[blocks][];
                for (int b = 0; b < blocks; b++) bufs[b] = new byte[blockMb * 1024 * 1024];
                Random rng = new Random(12345);
                byte[] pattern = new byte[] { 0x00, 0xFF, 0xAA, 0x55, 0x5A, 0xA5 };
                long errors = 0;
                Stopwatch sw = Stopwatch.StartNew();
                int iter = 0;
                while (sw.Elapsed.TotalSeconds < ctx.DurationSeconds)
                {
                    if (ctx.IsCancelled()) break;
                    byte p = pattern[iter % pattern.Length];
                    for (int b = 0; b < blocks; b++)
                    {
                        if (ctx.IsCancelled()) break;
                        byte[] buf = bufs[b];
                        for (int i = 0; i < buf.Length; i += 4096) buf[i] = p;
                        for (int i = 0; i < buf.Length; i += 4096)
                        {
                            if (buf[i] != p) { errors++; if (errors < 20) r.Add(new DiagFinding(DiagLevel.Falha, "Erro de memória", "Padrão incorreto no bloco " + b + " offset " + i + ".", "Reassente os módulos, teste um pente por vez, desative XMP/EXPO e substitua o módulo com falha.")); }
                        }
                    }
                    iter++;
                    int pct = (int)(sw.Elapsed.TotalSeconds * 100 / ctx.DurationSeconds);
                    if (ctx.Report != null) ctx.Report(new DiagProgress { Test = "Memória", Percent = Math.Min(100, pct), Status = iter + " iterações, " + testMb + " MB, erros " + errors });
                    Thread.Sleep(10);
                }
                if (errors == 0) r.Add(new DiagFinding(DiagLevel.Ok, "Memória sem erros no teste rápido", "Testados ~" + testMb + " MB por " + iter + " iterações.", "Para diagnóstico completo, use o Diagnóstico de Memória do Windows (mdsched) ou MemTest86."));
                r.Summary = testMb + " MB testados, " + iter + " iterações, " + errors + " erro(s).";
            }
            catch (OutOfMemoryException)
            {
                r.Add(new DiagFinding(DiagLevel.Atencao, "Memória insuficiente para teste amplo", "Não foi possível alocar bloco de teste.", "Feche aplicativos e execute novamente; use mdsched para teste completo."));
            }
            catch (Exception ex) { r.Add(new DiagFinding(DiagLevel.Falha, "Erro no teste", ex.Message, "Tente novamente.")); }
            r.Ended = DateTime.Now;
            return r;
        }

        public static DiagResult RunDisk(DiagContext ctx)
        {
            DiagResult r = new DiagResult { Name = "Armazenamento", Started = DateTime.Now };
            try
            {
                List<DriveInfo> drives = new List<DriveInfo>();
                foreach (DriveInfo d in DriveInfo.GetDrives())
                {
                    try { if (d.IsReady && d.DriveType == DriveType.Fixed) drives.Add(d); } catch { }
                }
                if (drives.Count == 0) r.Add(new DiagFinding(DiagLevel.Atencao, "Nenhum disco fixo encontrado", "Não há discos prontos para teste.", "Verifique conexões e permissões."));
                foreach (DriveInfo d in drives)
                {
                    if (ctx.IsCancelled()) break;
                    string name = d.Name.TrimEnd('\\');
                    try
                    {
                        double freePct = d.TotalSize > 0 ? (d.AvailableFreeSpace * 100.0 / d.TotalSize) : 0;
                        if (freePct < 10) r.Add(new DiagFinding(DiagLevel.Atencao, "Pouco espaço em " + name, "Livre: " + freePct.ToString("0") + "%.", "Libere espaço, mova arquivos ou aumente o armazenamento."));
                        // read speed test
                        string testFile = Path.Combine(d.RootDirectory.FullName, "mv-diag-temp.bin");
                        long bytes = 256L * 1024 * 1024;
                        if (d.AvailableFreeSpace > bytes + 100 * 1024 * 1024)
                        {
                            byte[] buf = new byte[4 * 1024 * 1024];
                            new Random(1).NextBytes(buf);
                            Stopwatch sw = Stopwatch.StartNew();
                            using (FileStream fs = new FileStream(testFile, FileMode.Create, FileAccess.Write, FileShare.None, buf.Length, FileOptions.WriteThrough))
                            {
                                long written = 0;
                                while (written < bytes) { fs.Write(buf, 0, buf.Length); written += buf.Length; }
                                fs.Flush(true);
                            }
                            double writeMbS = bytes / 1024.0 / 1024.0 / Math.Max(0.001, sw.Elapsed.TotalSeconds);
                            sw.Restart();
                            using (FileStream fs = new FileStream(testFile, FileMode.Open, FileAccess.Read, FileShare.None, buf.Length, FileOptions.SequentialScan))
                            {
                                while (fs.Read(buf, 0, buf.Length) > 0) { }
                            }
                            double readMbS = bytes / 1024.0 / 1024.0 / Math.Max(0.001, sw.Elapsed.TotalSeconds);
                            try { File.Delete(testFile); } catch { }
                            string perf = name + ": leitura " + readMbS.ToString("0") + " MB/s, escrita " + writeMbS.ToString("0") + " MB/s.";
                            DiagLevel lvl = readMbS < 50 ? DiagLevel.Atencao : DiagLevel.Ok;
                            string sug = readMbS < 50 ? "Desempenho baixo para disco fixo; verifique saúde SMART, cabo/porta SATA/NVMe, modo AHCI e espaço livre." : "Desempenho dentro do esperado para o teste simples.";
                            r.Add(new DiagFinding(lvl, "Desempenho " + name, perf, sug));
                        }
                        else
                        {
                            r.Add(new DiagFinding(DiagLevel.Atencao, "Teste de velocidade ignorado em " + name, "Espaço livre insuficiente para arquivo temporário de teste.", "Libere espaço para permitir teste de leitura/escrita."));
                        }
                    }
                    catch (Exception ex) { r.Add(new DiagFinding(DiagLevel.Atencao, "Erro ao testar " + name, ex.Message, "Verifique permissões e saúde do disco.")); }
                    if (ctx.Report != null) ctx.Report(new DiagProgress { Test = "Armazenamento", Percent = 50, Status = "Verificando " + name });
                }
                // SMART via WMI
                TryAddSmartFindings(r);
                if (r.Findings.Count == 0) r.Add(new DiagFinding(DiagLevel.Ok, "Armazenamento sem alertas", "Nenhum problema óbvio detectado.", "Mantenha backups e monitore SMART periodicamente."));
                r.Summary = drives.Count + " disco(s) verificado(s).";
            }
            catch (Exception ex) { r.Add(new DiagFinding(DiagLevel.Falha, "Erro no teste", ex.Message, "Tente novamente.")); }
            r.Ended = DateTime.Now;
            return r;
        }

        private static void TryAddSmartFindings(DiagResult r)
        {
            try
            {
                using (ManagementObjectSearcher searcher = new ManagementObjectSearcher("root\\WMI", "SELECT * FROM MSStorageDriver_FailurePredictStatus"))
                {
                    foreach (ManagementObject mo in searcher.Get())
                    {
                        bool predict = false;
                        try { predict = Convert.ToBoolean(mo["PredictFailure"]); } catch { }
                        string inst = mo["InstanceName"] != null ? mo["InstanceName"].ToString() : "disco";
                        if (predict) r.Add(new DiagFinding(DiagLevel.Falha, "SMART prevê falha", "Disco reportou PredictFailure: " + inst, "Faça backup imediato e substitua o disco."));
                        else r.Add(new DiagFinding(DiagLevel.Ok, "SMART sem previsão de falha", inst, "Continue monitorando."));
                    }
                }
            }
            catch { }
        }

        public static DiagResult RunGpu(DiagContext ctx)
        {
            DiagResult r = new DiagResult { Name = "GPU", Started = DateTime.Now };
            try
            {
                double maxTemp = 0, maxLoad = 0;
                Stopwatch sw = Stopwatch.StartNew();
                // best-effort load: busy loop + UI should be handled by form animation; here we monitor
                while (sw.Elapsed.TotalSeconds < ctx.DurationSeconds)
                {
                    if (ctx.IsCancelled()) break;
                    if (ctx.RefreshSensors != null) ctx.RefreshSensors();
                    double temp = ReadSensor(ctx, HardwareType.GpuNvidia, SensorType.Temperature, "core") ;
                    if (temp <= 0) temp = ReadSensor(ctx, HardwareType.GpuAmd, SensorType.Temperature, "core");
                    if (temp <= 0) temp = ReadSensor(ctx, HardwareType.GpuIntel, SensorType.Temperature, "core");
                    double load = ReadSensor(ctx, HardwareType.GpuNvidia, SensorType.Load, "core");
                    if (load <= 0) load = ReadSensor(ctx, HardwareType.GpuAmd, SensorType.Load, "core");
                    if (load <= 0) load = ReadSensor(ctx, HardwareType.GpuIntel, SensorType.Load, "core");
                    if (temp > maxTemp) maxTemp = temp;
                    if (load > maxLoad) maxLoad = load;
                    if (temp >= ctx.GpuTempLimit)
                    {
                        r.Add(new DiagFinding(DiagLevel.Falha, "Temperatura limite da GPU", "GPU atingiu " + temp.ToString("0") + " °C.", "Verifique airflow, pasta térmica, curva de ventoinha e overclock."));
                        break;
                    }
                    int pct = (int)(sw.Elapsed.TotalSeconds * 100 / ctx.DurationSeconds);
                    if (ctx.Report != null) ctx.Report(new DiagProgress { Test = "GPU", Percent = Math.Min(100, pct), Status = "Temp " + temp.ToString("0") + " °C, carga " + load.ToString("0") + "%", Temp = temp, Load = load });
                    Thread.Sleep(1000);
                }
                if (maxTemp <= 0) r.Add(new DiagFinding(DiagLevel.Atencao, "Sensor de GPU indisponível", "Não foi possível ler temperatura/carga da GPU.", "Execute como administrador e verifique drivers."));
                else if (maxTemp >= ctx.GpuTempLimit - 5) r.Add(new DiagFinding(DiagLevel.Atencao, "GPU quente", "Máx " + maxTemp.ToString("0") + " °C.", "Melhore ventilação e ajuste curva."));
                else r.Add(new DiagFinding(DiagLevel.Ok, "GPU estável no monitoramento", "Máx " + maxTemp.ToString("0") + " °C, carga máx " + maxLoad.ToString("0") + "%.", "Teste de carga gráfica completa requer ferramenta dedicada; este teste monitora sensores sob carga do sistema."));
                r.Summary = "Máx " + maxTemp.ToString("0") + " °C, carga " + maxLoad.ToString("0") + "%.";
            }
            catch (Exception ex) { r.Add(new DiagFinding(DiagLevel.Falha, "Erro no teste", ex.Message, "Tente novamente.")); }
            r.Ended = DateTime.Now;
            return r;
        }

        private static double ReadSensor(DiagContext ctx, HardwareType hwType, SensorType sType, params string[] nameHints)
        {
            try
            {
                if (ctx.Sensors == null || ctx.Sensors.Computer == null) return 0;
                foreach (IHardware hw in ctx.Sensors.Hardware)
                {
                    if (hw.HardwareType != hwType) continue;
                    foreach (ISensor s in hw.Sensors)
                    {
                        if (s.SensorType != sType || !s.Value.HasValue) continue;
                        string n = (s.Name ?? "").ToLowerInvariant();
                        foreach (string hint in nameHints)
                        {
                            if (n.Contains(hint)) return s.Value.Value;
                        }
                    }
                    foreach (ISensor s in hw.Sensors)
                        if (s.SensorType == sType && s.Value.HasValue) return s.Value.Value;
                }
            }
            catch { }
            return 0;
        }

        private static long GetTotalPhysicalMb()
        {
            try
            {
                using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT TotalVisibleMemorySize FROM Win32_OperatingSystem"))
                {
                    foreach (ManagementObject m in s.Get())
                        return Convert.ToInt64(m["TotalVisibleMemorySize"]) / 1024;
                }
            }
            catch { }
            return 4096;
        }
    }
}
