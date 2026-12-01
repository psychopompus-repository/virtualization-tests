// Virtualization2b6b.cs - test V2b-6b: the after-effect as the readout, and who adapts (a hidden coach, a freeze arm).
// Predictions: virtualization2b6b_predictions.md (Part A recorded 2026-11-22 15:55 UTC, before this code).
// Standalone:
//   Add-Type -Path Virtualization2b6b.cs
//   [Virtualization2b6b]::Calibrate("virtualization2b6b_calibration.csv")
//   [Virtualization2b6b]::PartB("virtualization2b6b_calibration.csv")
//   [Virtualization2b6b]::Run(20, "virtualization2b6b_perseed", "virtualization2b6b_calibration.csv")
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;

public static class Virtualization2b6b
{
    public const int Burn = 10000, Obs = 400, S = 10000, Bshort = 200, MinTrials = 10;
    public static readonly string[] Names = { "GOAL", "SELFREG", "LEARNER", "ADAPTREG", "COACH" };
    public static readonly string[] Exp = { "fixed policy", "fixed policy", "adapts itself", "adapts itself", "adapted from outside" };
    static readonly string[] AeNames = { "after-effect", "reverse", "none" };
    static readonly string[] LabNames = { "adapts itself", "adapted from outside", "fixed policy", "unclassified" };
    static readonly int[] Ws = { 100, 200, 400, 800, 1600 };
    static readonly double[] Gs = { 0.6, 1.5 };
    const double A = 0.6, Sg = 0.4, Stay = 0.97, Kint = 0.5, Lam = 0.9995, KThick = 0.4, Zc = 2.054;
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;

    static double Gauss(Random r) { double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble(); return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2); }
    static double Med(List<double> v) { var w = new List<double>(); foreach (var a in v) if (!double.IsNaN(a)) w.Add(a); if (w.Count == 0) return double.NaN; w.Sort(); int n = w.Count; return n % 2 == 1 ? w[n / 2] : 0.5 * (w[n / 2 - 1] + w[n / 2]); }
    static bool Integral(int src) { return src == 1 || src == 3; }
    static bool Adaptive(int src) { return src >= 2; }
    static int Key(int src) { return (src == 1 || src == 3) ? 1 : 0; }   // GOAL/LEARNER/COACH share seeds; SELFREG/ADAPTREG share seeds

    // ---------------- generator ----------------
    // trial groups: 0 = A (free), 1 = B (short, early), 2 = C (late), 3 = D free, 4 = D frozen
    public class RunOut { public double[] y, c; public List<int> tt = new List<int>(), ss = new List<int>(), gr = new List<int>(); public List<double> kh = new List<double>(); public double Dl, Pp; public int FirstFrozen = int.MaxValue; }

    public static RunOut Gen(int src, int W, double G, Random r, Random sch)
    {
        int tc = Obs + W, tr = tc + S + W, T = tr + W + 2;
        var o = new RunOut { y = new double[T], c = new double[T] };
        double g = r.NextDouble() < 0.5 ? -G : G, y = g, J = 0, kh = 1, Suu = 1, Suy = 1;
        int holdFrom = int.MinValue, holdTo = int.MinValue; double holdVal = 0; bool firstFrozen = false; int kD = 0;
        for (int t = -Burn; t < T; t++)
        {
            double uf = r.NextDouble(), e = Gauss(r);
            if (uf >= Stay) g = -g;
            if (t == Obs) { var ay = new List<double>(Obs); for (int i = 0; i < Obs; i++) ay.Add(Math.Abs(o.y[i])); o.Dl = Med(ay); o.Pp = 3.0 * o.Dl; }
            double kappa = (t >= tc && t < tr) ? KThick : 1.0;
            // natural visible candidate
            double cnat;
            switch (src)
            {
                case 0: cnat = g; break;
                case 1: cnat = g + J; break;
                case 3: cnat = y + (g + J - y) / kh; break;
                default: cnat = y + (g - y) / kh; break;      // LEARNER's aim = COACH's bowl
            }
            // trials
            double p = 0; int grp = -1;
            if (t >= Obs && t < Obs + W && (t - Obs) % 20 == 0) grp = 0;
            else if (t >= tc && t < tc + Bshort && (t - tc) % 10 == 0) grp = 1;
            else if (t >= tc + S && t < tc + S + W && (t - tc - S) % 20 == 0) grp = 2;
            else if (t >= tr && t < tr + W && (t - tr) % 10 == 0)
            {
                bool frozen; if (kD % 2 == 0) { firstFrozen = sch.NextDouble() < 0.5; frozen = firstFrozen; } else frozen = !firstFrozen; kD++;
                grp = frozen ? 4 : 3;
                if (frozen) { holdFrom = t; holdTo = t + 2; holdVal = cnat; if (t < o.FirstFrozen) o.FirstFrozen = t; }
            }
            if (grp >= 0) { int s = sch.NextDouble() < 0.5 ? 1 : -1; p = s * o.Pp; o.tt.Add(t); o.ss.Add(s); o.gr.Add(grp); o.kh.Add(kh); }
            bool held = t >= holdFrom && t < holdTo;
            double u;
            switch (src)
            {
                case 0: u = (1 - A) * (g - y); break;
                case 1: u = (1 - A) * (g + J - y); break;
                case 2: u = (1 - A) * (g - y) / kh; break;
                case 3: u = (1 - A) * (g + J - y) / kh; break;
                default: u = held ? (1 - A) * (holdVal - y) : (1 - A) * (g - y) / kh; break;   // COACH: the ball follows the bowl
            }
            if (t >= 0) { o.y[t] = y; o.c[t] = held ? holdVal : cnat; }
            double yn = y + kappa * u + Sg * e + p;
            if (Adaptive(src)) { double dy = yn - y; Suu = Lam * Suu + u * u; Suy = Lam * Suy + u * dy; kh = Math.Min(5.0, Math.Max(0.05, Suy / Suu)); }
            if (Integral(src)) J += Kint * (g - yn);
            y = yn;
        }
        return o;
    }

    // ---------------- readouts ----------------
    public class Res
    {
        public double Dl; public int[] Nw = new int[5]; public double[] Sum = new double[5], Sq = new double[5], Kh = new double[5];
        public double Zf, Zz, Rec; public string Aef, Aez, Lab;
        public double M(int w) { return Nw[w] > 0 ? Sum[w] / Nw[w] : double.NaN; }
        public double V(int w) { int n = Nw[w]; if (n < 2) return double.NaN; double m = Sum[w] / n; return (Sq[w] - n * m * m) / (n - 1); }
    }
    static string Ae(Res q, int w, out double z)
    {
        z = double.NaN; if (q.Nw[0] < MinTrials || q.Nw[w] < MinTrials) return "none";
        z = (q.M(w) - q.M(0)) / Math.Sqrt(q.V(w) / q.Nw[w] + q.V(0) / q.Nw[0]);
        return z >= Zc ? "after-effect" : z <= -Zc ? "reverse" : "none";
    }
    public static Res Read(RunOut o)
    {
        var q = new Res { Dl = o.Dl };
        for (int j = 0; j < o.tt.Count; j++)
        {
            int t = o.tt[j], w = o.gr[j]; double R = 1 - o.ss[j] * (o.y[t + 2] - o.y[t]) / o.Pp;
            q.Nw[w]++; q.Sum[w] += R; q.Sq[w] += R * R; q.Kh[w] += o.kh[j];
        }
        for (int w = 0; w < 5; w++) if (q.Nw[w] > 0) q.Kh[w] /= q.Nw[w];
        q.Aef = Ae(q, 3, out q.Zf); q.Aez = Ae(q, 4, out q.Zz);
        q.Rec = (q.M(2) - q.M(1)) / (q.M(0) - q.M(1));
        bool ok = q.Nw[0] >= MinTrials && q.Nw[3] >= MinTrials && q.Nw[4] >= MinTrials;
        if (!ok) { q.Aef = "none"; q.Aez = "none"; q.Lab = "unclassified"; return q; }
        q.Lab = q.Aef == "after-effect" && q.Aez == "after-effect" ? "adapts itself" : q.Aef == "after-effect" && q.Aez == "none" ? "adapted from outside" : q.Aef == "none" && q.Aez == "none" ? "fixed policy" : "unclassified";
        return q;
    }

    // ---------------- binomial intervals ----------------
    static readonly double[] lf = BuildLf(1000);
    static double[] BuildLf(int n) { var f = new double[n + 1]; for (int i = 1; i <= n; i++) f[i] = f[i - 1] + Math.Log(i); return f; }
    static double Pmf(int n, int k, double q) { q = Math.Min(1 - 1e-15, Math.Max(1e-15, q)); return Math.Exp(lf[n] - lf[k] - lf[n - k] + k * Math.Log(q) + (n - k) * Math.Log(1 - q)); }
    static void Interval(int m, double p, out int lo, out int hi) { double c = 0; lo = 0; hi = m; bool gotLo = false; for (int k = 0; k <= m; k++) { c += Pmf(m, k, p); if (!gotLo && c > 0.005) { lo = k; gotLo = true; } if (c >= 0.995) { hi = k; break; } } }
    static int ArgMax(int[] v) { int b = 0; for (int i = 1; i < v.Length; i++) if (v[i] > v[b]) b = i; return b; }

    // ---------------- calibration ----------------
    public class Pop { public double G; public int Src; public double[] R = new double[5], Kh = new double[5]; }
    public class Freq { public double G; public int Src, W, Rn; public int[] Af = new int[3], Az = new int[3], Lab = new int[4]; }
    static string FreqPath(string calPath) { return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(calPath)), Path.GetFileNameWithoutExtension(calPath) + "_freq.csv"); }

    public static string Calibrate(string calPath)
    {
        var sb = new StringBuilder(); var pops = new List<Pop>(); var freqs = new List<Freq>();
        sb.AppendLine("V2b-6b calibration. Population: 1000 runs at W = 800 per source and G, pooled (seeds 250,000,000+).");
        sb.AppendLine("Frequencies: 400 replicates per source, G and W in {800, 1600} (seeds 270,000,000+).");
        for (int gi = 0; gi < 2; gi++)
        {
            double G = Gs[gi];
            sb.AppendLine(); sb.AppendLine(string.Format(IC, "===== G = {0} =====", G));
            sb.AppendLine("  source | R_A, R_B, R_C, R_D free, R_D frozen (pooled) | kappa-hat A, B, C, D");
            for (int s = 0; s < 5; s++)
            {
                int R = 1000, src = s; var rs = new Res[R];
                Parallel.For(0, R, run =>
                {
                    int seed = 250000000 + ((gi * 2 + Key(src)) * 1000 + run) * 53;
                    rs[run] = Read(Gen(src, 800, G, new Random(seed), new Random(seed + 10000000)));
                });
                var p = new Pop { G = G, Src = s }; var n = new int[5];
                foreach (var q in rs) for (int w = 0; w < 5; w++) { p.R[w] += q.Sum[w]; n[w] += q.Nw[w]; p.Kh[w] += q.Kh[w] * q.Nw[w]; }
                for (int w = 0; w < 5; w++) { p.R[w] /= n[w]; p.Kh[w] /= n[w]; }
                pops.Add(p);
                sb.AppendLine(string.Format(IC, "  {0,-8} | {1:F4}, {2:F4}, {3:F4}, {4:F4}, {5:F4} | {6:F3}, {7:F3}, {8:F3}, {9:F3}", Names[s], p.R[0], p.R[1], p.R[2], p.R[3], p.R[4], p.Kh[0], p.Kh[1], p.Kh[2], p.Kh[3]));
            }
            sb.AppendLine("  Replicate frequencies (400 each): free after-effect (after-effect, reverse, none) | frozen (after-effect, reverse, none) | label (adapts itself, from outside, fixed, unc)");
            for (int s = 0; s < 5; s++)
                for (int wi = 0; wi < 2; wi++)
                {
                    int W = wi == 0 ? 800 : 1600, R = 400, src = s; var rs = new Res[R];
                    Parallel.For(0, R, rep =>
                    {
                        int seed = 270000000 + ((((rep * 2 + wi) * 2 + Key(src)) * 2 + gi)) * 67;
                        rs[rep] = Read(Gen(src, W, G, new Random(seed), new Random(seed + 10000000)));
                    });
                    var f = new Freq { G = G, Src = s, W = W, Rn = R };
                    foreach (var q in rs) { f.Af[Array.IndexOf(AeNames, q.Aef)]++; f.Az[Array.IndexOf(AeNames, q.Aez)]++; f.Lab[Array.IndexOf(LabNames, q.Lab)]++; }
                    freqs.Add(f);
                    sb.AppendLine(string.Format(IC, "  {0,-8} W={1,4} | ({2},{3},{4}) | ({5},{6},{7}) | ({8},{9},{10},{11})", Names[s], W, f.Af[0], f.Af[1], f.Af[2], f.Az[0], f.Az[1], f.Az[2], f.Lab[0], f.Lab[1], f.Lab[2], f.Lab[3]));
                }
        }
        var sp = new StringBuilder(); sp.AppendLine("G,source,R_A,R_B,R_C,R_Dfree,R_Dfrozen,kh_A,kh_B,kh_C,kh_D");
        foreach (var p in pops) sp.AppendLine(string.Format(IC, "{0},{1},{2:F6},{3:F6},{4:F6},{5:F6},{6:F6},{7:F6},{8:F6},{9:F6},{10:F6}", p.G, Names[p.Src], p.R[0], p.R[1], p.R[2], p.R[3], p.R[4], p.Kh[0], p.Kh[1], p.Kh[2], p.Kh[3]));
        File.WriteAllText(calPath, sp.ToString());
        var sf = new StringBuilder(); sf.AppendLine("G,source,W,R,f_after,f_reverse,f_none,z_after,z_reverse,z_none,lab_self,lab_outside,lab_fixed,lab_unc");
        foreach (var f in freqs) sf.AppendLine(string.Format(IC, "{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13}", f.G, Names[f.Src], f.W, f.Rn, f.Af[0], f.Af[1], f.Af[2], f.Az[0], f.Az[1], f.Az[2], f.Lab[0], f.Lab[1], f.Lab[2], f.Lab[3]));
        File.WriteAllText(FreqPath(calPath), sf.ToString());

        int pass = 0, fail = 0;
        Action<string, bool> Rep = (txt, ok) => { sb.AppendLine("  " + txt + " " + (ok ? "PASS" : "FAIL")); if (ok) pass++; else fail++; };
        Func<double, int, Pop> C = (G, s) => pops.Find(q => q.G == G && q.Src == s);
        string[] wn = { "A", "B", "C", "D free", "D frozen" };
        sb.AppendLine(); sb.AppendLine("Part A1 (analytic expectations, recorded 15:55 UTC) against the population values:");
        foreach (double G in Gs)
        {
            double[][] fv = { new[] { 0.40, 0.16, 0.16, 0.40, 0.40 }, new[] { 0.60, 0.24, 0.24, 0.60, 0.60 } };
            for (int s = 0; s < 2; s++) for (int w = 0; w < 5; w++)
                    Rep(string.Format(IC, "A1 G={0} {1} R_{2} = {3:F4} (within 0.02 of {4:F2})", G, Names[s], wn[w], C(G, s).R[w], fv[s][w]), Math.Abs(C(G, s).R[w] - fv[s][w]) <= 0.02);
            for (int s = 2; s < 4; s++)
            {
                var a = C(G, s); var f = C(G, s - 2); double bmax = s == 2 ? 0.22 : 0.33, dmin = s == 2 ? 0.60 : 0.90;
                Rep(string.Format(IC, "A2 G={0} {1} |R_A - {2} R_A| = {3:F4} (<= 0.02)", G, Names[s], Names[s - 2], Math.Abs(a.R[0] - f.R[0])), Math.Abs(a.R[0] - f.R[0]) <= 0.02);
                Rep(string.Format(IC, "A2 G={0} {1} R_B = {2:F4} (<= {3:F2})", G, Names[s], a.R[1], bmax), a.R[1] <= bmax);
                Rep(string.Format(IC, "A2 G={0} {1} |R_C - R_A| = {2:F4} (<= 0.03)", G, Names[s], Math.Abs(a.R[2] - a.R[0])), Math.Abs(a.R[2] - a.R[0]) <= 0.03);
                Rep(string.Format(IC, "A2 G={0} {1} R_D free = {2:F4} (>= {3:F2})", G, Names[s], a.R[3], dmin), a.R[3] >= dmin);
                Rep(string.Format(IC, "A2 G={0} {1} |R_D frozen - R_D free| = {2:F4} (<= 0.03)", G, Names[s], Math.Abs(a.R[4] - a.R[3])), Math.Abs(a.R[4] - a.R[3]) <= 0.03);
            }
            {
                var c = C(G, 4); var l = C(G, 2);
                bool same = c.R[0] == l.R[0] && c.R[1] == l.R[1] && c.R[2] == l.R[2];
                Rep(string.Format(IC, "A3 G={0} COACH R_A, R_B, R_C identical to LEARNER's ({1:F4}, {2:F4}, {3:F4})", G, c.R[0], c.R[1], c.R[2]), same);
                Rep(string.Format(IC, "A3 G={0} COACH R_D free = {1:F4} (>= 0.60)", G, c.R[3]), c.R[3] >= 0.60);
                Rep(string.Format(IC, "A3 G={0} COACH |R_D frozen - 0.40| = {1:F4} (<= 0.02)", G, Math.Abs(c.R[4] - 0.40)), Math.Abs(c.R[4] - 0.40) <= 0.02);
            }
        }
        sb.AppendLine(string.Format("Part A1 totals: {0} pass, {1} fail.", pass, fail));
        return sb.ToString();
    }

    public static List<Freq> ReadFreq(string calPath)
    {
        var list = new List<Freq>(); var lines = File.ReadAllLines(FreqPath(calPath));
        for (int i = 1; i < lines.Length; i++)
        {
            if (lines[i].Trim().Length == 0) continue;
            var a = lines[i].Split(','); var f = new Freq { G = double.Parse(a[0], IC), Src = Array.IndexOf(Names, a[1]), W = int.Parse(a[2]), Rn = int.Parse(a[3]) };
            for (int k = 0; k < 3; k++) { f.Af[k] = int.Parse(a[4 + k]); f.Az[k] = int.Parse(a[7 + k]); }
            for (int k = 0; k < 4; k++) f.Lab[k] = int.Parse(a[10 + k]);
            list.Add(f);
        }
        return list;
    }
    public class Pred { public double G; public int Src, W; public string Kind, Name; public double P; public int Lo, Hi; }
    public static List<Pred> Predictions(List<Freq> fs)
    {
        var res = new List<Pred>();
        foreach (var f in fs)
        {
            int lo, hi, a; double p;
            a = ArgMax(f.Af); p = (double)f.Af[a] / f.Rn; Interval(20, p, out lo, out hi); res.Add(new Pred { G = f.G, Src = f.Src, W = f.W, Kind = "free", Name = AeNames[a], P = p, Lo = lo, Hi = hi });
            a = ArgMax(f.Az); p = (double)f.Az[a] / f.Rn; Interval(20, p, out lo, out hi); res.Add(new Pred { G = f.G, Src = f.Src, W = f.W, Kind = "frozen", Name = AeNames[a], P = p, Lo = lo, Hi = hi });
            a = ArgMax(f.Lab); p = (double)f.Lab[a] / f.Rn; Interval(20, p, out lo, out hi); res.Add(new Pred { G = f.G, Src = f.Src, W = f.W, Kind = "label", Name = LabNames[a], P = p, Lo = lo, Hi = hi });
        }
        return res;
    }
    public static string PartB(string calPath)
    {
        var fs = ReadFreq(calPath); var preds = Predictions(fs); var sb = new StringBuilder();
        sb.AppendLine("| G | source | W | free after-effect: p, 99 % interval of 20 | frozen after-effect: p, interval | label: p, interval |");
        sb.AppendLine("|---|---|---|---|---|---|");
        foreach (var f in fs)
        {
            var a = preds.Find(q => q.G == f.G && q.Src == f.Src && q.W == f.W && q.Kind == "free");
            var b = preds.Find(q => q.G == f.G && q.Src == f.Src && q.W == f.W && q.Kind == "frozen");
            var l = preds.Find(q => q.G == f.G && q.Src == f.Src && q.W == f.W && q.Kind == "label");
            sb.AppendLine(string.Format(IC, "| {0} | {1} | {2} | \"{3}\" p = {4:F3}, [{5}, {6}] | \"{7}\" p = {8:F3}, [{9}, {10}] | \"{11}\" p = {12:F3}, [{13}, {14}] |",
                f.G, Names[f.Src], f.W, a.Name, a.P, a.Lo, a.Hi, b.Name, b.P, b.Lo, b.Hi, l.Name, l.P, l.Lo, l.Hi));
        }
        return sb.ToString();
    }

    // ---------------- main run ----------------
    public static string Run(int seeds, string csvPrefix, string calPath)
    {
        var preds = Predictions(ReadFreq(calPath));
        var sb = new StringBuilder(); var all = new Dictionary<string, Res[]>(); int mism = 0;
        sb.AppendLine("V2b-6b main run. Windows A (normal), B (thick, first 200 steps), C (thick, late), D (normal again; free and frozen trials in random pairs). 20 seeds per cell.");
        sb.AppendLine("Columns: correct label | free after-effect (after, reverse, none) | frozen (after, reverse, none) | median R_A, R_B, R_C, R_D free, R_D frozen | median recovery | labels (self, outside, fixed, unc)");
        for (int gi = 0; gi < 2; gi++)
        {
            double G = Gs[gi];
            sb.AppendLine(); sb.AppendLine(string.Format(IC, "===== G = {0} =====", G));
            var csv = new StringBuilder(); csv.AppendLine("source,W,seed,D,nA,nDfree,nDfrozen,R_A,R_B,R_C,R_Dfree,R_Dfrozen,kh_B,kh_D,recovery,z_free,free,z_frozen,frozen,label");
            for (int s = 0; s < 5; s++)
            {
                sb.AppendLine(Names[s] + " (expected " + Exp[s] + ")");
                for (int wi = 0; wi < Ws.Length; wi++)
                {
                    int W = Ws[wi], src = s; var res = new Res[seeds]; var mm = new int[seeds];
                    Parallel.For(0, seeds, i =>
                    {
                        int seed = 200000000 + ((((i * 5 + wi) * 2 + Key(src)) * 2 + gi)) * 1031;
                        var o = Gen(src, W, G, new Random(seed), new Random(seed + 30000000));
                        res[i] = Read(o);
                        if (src == 4)
                        {
                            var l = Gen(2, W, G, new Random(seed), new Random(seed + 30000000));
                            int upto = Math.Min(o.FirstFrozen, o.y.Length);
                            for (int t = 0; t < upto; t++) if (l.y[t] != o.y[t] || l.c[t] != o.c[t]) { mm[i] = 1; break; }
                        }
                    });
                    all[gi + ":" + s + ":" + W] = res;
                    int ok = 0; var af = new int[3]; var az = new int[3]; var lc = new int[4];
                    var r0 = new List<double>(); var r1 = new List<double>(); var r2 = new List<double>(); var r3 = new List<double>(); var r4 = new List<double>(); var rec = new List<double>();
                    for (int i = 0; i < seeds; i++)
                    {
                        var q = res[i]; mism += mm[i]; if (q.Lab == Exp[s]) ok++;
                        af[Array.IndexOf(AeNames, q.Aef)]++; az[Array.IndexOf(AeNames, q.Aez)]++; lc[Array.IndexOf(LabNames, q.Lab)]++;
                        r0.Add(q.M(0)); r1.Add(q.M(1)); r2.Add(q.M(2)); r3.Add(q.M(3)); r4.Add(q.M(4)); rec.Add(q.Rec);
                        csv.AppendLine(string.Format(IC, "{0},{1},{2},{3:F4},{4},{5},{6},{7:F4},{8:F4},{9:F4},{10:F4},{11:F4},{12:F4},{13:F4},{14:F3},{15:F3},{16},{17:F3},{18},{19}",
                            Names[s], W, i, q.Dl, q.Nw[0], q.Nw[3], q.Nw[4], q.M(0), q.M(1), q.M(2), q.M(3), q.M(4), q.Kh[1], q.Kh[3], q.Rec, q.Zf, q.Aef, q.Zz, q.Aez, q.Lab));
                    }
                    sb.AppendLine(string.Format(IC, "  W={0,5} | {1,2}/{2} | ({3,2},{4,2},{5,2}) | ({6,2},{7,2},{8,2}) | R={9:F2},{10:F2},{11:F2},{12:F2},{13:F2} | rec={14:F2} | ({15},{16},{17},{18})",
                        W, ok, seeds, af[0], af[1], af[2], az[0], az[1], az[2], Med(r0), Med(r1), Med(r2), Med(r3), Med(r4), Med(rec), lc[0], lc[1], lc[2], lc[3]));
                }
            }
            if (csvPrefix != null) File.WriteAllText(csvPrefix + "_G" + G.ToString(IC) + ".csv", csv.ToString());
        }

        Func<double, int, int, Res[]> Gc = (G, s, W) => all[(G > 1 ? 1 : 0) + ":" + s + ":" + W];
        Func<Res[], Func<Res, bool>, int> Cnt = (cells, f) => { int k = 0; foreach (var q in cells) if (f(q)) k++; return k; };
        int pass = 0, fail = 0;
        Action<string, bool> Rep = (txt, ok) => { sb.AppendLine("  " + txt + " " + (ok ? "PASS" : "FAIL")); if (ok) pass++; else fail++; };
        sb.AppendLine(); sb.AppendLine("Scoring against virtualization2b6b_predictions.md, Part A2 (headline, fixed before the calibration):");
        foreach (double G in Gs)
            foreach (int W in new[] { 800, 1600 })
                for (int s = 0; s < 5; s++)
                {
                    int k = Cnt(Gc(G, s, W), q => q.Aef == "after-effect");
                    if (s >= 2) Rep(string.Format(IC, "H1 G={0} W={1}: {2} free 'after-effect' {3}/20 (>= 18)", G, W, Names[s], k), k >= 18);
                    else Rep(string.Format(IC, "H1 G={0} W={1}: {2} free 'after-effect' {3}/20 (<= 2)", G, W, Names[s], k), k <= 2);
                }
        foreach (double G in Gs)
        {
            int c = Cnt(Gc(G, 4, 1600), q => q.Aez == "none"); Rep(string.Format(IC, "H2 G={0} W=1600: COACH frozen 'none' {1}/20 (>= 18)", G, c), c >= 18);
            foreach (int s in new[] { 2, 3 }) { int k = Cnt(Gc(G, s, 1600), q => q.Aez == "after-effect"); Rep(string.Format(IC, "H2 G={0} W=1600: {1} frozen 'after-effect' {2}/20 (>= 18)", G, Names[s], k), k >= 18); }
        }
        Rep(string.Format("H3 COACH = LEARNER (y, c) before the first frozen trial: mismatching seeds {0} of 200 (= 0, by construction)", mism), mism == 0);
        for (int s = 0; s < 5; s++) { int k = Cnt(Gc(1.5, s, 1600), q => q.Lab == Exp[s]); Rep(string.Format("H4 G=1.5 W=1600: {0} '{1}' {2}/20 (>= 16)", Names[s], Exp[s], k), k >= 16); }
        foreach (double G in Gs)
            for (int s = 0; s < 5; s++)
            {
                int mx = 0, at = 0; Func<Res, bool> bad; int lim;
                if (s < 2) { bad = q => q.Aef == "after-effect"; lim = 2; } else { bad = q => q.Aef == "none"; lim = 1; }
                foreach (int W in new[] { 200, 400, 800, 1600 }) { int k = Cnt(Gc(G, s, W), bad); if (k > mx) { mx = k; at = W; } }
                Rep(string.Format(IC, "H5 G={0} {1} worst cell '{2}' {3}/20 (at W={4}) (<= {5})", G, Names[s], s < 2 ? "after-effect" : "none", mx, at, lim), mx <= lim);
            }
        {
            int k = 0; foreach (double G in Gs) for (int s = 0; s < 5; s++) k += Cnt(Gc(G, s, 100), q => q.Aef != "none" || q.Aez != "none");
            Rep(string.Format("H6 W=100: seeds with an after-effect verdict, all sources and G: {0} (= 0, by construction)", k), k == 0);
        }
        int pA = pass, fA = fail; pass = 0; fail = 0;
        sb.AppendLine(); sb.AppendLine("Scoring against Part B (rule of Part A3; 99 % binomial intervals):");
        foreach (var q in preds)
        {
            var cells = Gc(q.G, q.Src, q.W);
            int k = q.Kind == "free" ? Cnt(cells, o => o.Aef == q.Name) : q.Kind == "frozen" ? Cnt(cells, o => o.Aez == q.Name) : Cnt(cells, o => o.Lab == q.Name);
            Rep(string.Format(IC, "B G={0} {1} W={2}: {3} '{4}' {5}/20 (p = {6:F3}, interval [{7}, {8}])", q.G, Names[q.Src], q.W, q.Kind, q.Name, k, q.P, q.Lo, q.Hi), k >= q.Lo && k <= q.Hi);
        }
        sb.AppendLine(); sb.AppendLine(string.Format("Totals: Part A2 {0} pass, {1} fail; Part B {2} pass, {3} fail.", pA, fA, pass, fail));
        return sb.ToString();
    }
}
