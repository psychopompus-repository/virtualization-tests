// Virtualization2b6c.cs - test V2b-6c: locating the adapter at small data (Rule 1 = V2b-6b's, Rule 2 = the midpoint rule).
// Predictions: virtualization2b6c_predictions.md (Part A recorded 2026-11-22 16:32 UTC, before this code).
// Standalone:
//   Add-Type -Path Virtualization2b6c.cs
//   [Virtualization2b6c]::Calibrate("virtualization2b6c_calibration.csv")
//   [Virtualization2b6c]::PartB("virtualization2b6c_calibration.csv")
//   [Virtualization2b6c]::Run(20, "virtualization2b6c_perseed", "virtualization2b6c_calibration.csv")
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;

public static class Virtualization2b6c
{
    public const int Burn = 10000, Obs = 400, Afix = 800, S = 10000, Bshort = 200, MinTrials = 10;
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
    static int Key(int src) { return (src == 1 || src == 3) ? 1 : 0; }

    // groups: 0 = A, 1 = B, 2 = C, 3 = D free, 4 = D frozen
    public class RunOut { public double[] y, c; public List<int> tt = new List<int>(), ss = new List<int>(), gr = new List<int>(); public double Dl, Pp; public int FirstFrozen = int.MaxValue; }

    public static RunOut Gen(int src, int W, double G, Random r, Random sch)
    {
        int tc = Obs + Afix, tr = tc + S + W, T = tr + W + 2;
        var o = new RunOut { y = new double[T], c = new double[T] };
        double g = r.NextDouble() < 0.5 ? -G : G, y = g, J = 0, kh = 1, Suu = 1, Suy = 1;
        int holdFrom = int.MinValue, holdTo = int.MinValue; double holdVal = 0; bool firstFrozen = false; int kD = 0;
        for (int t = -Burn; t < T; t++)
        {
            double uf = r.NextDouble(), e = Gauss(r);
            if (uf >= Stay) g = -g;
            if (t == Obs) { var ay = new List<double>(Obs); for (int i = 0; i < Obs; i++) ay.Add(Math.Abs(o.y[i])); o.Dl = Med(ay); o.Pp = 3.0 * o.Dl; }
            double kappa = (t >= tc && t < tr) ? KThick : 1.0;
            double cnat;
            switch (src) { case 0: cnat = g; break; case 1: cnat = g + J; break; case 3: cnat = y + (g + J - y) / kh; break; default: cnat = y + (g - y) / kh; break; }
            double p = 0; int grp = -1;
            if (t >= Obs && t < Obs + Afix && (t - Obs) % 20 == 0) grp = 0;
            else if (t >= tc && t < tc + Bshort && (t - tc) % 10 == 0) grp = 1;
            else if (t >= tc + S && t < tc + S + W && (t - tc - S) % 20 == 0) grp = 2;
            else if (t >= tr && t < tr + W && (t - tr) % 10 == 0)
            {
                bool frozen; if (kD % 2 == 0) { firstFrozen = sch.NextDouble() < 0.5; frozen = firstFrozen; } else frozen = !firstFrozen; kD++;
                grp = frozen ? 4 : 3;
                if (frozen) { holdFrom = t; holdTo = t + 2; holdVal = cnat; if (t < o.FirstFrozen) o.FirstFrozen = t; }
            }
            if (grp >= 0) { int s = sch.NextDouble() < 0.5 ? 1 : -1; p = s * o.Pp; o.tt.Add(t); o.ss.Add(s); o.gr.Add(grp); }
            bool held = t >= holdFrom && t < holdTo;
            double u;
            switch (src)
            {
                case 0: u = (1 - A) * (g - y); break;
                case 1: u = (1 - A) * (g + J - y); break;
                case 2: u = (1 - A) * (g - y) / kh; break;
                case 3: u = (1 - A) * (g + J - y) / kh; break;
                default: u = held ? (1 - A) * (holdVal - y) : (1 - A) * (g - y) / kh; break;
            }
            if (t >= 0) { o.y[t] = y; o.c[t] = held ? holdVal : cnat; }
            double yn = y + kappa * u + Sg * e + p;
            if (Adaptive(src)) { double dy = yn - y; Suu = Lam * Suu + u * u; Suy = Lam * Suy + u * dy; kh = Math.Min(5.0, Math.Max(0.05, Suy / Suu)); }
            if (Integral(src)) J += Kint * (g - yn);
            y = yn;
        }
        return o;
    }

    public class Res
    {
        public double Dl; public int[] Nw = new int[5]; public double[] Sum = new double[5], Sq = new double[5];
        public double Zg, Z1, Z2; public string Gate, Fz1, Lab1, Lab2;
        public double M(int w) { return Nw[w] > 0 ? Sum[w] / Nw[w] : double.NaN; }
        public double V(int w) { int n = Nw[w]; if (n < 2) return double.NaN; double m = Sum[w] / n; return (Sq[w] - n * m * m) / (n - 1); }
    }
    static string Tri(double z) { return z >= Zc ? "after-effect" : z <= -Zc ? "reverse" : "none"; }
    public static Res Read(RunOut o)
    {
        var q = new Res { Dl = o.Dl };
        for (int j = 0; j < o.tt.Count; j++) { int t = o.tt[j], w = o.gr[j]; double R = 1 - o.ss[j] * (o.y[t + 2] - o.y[t]) / o.Pp; q.Nw[w]++; q.Sum[w] += R; q.Sq[w] += R * R; }
        q.Gate = "none"; q.Fz1 = "none"; q.Lab1 = "unclassified"; q.Lab2 = "unclassified"; q.Zg = q.Z1 = q.Z2 = double.NaN;
        if (q.Nw[0] < MinTrials || q.Nw[3] < MinTrials || q.Nw[4] < MinTrials) { q.Gate = "none"; q.Fz1 = "none"; return q; }
        q.Zg = (q.M(3) - q.M(0)) / Math.Sqrt(q.V(3) / q.Nw[3] + q.V(0) / q.Nw[0]); q.Gate = Tri(q.Zg);
        q.Z1 = (q.M(4) - q.M(0)) / Math.Sqrt(q.V(4) / q.Nw[4] + q.V(0) / q.Nw[0]); q.Fz1 = Tri(q.Z1);
        q.Z2 = (q.M(4) - 0.5 * (q.M(3) + q.M(0))) / Math.Sqrt(q.V(4) / q.Nw[4] + 0.25 * q.V(3) / q.Nw[3] + 0.25 * q.V(0) / q.Nw[0]);
        if (q.Gate == "none") { q.Lab1 = q.Fz1 == "none" ? "fixed policy" : "unclassified"; q.Lab2 = "fixed policy"; }
        else if (q.Gate == "reverse") { q.Lab1 = "unclassified"; q.Lab2 = "unclassified"; }
        else
        {
            q.Lab1 = q.Fz1 == "after-effect" ? "adapts itself" : q.Fz1 == "none" ? "adapted from outside" : "unclassified";
            q.Lab2 = q.Z2 >= 0 ? "adapts itself" : "adapted from outside";
        }
        return q;
    }
    static bool Misattr(int src, string lab) { return ((src == 2 || src == 3) && lab == "adapted from outside") || (src == 4 && lab == "adapts itself"); }

    static readonly double[] lf = BuildLf(1000);
    static double[] BuildLf(int n) { var f = new double[n + 1]; for (int i = 1; i <= n; i++) f[i] = f[i - 1] + Math.Log(i); return f; }
    static double Pmf(int n, int k, double q) { q = Math.Min(1 - 1e-15, Math.Max(1e-15, q)); return Math.Exp(lf[n] - lf[k] - lf[n - k] + k * Math.Log(q) + (n - k) * Math.Log(1 - q)); }
    static void Interval(int m, double p, out int lo, out int hi) { double c = 0; lo = 0; hi = m; bool gotLo = false; for (int k = 0; k <= m; k++) { c += Pmf(m, k, p); if (!gotLo && c > 0.005) { lo = k; gotLo = true; } if (c >= 0.995) { hi = k; break; } } }
    static int ArgMax(int[] v) { int b = 0; for (int i = 1; i < v.Length; i++) if (v[i] > v[b]) b = i; return b; }

    public class Pop { public double G; public int Src; public double[] R = new double[5]; }
    public class Freq { public double G; public int Src, W, Rn, Mis1, Mis2; public int[] Gt = new int[3], L1 = new int[4], L2 = new int[4]; }
    static string FreqPath(string calPath) { return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(calPath)), Path.GetFileNameWithoutExtension(calPath) + "_freq.csv"); }

    public static string Calibrate(string calPath)
    {
        var sb = new StringBuilder(); var pops = new List<Pop>(); var freqs = new List<Freq>();
        sb.AppendLine("V2b-6c calibration. Population: 1000 runs at W = 800 per source and G (seeds 120,000,000+). Replicates: 400 per source, G and W in {200, 400} (seeds 130,000,000+).");
        for (int gi = 0; gi < 2; gi++)
        {
            double G = Gs[gi];
            sb.AppendLine(); sb.AppendLine(string.Format(IC, "===== G = {0} =====", G));
            sb.AppendLine("  source | R_A, R_B, R_C, R_D free, R_D frozen (pooled)");
            for (int s = 0; s < 5; s++)
            {
                int R = 1000, src = s; var rs = new Res[R];
                Parallel.For(0, R, run => { int seed = 120000000 + ((gi * 2 + Key(src)) * 1000 + run) * 29; rs[run] = Read(Gen(src, 800, G, new Random(seed), new Random(seed + 2000000))); });
                var p = new Pop { G = G, Src = s }; var n = new int[5];
                foreach (var q in rs) for (int w = 0; w < 5; w++) { p.R[w] += q.Sum[w]; n[w] += q.Nw[w]; }
                for (int w = 0; w < 5; w++) p.R[w] /= n[w];
                pops.Add(p);
                sb.AppendLine(string.Format(IC, "  {0,-8} | {1:F4}, {2:F4}, {3:F4}, {4:F4}, {5:F4}", Names[s], p.R[0], p.R[1], p.R[2], p.R[3], p.R[4]));
            }
            sb.AppendLine("  Replicates (400 each): gate (after-effect, reverse, none) | Rule 1 labels (self, outside, fixed, unc) | Rule 2 labels (self, outside, fixed, unc) | misattributions Rule 1, Rule 2");
            for (int s = 0; s < 5; s++)
                for (int wi = 0; wi < 2; wi++)
                {
                    int W = wi == 0 ? 200 : 400, R = 400, src = s; var rs = new Res[R];
                    Parallel.For(0, R, rep => { int seed = 130000000 + ((((rep * 2 + wi) * 2 + Key(src)) * 2 + gi)) * 31; rs[rep] = Read(Gen(src, W, G, new Random(seed), new Random(seed + 2000000))); });
                    var f = new Freq { G = G, Src = s, W = W, Rn = R };
                    foreach (var q in rs)
                    {
                        f.Gt[Array.IndexOf(AeNames, q.Gate)]++; f.L1[Array.IndexOf(LabNames, q.Lab1)]++; f.L2[Array.IndexOf(LabNames, q.Lab2)]++;
                        if (Misattr(s, q.Lab1)) f.Mis1++; if (Misattr(s, q.Lab2)) f.Mis2++;
                    }
                    freqs.Add(f);
                    sb.AppendLine(string.Format(IC, "  {0,-8} W={1,4} | ({2},{3},{4}) | ({5},{6},{7},{8}) | ({9},{10},{11},{12}) | {13}, {14}",
                        Names[s], W, f.Gt[0], f.Gt[1], f.Gt[2], f.L1[0], f.L1[1], f.L1[2], f.L1[3], f.L2[0], f.L2[1], f.L2[2], f.L2[3], f.Mis1, f.Mis2));
                }
        }
        var sp = new StringBuilder(); sp.AppendLine("G,source,R_A,R_B,R_C,R_Dfree,R_Dfrozen");
        foreach (var p in pops) sp.AppendLine(string.Format(IC, "{0},{1},{2:F6},{3:F6},{4:F6},{5:F6},{6:F6}", p.G, Names[p.Src], p.R[0], p.R[1], p.R[2], p.R[3], p.R[4]));
        File.WriteAllText(calPath, sp.ToString());
        var sf = new StringBuilder(); sf.AppendLine("G,source,W,R,gate_after,gate_reverse,gate_none,r1_self,r1_outside,r1_fixed,r1_unc,r2_self,r2_outside,r2_fixed,r2_unc,mis1,mis2");
        foreach (var f in freqs) sf.AppendLine(string.Format(IC, "{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14},{15},{16}", f.G, Names[f.Src], f.W, f.Rn, f.Gt[0], f.Gt[1], f.Gt[2], f.L1[0], f.L1[1], f.L1[2], f.L1[3], f.L2[0], f.L2[1], f.L2[2], f.L2[3], f.Mis1, f.Mis2));
        File.WriteAllText(FreqPath(calPath), sf.ToString());

        int pass = 0, fail = 0;
        Action<string, bool> Rep = (txt, ok) => { sb.AppendLine("  " + txt + " " + (ok ? "PASS" : "FAIL")); if (ok) pass++; else fail++; };
        Func<double, int, Pop> C = (G, s) => pops.Find(q => q.G == G && q.Src == s);
        sb.AppendLine(); sb.AppendLine("Part A1 (recorded 16:32 UTC):");
        foreach (double G in Gs)
        {
            for (int s = 0; s < 2; s++)
            {
                var a = C(G, s);
                Rep(string.Format(IC, "A1 G={0} {1} |R_D free - R_A| = {2:F4} (<= 0.02)", G, Names[s], Math.Abs(a.R[3] - a.R[0])), Math.Abs(a.R[3] - a.R[0]) <= 0.02);
                Rep(string.Format(IC, "A1 G={0} {1} |R_D frozen - R_A| = {2:F4} (<= 0.02)", G, Names[s], Math.Abs(a.R[4] - a.R[0])), Math.Abs(a.R[4] - a.R[0]) <= 0.02);
            }
            for (int s = 2; s < 4; s++) { var a = C(G, s); Rep(string.Format(IC, "A1 G={0} {1} |R_D frozen - R_D free| = {2:F4} (<= 0.03)", G, Names[s], Math.Abs(a.R[4] - a.R[3])), Math.Abs(a.R[4] - a.R[3]) <= 0.03); }
            {
                var c = C(G, 4);
                Rep(string.Format(IC, "A1 G={0} COACH |R_D frozen - R_A| = {1:F4} (<= 0.02)", G, Math.Abs(c.R[4] - c.R[0])), Math.Abs(c.R[4] - c.R[0]) <= 0.02);
                Rep(string.Format(IC, "A1 G={0} COACH R_D free - R_A = {1:F4} (>= 0.30)", G, c.R[3] - c.R[0]), c.R[3] - c.R[0] >= 0.30);
            }
            foreach (int W in new[] { 200, 400 })
            {
                int m1 = 0, m2 = 0, n = 0; foreach (var f in freqs) if (f.G == G && f.W == W && f.Src >= 2) { m1 += f.Mis1; m2 += f.Mis2; n += f.Rn; }
                Rep(string.Format(IC, "A1 G={0} W={1}: misattribution rate Rule 2 {2}/{4} < Rule 1 {3}/{4}", G, W, m2, m1, n), m2 < m1);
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
            for (int k = 0; k < 3; k++) f.Gt[k] = int.Parse(a[4 + k]);
            for (int k = 0; k < 4; k++) { f.L1[k] = int.Parse(a[7 + k]); f.L2[k] = int.Parse(a[11 + k]); }
            f.Mis1 = int.Parse(a[15]); f.Mis2 = int.Parse(a[16]); list.Add(f);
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
            a = ArgMax(f.Gt); p = (double)f.Gt[a] / f.Rn; Interval(20, p, out lo, out hi); res.Add(new Pred { G = f.G, Src = f.Src, W = f.W, Kind = "gate", Name = AeNames[a], P = p, Lo = lo, Hi = hi });
            a = ArgMax(f.L1); p = (double)f.L1[a] / f.Rn; Interval(20, p, out lo, out hi); res.Add(new Pred { G = f.G, Src = f.Src, W = f.W, Kind = "rule1", Name = LabNames[a], P = p, Lo = lo, Hi = hi });
            a = ArgMax(f.L2); p = (double)f.L2[a] / f.Rn; Interval(20, p, out lo, out hi); res.Add(new Pred { G = f.G, Src = f.Src, W = f.W, Kind = "rule2", Name = LabNames[a], P = p, Lo = lo, Hi = hi });
        }
        return res;
    }
    public static string PartB(string calPath)
    {
        var fs = ReadFreq(calPath); var preds = Predictions(fs); var sb = new StringBuilder();
        sb.AppendLine("| G | source | W | gate: p, 99 % interval of 20 | Rule 1 label: p, interval | Rule 2 label: p, interval |");
        sb.AppendLine("|---|---|---|---|---|---|");
        foreach (var f in fs)
        {
            var a = preds.Find(q => q.G == f.G && q.Src == f.Src && q.W == f.W && q.Kind == "gate");
            var b = preds.Find(q => q.G == f.G && q.Src == f.Src && q.W == f.W && q.Kind == "rule1");
            var c = preds.Find(q => q.G == f.G && q.Src == f.Src && q.W == f.W && q.Kind == "rule2");
            sb.AppendLine(string.Format(IC, "| {0} | {1} | {2} | \"{3}\" p = {4:F3}, [{5}, {6}] | \"{7}\" p = {8:F3}, [{9}, {10}] | \"{11}\" p = {12:F3}, [{13}, {14}] |",
                f.G, Names[f.Src], f.W, a.Name, a.P, a.Lo, a.Hi, b.Name, b.P, b.Lo, b.Hi, c.Name, c.P, c.Lo, c.Hi));
        }
        return sb.ToString();
    }

    public static string Run(int seeds, string csvPrefix, string calPath)
    {
        var preds = Predictions(ReadFreq(calPath));
        var sb = new StringBuilder(); var all = new Dictionary<string, Res[]>(); int mism = 0;
        sb.AppendLine("V2b-6c main run. Window A fixed at 800 steps (40 trials); B 200 steps; C and D of length W; D has free and frozen trials in random pairs. 20 seeds per cell.");
        sb.AppendLine("Columns: Rule 2 correct | gate (after, reverse, none) | Rule 1 labels (self, outside, fixed, unc) | Rule 2 labels (self, outside, fixed, unc) | misattributions R1, R2 | median R_A, R_D free, R_D frozen");
        for (int gi = 0; gi < 2; gi++)
        {
            double G = Gs[gi];
            sb.AppendLine(); sb.AppendLine(string.Format(IC, "===== G = {0} =====", G));
            var csv = new StringBuilder(); csv.AppendLine("source,W,seed,D,nA,nDfree,nDfrozen,R_A,R_Dfree,R_Dfrozen,z_gate,gate,z_rule1,frozen_rule1,label_rule1,z_rule2,label_rule2");
            for (int s = 0; s < 5; s++)
            {
                sb.AppendLine(Names[s] + " (expected " + Exp[s] + ")");
                for (int wi = 0; wi < Ws.Length; wi++)
                {
                    int W = Ws[wi], src = s; var res = new Res[seeds]; var mm = new int[seeds];
                    Parallel.For(0, seeds, i =>
                    {
                        int seed = 100000000 + ((((i * 5 + wi) * 2 + Key(src)) * 2 + gi)) * 1033;
                        var o = Gen(src, W, G, new Random(seed), new Random(seed + 5000000)); res[i] = Read(o);
                        if (src == 4)
                        {
                            var l = Gen(2, W, G, new Random(seed), new Random(seed + 5000000)); int upto = Math.Min(o.FirstFrozen, o.y.Length);
                            for (int t = 0; t < upto; t++) if (l.y[t] != o.y[t] || l.c[t] != o.c[t]) { mm[i] = 1; break; }
                        }
                    });
                    all[gi + ":" + s + ":" + W] = res;
                    int ok = 0, m1 = 0, m2 = 0; var gt = new int[3]; var l1 = new int[4]; var l2 = new int[4]; var ra = new List<double>(); var rf = new List<double>(); var rz = new List<double>();
                    for (int i = 0; i < seeds; i++)
                    {
                        var q = res[i]; mism += mm[i]; if (q.Lab2 == Exp[s]) ok++; if (Misattr(s, q.Lab1)) m1++; if (Misattr(s, q.Lab2)) m2++;
                        gt[Array.IndexOf(AeNames, q.Gate)]++; l1[Array.IndexOf(LabNames, q.Lab1)]++; l2[Array.IndexOf(LabNames, q.Lab2)]++;
                        ra.Add(q.M(0)); rf.Add(q.M(3)); rz.Add(q.M(4));
                        csv.AppendLine(string.Format(IC, "{0},{1},{2},{3:F4},{4},{5},{6},{7:F4},{8:F4},{9:F4},{10:F3},{11},{12:F3},{13},{14},{15:F3},{16}",
                            Names[s], W, i, q.Dl, q.Nw[0], q.Nw[3], q.Nw[4], q.M(0), q.M(3), q.M(4), q.Zg, q.Gate, q.Z1, q.Fz1, q.Lab1, q.Z2, q.Lab2));
                    }
                    sb.AppendLine(string.Format(IC, "  W={0,5} | {1,2}/{2} | ({3,2},{4,2},{5,2}) | ({6},{7},{8},{9}) | ({10},{11},{12},{13}) | mis {14}, {15} | R={16:F2},{17:F2},{18:F2}",
                        W, ok, seeds, gt[0], gt[1], gt[2], l1[0], l1[1], l1[2], l1[3], l2[0], l2[1], l2[2], l2[3], m1, m2, Med(ra), Med(rf), Med(rz)));
                }
            }
            if (csvPrefix != null) File.WriteAllText(csvPrefix + "_G" + G.ToString(IC) + ".csv", csv.ToString());
        }

        Func<double, int, int, Res[]> Gc = (G, s, W) => all[(G > 1 ? 1 : 0) + ":" + s + ":" + W];
        Func<Res[], Func<Res, bool>, int> Cnt = (cells, f) => { int k = 0; foreach (var q in cells) if (f(q)) k++; return k; };
        int pass = 0, fail = 0;
        Action<string, bool> Rep = (txt, ok) => { sb.AppendLine("  " + txt + " " + (ok ? "PASS" : "FAIL")); if (ok) pass++; else fail++; };
        sb.AppendLine(); sb.AppendLine("Scoring against virtualization2b6c_predictions.md, Part A2:");
        foreach (double G in Gs)
            for (int s = 0; s < 5; s++)
            {
                int worst = s < 2 ? 0 : 20, at = 0;
                foreach (int W in new[] { 200, 400, 800, 1600 })
                {
                    int k = Cnt(Gc(G, s, W), q => q.Gate == "after-effect");
                    if (s < 2 ? k > worst : k < worst) { worst = k; at = W; }
                }
                if (s < 2) Rep(string.Format(IC, "H1 G={0} {1} worst cell 'after-effect' {2}/20 (at W={3}) (<= 1)", G, Names[s], worst, at), worst <= 1);
                else Rep(string.Format(IC, "H1 G={0} {1} worst cell 'after-effect' {2}/20 (at W={3}) (>= 19)", G, Names[s], worst, at), worst >= 19);
            }
        {
            int m1 = 0, m2 = 0;
            foreach (double G in Gs) foreach (int W in new[] { 200, 400 }) for (int s = 2; s < 5; s++) { foreach (var q in Gc(G, s, W)) { if (Misattr(s, q.Lab1)) m1++; if (Misattr(s, q.Lab2)) m2++; } }
            Rep(string.Format("H2 W in {{200, 400}}, both G: misattributions Rule 2 = {0} < Rule 1 = {1}, and Rule 2 <= 2", m2, m1), m2 < m1 && m2 <= 2);
        }
        for (int s = 0; s < 5; s++) { int k = Cnt(Gc(1.5, s, 1600), q => q.Lab2 == Exp[s]); int need = s < 2 ? 17 : 18; Rep(string.Format("H3 G=1.5 W=1600: {0} Rule 2 '{1}' {2}/20 (>= {3})", Names[s], Exp[s], k, need), k >= need); }
        Rep(string.Format("H4 COACH = LEARNER (y, c) before the first frozen trial: mismatching seeds {0} of 200 (= 0)", mism), mism == 0);
        { int k = 0; foreach (double G in Gs) for (int s = 0; s < 5; s++) k += Cnt(Gc(G, s, 100), q => q.Gate != "none"); Rep(string.Format("H5 W=100: seeds with a gate verdict: {0} (= 0, by construction)", k), k == 0); }
        int pA = pass, fA = fail; pass = 0; fail = 0;
        sb.AppendLine(); sb.AppendLine("Scoring against Part B (99 % binomial intervals):");
        foreach (var q in preds)
        {
            var cells = Gc(q.G, q.Src, q.W);
            int k = q.Kind == "gate" ? Cnt(cells, o => o.Gate == q.Name) : q.Kind == "rule1" ? Cnt(cells, o => o.Lab1 == q.Name) : Cnt(cells, o => o.Lab2 == q.Name);
            Rep(string.Format(IC, "B G={0} {1} W={2}: {3} '{4}' {5}/20 (p = {6:F3}, interval [{7}, {8}])", q.G, Names[q.Src], q.W, q.Kind, q.Name, k, q.P, q.Lo, q.Hi), k >= q.Lo && k <= q.Hi);
        }
        sb.AppendLine(); sb.AppendLine(string.Format("Totals: Part A2 {0} pass, {1} fail; Part B {2} pass, {3} fail.", pA, fA, pass, fail));
        return sb.ToString();
    }
}
