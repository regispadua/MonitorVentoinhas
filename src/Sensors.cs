using System;
using System.Collections.Generic;
using LibreHardwareMonitor.Hardware;

namespace MonitorVentoinhas
{
    /// <summary>Acesso aos sensores atraves da biblioteca do LibreHardwareMonitor.</summary>
    public class SensorHost : IDisposable
    {
        private Computer computer;
        private readonly List<IHardware> hardware = new List<IHardware>();
        public bool IsOpen { get { return computer != null; } }
        public Computer Computer { get { return computer; } }
        public IList<IHardware> Hardware { get { return hardware; } }

        public void Open()
        {
            computer = new Computer();
            // Habilita todas as familias para a aba Sensores listar 100% do hardware.
            computer.IsCpuEnabled = true;
            computer.IsMotherboardEnabled = true;
            computer.IsGpuEnabled = true;
            computer.IsControllerEnabled = true;
            computer.IsStorageEnabled = true;
            computer.IsMemoryEnabled = true;
            computer.IsNetworkEnabled = true;
            computer.IsPsuEnabled = true;
            computer.IsBatteryEnabled = true;
            computer.Open();
            Rebuild();
        }

        public void Rebuild()
        {
            hardware.Clear();
            foreach (IHardware hw in computer.Hardware)
            {
                Collect(hw);
            }
        }

        private void Collect(IHardware hw)
        {
            hardware.Add(hw);
            foreach (IHardware sub in hw.SubHardware)
            {
                Collect(sub);
            }
        }

        public void Refresh()
        {
            foreach (IHardware hw in hardware.ToArray())
            {
                try { hw.Update(); }
                catch { }
            }
        }

        public void Dispose()
        {
            if (computer != null)
            {
                try { computer.Close(); }
                catch { }
                computer = null;
            }
        }
    }
}
