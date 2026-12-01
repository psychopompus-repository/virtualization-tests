// Virtualization4.cs - test V4 (d) fixed point vs tower, (e) forced opacity. Thesis v0.2 §5.3-5.4.
// Predictions: virtualization4_predictions.md (recorded before this code).
// Usage (PowerShell):  Add-Type -Path Virtualization4.cs ; [Virtualization4]::RunAll(20)
using System;
using System.Text;
using System.Collections.Generic;

public static class Virtualization4
{
    static double Gauss(Random r)
    {
        double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }
    static double Med(List<double> v) { v.Sort(); int n = v.Count; return n % 2 == 1 ? v[n / 2] : 0.5 * (v[n / 2 - 1] + v[n / 2]); }

    const double A = 1.0, SIG = 0.3;

    // ---- V4d single: online least squares with forgetting; returns final theta, or NaN if diverged ----
    static double Single(double b, int T, double lam, Random r, out bool diverged)
    {
        double sxx = 1e-6, sxy = 0, theta = 0; diverged = false;
        for (int t = 0; t < T; t++)
        {
            double x = Gauss(r);
            double m = theta * x;
            double y = A * x + b * m + SIG * Gauss(r);
            sxx = lam * sxx + x * x; sxy = lam * sxy + x * y;
            theta = sxy / sxx;
            if (Math.Abs(theta) > 100 || double.IsNaN(theta)) { diverged = true; return theta; }
        }
        return theta;
    }

    // ---- V4d tower: level k fitted on N fresh samples generated with m = theta_{k-1} x ----
    static List<double> Tower(double b, int levels, int N, Random r)
    {
        var th = new List<double> { 0.0 };
        for (int k = 1; k <= levels; k++)
        {
            double prev = th[k - 1], sxx = 0, sxy = 0;
            for (int i = 0; i < N; i++)
            {
                double x = Gauss(r); double y = A * x + b * prev * x + SIG * Gauss(r);
                sxx += x * x; sxy += x * y;
            }
            th.Add(sxy / sxx);
            if (Math.Abs(th[k]) > 1e6) break;
        }
        return th;
    }

    public static string RunV4d(int seeds)
    {
        var sb = new StringBuilder();
        sb.AppendLine("V4d: fixed point (single self-referential model) vs unrolled tower. y = a x + b (theta x) + N(0,0.3^2), a = 1.");
        double[] bs = { 0.5, 0.9, -0.5, -0.9, 1.1 };
        foreach (double b in bs)
        {
            double ts = A / (1 - b);
            var errs = new List<double>(); int div = 0;
            int kOk = 0; var kObs = new List<double>();
            int kPred = Math.Abs(b) < 1 ? (int)Math.Ceiling(Math.Log(0.05) / Math.Log(Math.Abs(b))) : -1;
            int towerDiv = 0;
            for (int s = 0; s < seeds; s++)
            {
                var r = new Random(60013 * (s + 1) + (int)(b * 1000));
                bool d; double th = Single(b, 5000, 0.999, r, out d);
                if (d) div++; else errs.Add(Math.Abs(th - ts) / Math.Abs(ts));
                var tw = Tower(b, 60, 5000, r);
                if (Math.Abs(b) < 1)
                {
                    int first = -1;
                    for (int k = 1; k < tw.Count; k++) if (Math.Abs(tw[k] - ts) / Math.Abs(ts) <= 0.05) { first = k; break; }
                    kObs.Add(first);
                    if (first >= 0 && Math.Abs(first - kPred) <= 1) kOk++;
                }
                else if (tw.Count < 61 || Math.Abs(tw[tw.Count - 1]) > 1e3) towerDiv++;
            }
            if (Math.Abs(b) < 1)
                sb.AppendLine(string.Format("  b={0,5}: theta*={1:F3} | single: median rel.err {2:P2}, diverged {3}/{4} | tower: k* predicted {5}, observed median {6}, within +-1 in {7}/{4}",
                    b, ts, errs.Count > 0 ? Med(errs) : double.NaN, div, seeds, kPred, Med(kObs), kOk));
            else
                sb.AppendLine(string.Format("  b={0,5}: theta*={1:F3} (no contraction) | single: diverged {2}/{3} | tower diverged {4}/{3}",
                    b, ts, div, seeds, towerDiv));
        }
        return sb.ToString();
    }

    // ---- V4e: binary self-prediction ----
    public static string RunV4e(int seeds)
    {
        int T = 5000; double lam = 0.99;
        var sb = new StringBuilder();
        sb.AppendLine("V4e: forced opacity. p = forgetting frequency of y=1 (lambda 0.99), start 0.5, T = 5000.");
        // EXACT
        var accE = new List<double>(); var devE = new List<double>(); int flips = 0;
        // HIDDEN
        var devH = new List<double>(); var lsH = new List<double>();
        // NOFEEDBACK
        var devN = new List<double>(); var accN = new List<double>();
        for (int s = 0; s < seeds; s++)
        {
            var r = new Random(90001 * (s + 1));
            // EXACT: m = 1 if p >= 0.5; y = 1 - m
            double p = 0.5; int right = 0, prevM = -1, fl = 0; double maxDev = 0;
            for (int t = 0; t < T; t++)
            {
                int m = p >= 0.5 ? 1 : 0; int y = 1 - m;
                if (m == y) right++;
                if (prevM >= 0 && m != prevM) fl++; prevM = m;
                p = lam * p + (1 - lam) * y;
                if (t >= T - 1000) maxDev = Math.Max(maxDev, Math.Abs(p - 0.5));
            }
            accE.Add((double)right / T); devE.Add(maxDev); flips += fl;
            // HIDDEN: predict probability p; act y = 1 if u < 1 - p (u hidden)
            p = 0.5; double ls = 0;
            for (int t = 0; t < T; t++)
            {
                double u = r.NextDouble(); int y = u < 1 - p ? 1 : 0;
                if (t >= T - 1000) ls += Math.Log(y == 1 ? Math.Max(p, 1e-12) : Math.Max(1 - p, 1e-12));
                p = lam * p + (1 - lam) * y;
            }
            devH.Add(Math.Abs(p - 0.5)); lsH.Add(ls / 1000);
            // NOFEEDBACK: y = 1 if u < 0.3
            p = 0.5; int rightN = 0;
            for (int t = 0; t < T; t++)
            {
                int m = p >= 0.5 ? 1 : 0;
                int y = r.NextDouble() < 0.3 ? 1 : 0;
                if (t >= T - 1000 && m == y) rightN++;
                p = lam * p + (1 - lam) * y;
            }
            devN.Add(Math.Abs(p - 0.3)); accN.Add(rightN / 1000.0);
        }
        sb.AppendLine(string.Format("  EXACT:      self-prediction accuracy median {0:P1} (max {1:P1}); |p-0.5| max over last 1000 steps, median {2:F4}; mean flips of predicted output per run {3:F0}",
            Med(new List<double>(accE)), MaxOf(accE), Med(devE), (double)flips / seeds));
        sb.AppendLine(string.Format("  HIDDEN:     median |p_T-0.5| {0:F4} (max {1:F4}); mean log score last 1000 median {2:F4} (ln 0.5 = -0.6931)",
            Med(new List<double>(devH)), MaxOf(devH), Med(lsH)));
        sb.AppendLine(string.Format("  NOFEEDBACK: median |p_T-0.3| {0:F4} (max {1:F4}); definite-predictor accuracy last 1000 median {2:F3} (min {3:F3}, max {4:F3})",
            Med(new List<double>(devN)), MaxOf(devN), Med(new List<double>(accN)), MinOf(accN), MaxOf(accN)));
        return sb.ToString();
    }

    static double MaxOf(List<double> v) { double m = double.NegativeInfinity; foreach (var x in v) m = Math.Max(m, x); return m; }
    static double MinOf(List<double> v) { double m = double.PositiveInfinity; foreach (var x in v) m = Math.Min(m, x); return m; }

    public static string RunAll(int seeds) { return RunV4d(seeds) + RunV4e(seeds); }

    // EXPLORATORY (added after the registered run; not pre-registered): longer runs of the single model.
    public static string ExploreSingle(int seeds)
    {
        var sb = new StringBuilder();
        sb.AppendLine("EXPLORATORY (not pre-registered): single self-model, longer runs; median theta_T and rel. error; diverged count.");
        double[] bs = { 0.5, 0.9, 1.1 }; int[] Ts = { 5000, 20000, 100000 };
        foreach (double b in bs)
            foreach (int T in Ts)
            {
                var th = new List<double>(); int div = 0;
                for (int s = 0; s < seeds; s++)
                {
                    var r = new Random(70001 * (s + 1) + (int)(b * 1000) + T);
                    bool d; double t = Single(b, T, 0.999, r, out d);
                    if (d) div++; th.Add(t);
                }
                double ts = A / (1 - b), mt = Med(th);
                sb.AppendLine(string.Format("  b={0,4} T={1,6}: median theta_T {2,9:F3} (theta* {3:F3}, rel.err {4:P1}); diverged {5}/{6}", b, T, mt, ts, Math.Abs(mt - ts) / Math.Abs(ts), div, seeds));
            }
        return sb.ToString();
    }
}
