using System;
using System.Collections.Generic;
using LibreHardwareMonitor.Hardware;

namespace MonitorVentoinhas
{
    public enum FanMode
    {
        Auto = 0,
        Manual = 1,
        Bios = 2
    }

    public class CurvePoint
    {
        public float Temp;
        public float Speed;

        public CurvePoint(float temp, float speed)
        {
            Temp = temp;
            Speed = speed;
        }

        public CurvePoint Clone()
        {
            return new CurvePoint(Temp, Speed);
        }
    }

    public static class FanCurves
    {
        public static List<CurvePoint> Default()
        {
            List<CurvePoint> pts = new List<CurvePoint>();
            pts.Add(new CurvePoint(35f, 30f));
            pts.Add(new CurvePoint(50f, 40f));
            pts.Add(new CurvePoint(62f, 55f));
            pts.Add(new CurvePoint(72f, 80f));
            pts.Add(new CurvePoint(82f, 100f));
            return pts;
        }

        public static void Normalize(List<CurvePoint> pts)
        {
            if (pts == null) return;
            pts.Sort(delegate(CurvePoint a, CurvePoint b) { return a.Temp.CompareTo(b.Temp); });
        }

        /// <summary>Interpolacao linear entre os pontos; fora dos limites usa o ponto extremo.</summary>
        public static float Evaluate(List<CurvePoint> pts, float temp)
        {
            if (pts == null || pts.Count == 0) return 50f;
            if (pts.Count == 1) return pts[0].Speed;
            if (temp <= pts[0].Temp) return pts[0].Speed;
            if (temp >= pts[pts.Count - 1].Temp) return pts[pts.Count - 1].Speed;

            for (int i = 0; i < pts.Count - 1; i++)
            {
                if (temp >= pts[i].Temp && temp <= pts[i + 1].Temp)
                {
                    float span = pts[i + 1].Temp - pts[i].Temp;
                    if (span <= 0.01f) return pts[i + 1].Speed;
                    float f = (temp - pts[i].Temp) / span;
                    return pts[i].Speed + f * (pts[i + 1].Speed - pts[i].Speed);
                }
            }
            return pts[pts.Count - 1].Speed;
        }
    }

public static class FanProfiles
{
    public static List<CurvePoint> Silencio()
    {
        List<CurvePoint> pts = new List<CurvePoint>();
        pts.Add(new CurvePoint(40f, 20f));
        pts.Add(new CurvePoint(55f, 30f));
        pts.Add(new CurvePoint(65f, 45f));
        pts.Add(new CurvePoint(75f, 60f));
        pts.Add(new CurvePoint(85f, 80f));
        return pts;
    }

    public static List<CurvePoint> Balanceado()
    {
        return FanCurves.Default();
    }

    public static List<CurvePoint> Desempenho()
    {
        List<CurvePoint> pts = new List<CurvePoint>();
        pts.Add(new CurvePoint(35f, 40f));
        pts.Add(new CurvePoint(45f, 55f));
        pts.Add(new CurvePoint(55f, 70f));
        pts.Add(new CurvePoint(65f, 85f));
        pts.Add(new CurvePoint(75f, 100f));
        return pts;
    }

    public static List<CurvePoint> Para(string nome)
    {
        if (nome == "Silêncio") return Silencio();
        if (nome == "Desempenho") return Desempenho();
        return Balanceado();
    }

    public static string[] Nomes()
    {
        return new string[] { "Silêncio", "Balanceado", "Desempenho" };
    }
}
    public class FanChannel
    {
        public string Key;
        public string Title;
        public string HardwareName;
        public IControl Control;
        public ISensor ControlSensor;
        public IHardware Hw;
        public ISensor Tach;
        public string TempSourceId;
        public FanMode Mode = FanMode.Auto;
        public float Manual = 50f;
        public List<CurvePoint> Curve = FanCurves.Default();
        public int Applied = -1;
        public float MinPct = 0f;
        public float MaxPct = 100f;
        public bool IsGpu;
        public int VerifyTick = -1;
        public float VerifyRpmBefore = -1f;
        public bool Responsive = true;
        public bool Verified = false;

        public float Clamp(float pct)
        {
            if (pct < MinPct) return MinPct;
            if (pct > MaxPct) return MaxPct;
            // nunca envia valor negativo ao hardware
            if (pct < 0f) return 0f;
            return pct;
        }
    }
}
