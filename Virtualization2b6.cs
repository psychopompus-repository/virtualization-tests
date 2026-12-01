// Virtualization2b6.cs - test V2b-6: does it change how it acts? (policy adaptation under a thick medium).
// Predictions: virtualization2b6_predictions.md (Part A recorded 2026-11-22 15:43 UTC, before this code).
// Standalone:
//   Add-Type -Path Virtualization2b6.cs
//   [Virtualization2b6]::Calibrate("virtualization2b6_calibration.csv")   # population values (Part A1 scoring) + 400-replicate frequencies
//   [Virtualization2b6]::PartB("virtualization2b6_calibration.csv")
//   [Virtualization2b6]::Run(20, "virtualization2b6_perseed", "virtualization2b6_calibration.csv")
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;

public static class Virtualization2b6
{
    public const int Gap = 20, Burn = 10000, Obs = 400, S = 10000, MinTrials = 10;
    public static readonly string[] Names = { "GOAL", "SELFREG", "LEARNER", "ADAPTREG" };
    public static readonly string[] Exp = { "fixed policy", "fixed policy", "adapts its policy", "adapts its policy" };
    static readonly string[] AdNames = { "adapts", "fixed", "neither" };
    static readonly string[] AeNames = { "after-effect", "reverse", "none" };
    static readonly string[] LabNames = { "adapts its policy", "fixed policy", "unclassified" };
    static readonly int[] Ws = { 100, 200, 400, 800, 1600 };
    static readonly double[] Gs = { 0.6, 1.5 };
    const double A = 0.6, Sg = 0.4, Stay = 0.97, Kint = 0.5, Lam = 0.9995, KThick = 0.4, Zc = 2.054;
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;

    static double Gauss(Random r) { double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble(); return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2); }
    static double Med(List<double> v) { var w = new List<double>(); foreach (var a in v) if (!double.IsNaN(a)) w.Add(a); if (w.Count == 0) return double.NaN; w.Sort(); int n = w.Count; return n % 2 == 1 ? w[n / 2] : 0.5 * (w[n / 2 - 1] + w[n / 2]); }
    static bool Integral(int src) { return src == 1 || src == 3; }
    static bool Adaptive(int src) { return src >= 2; }
    static int Key(int src) { return (src == 0 || src == 2) ? 0 : 1; }   // GOAL/LEARNER and SELFREG/ADAPTREG share seeds

    // ---------------- generator ----------------
    public class RunOut { public double[] y; public int[] tt, ss, wn; public double[] kh; public double Dl, Pp; }

    public static RunOut Gen(int src, int W, double G, Random r, Random sch)
    {
        int T = Obs + 3 * W + S + 2;
        int a0 = Obs, b0 = Obs + W, c0 = Obs + W + S, d0 = Obs + 2 * W + S, thickFrom = b0, thickTo = d0;
        int nw = W / Gap; var o = new RunOut { y = new double[T], tt = new int[4 * nw], ss = new int[4 * nw], wn = new int[4 * nw], kh = new double[4 * nw] }; int k = 0;
        int[] starts = { a0, b0, c0, d0 };
        double g = r.NextDouble() < 0.5 ? -G : G, y = g, J = 0, kh = 1, Suu = 1, Suy = 1;
        for (int t = -Burn; t < T; t++)
        {
            double uf = r.NextDouble(), e = Gauss(r);
            if (uf >= Stay) g = -g;
            if (t == Obs) { var ay = new List<double>(Obs); for (int i = 0; i < Obs; i++) ay.Add(Math.Abs(o.y[i])); o.Dl = Med(ay); o.Pp = 3.0 * o.Dl; }
            double kappa = (t >= thickFrom && t < thickTo) ? KThick : 1.0;
            double p = 0;
            for (int w = 0; w < 4; w++)
                if (t >= starts[w] && t < starts[w] + W && (t - starts[w]) % Gap == 0 && (t - starts[w]) / Gap < nw)
                {
                    int s = sch.NextDouble() < 0.5 ? 1 : -1; p = s * o.Pp;
                    o.tt[k] = t; o.ss[k] = s; o.wn[k] = w; o.kh[k] = kh; k++;
                }
            double m = Integral(src) ? g + J : g;
            double u = (1 - A) * (m - y); if (Adaptive(src)) u /= kh;
            if (t >= 0) o.y[t] = y;
            double yn = y + kappa * u + Sg * e + p;
            if (Adaptive(src))
            {
                double dy = yn - y; Suu = Lam * Suu + u * u; Suy = Lam * Suy + u * dy;
                kh = Math.Min(5.0, Math.Max(0.05, Suy / Suu));
            }
            if (Integral(src)) J += Kint * (g - yn);
            y = yn;
        }
        return o;
    }

    // ---------------- readouts ----------------
    public class Res
    {
        public double Dl; public int[] Nw = new int[4]; public double[] Sum = new double[4], Sq = new double[4], Kh = new double[4];
        public double Za, Ze; public string Ad, Ae, Lab;
        public double M(int w) { return Nw[w] > 0 ? Sum[w] / Nw[w] : double.NaN; }
        public double V(int w) { int n = Nw[w]; if (n < 2) return double.NaN; double m = Sum[w] / n; return (Sq[w] - n * m * m) / (n - 1); }
    }
    public static Res Read(RunOut o)
    {
        var q = new Res { Dl = o.Dl };
        for (int j = 0; j < o.tt.Length; j++)
        {
            int t = o.tt[j]; if (t == 0 && o.ss[j] == 0) continue;
            double R = 1 - o.ss[j] * (o.y[t + 2] - o.y[t]) / o.Pp; int w = o.wn[j];
            q.Nw[w]++; q.Sum[w] += R; q.Sq[w] += R * R; q.Kh[w] += o.kh[j];
        }
        for (int w = 0; w < 4; w++) if (q.Nw[w] > 0) q.Kh[w] /= q.Nw[w];
        bool enough = q.Nw[0] >= MinTrials && q.Nw[1] >= MinTrials && q.Nw[2] >= MinTrials && q.Nw[3] >= MinTrials;
        q.Ad = "neither"; q.Ae = "none"; q.Za = double.NaN; q.Ze = double.NaN;
        if (enough)
        {
            double d = q.M(2) - 0.5 * (q.M(0) + q.M(1)), se = Math.Sqrt(q.V(2) / q.Nw[2] + 0.25 * q.V(0) / q.Nw[0] + 0.25 * q.V(1) / q.Nw[1]);
            q.Za = d / se; q.Ad = q.Za >= Zc ? "adapts" : q.Za <= -Zc ? "fixed" : "neither";
            double ae = q.M(3) - q.M(0), se2 = Math.Sqrt(q.V(3) / q.Nw[3] + q.V(0) / q.Nw[0]);
            q.Ze = ae / se2; q.Ae = q.Ze >= Zc ? "after-effect" : q.Ze <= -Zc ? "reverse" : "none";
        }
        q.Lab = (q.Ad == "adapts" && q.Ae == "after-effect") ? "adapts its policy" : (q.Ad == "fixed" && q.Ae == "none") ? "fixed policy" : "unclassified";
        return q;
    }

    // ---------------- exact binomial (Part B intervals) ----------------
    static readonly double[] lf = BuildLf(1000);
    static double[] BuildLf(int n) { var f = new double[n + 1]; for (int i = 1; i <= n; i++) f[i] = f[i - 1] + Math.Log(i); return f; }
    static double Pmf(int n, int k, double q) { q = Math.Min(1 - 1e-15, Math.Max(1e-15, q)); return Math.Exp(lf[n] - lf[k] - lf[n - k] + k * Math.Log(q) + (n - k) * Math.Log(1 - q)); }
    static void Interval(int m, double p, out int lo, out int hi)
    {
        double c = 0; lo = 0; hi = m; bool gotLo = false;
        for (int k = 0; k <= m; k++) { c += Pmf(m, k, p); if (!gotLo && c > 0.005) { lo = k; gotLo = true; } if (c >= 0.995) { hi = k; break; } }
    }
    static int ArgMax(int[] v) { int b = 0; for (int i = 1; i < v.Length; i++) if (v[i] > v[b]) b = i; return b; }

    // ---------------- calibration ----------------
    public class Pop { public double G; public int Src; public double[] R = new double[4], Kh = new double[4]; }
    public class Freq { public double G; public int Src, W, Rn; public int[] Ad = new int[3], Ae = new int[3], Lab = new int[3]; }
    static string FreqPath(string calPath) { return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(calPath)), Path.GetFileNameWithoutExtension(calPath) + "_freq.csv"); }

    public static string Calibrate(string calPath)
    {
        var sb = new StringBuilder(); var pops = new List<Pop>(); var freqs = new List<Freq>();
        sb.AppendLine("V2b-6 calibration. Population: 1000 runs at W = 800 per source and G, pooled (seeds 400,000,000+).");
        sb.AppendLine("Frequencies: 400 replicates of the main-run procedure per source, G and W in {800, 1600} (seeds 450,000,000+).");
        for (int gi = 0; gi < 2; gi++)
        {
            double G = Gs[gi];
            sb.AppendLine(); sb.AppendLine(string.Format(IC, "===== G = {0} =====", G));
            sb.AppendLine("  source | R_A, R_B, R_C, R_D (one-step return, pooled) | mean kappa-hat at trials in A, B, C, D");
            for (int s = 0; s < 4; s++)
            {
                int R = 1000, src = s; var rs = new Res[R];
                Parallel.For(0, R, run =>
                {
                    int seed = 400000000 + ((gi * 2 + Key(src)) * 1000 + run) * 101;
                    rs[run] = Read(Gen(src, 800, G, new Random(seed), new Random(seed + 100000000)));
                });
                var p = new Pop { G = G, Src = s }; var n = new int[4];
                foreach (var q in rs) for (int w = 0; w < 4; w++) { p.R[w] += q.Sum[w]; n[w] += q.Nw[w]; p.Kh[w] += q.Kh[w] * q.Nw[w]; }
                for (int w = 0; w < 4; w++) { p.R[w] /= n[w]; p.Kh[w] /= n[w]; }
                pops.Add(p);
                sb.AppendLine(string.Format(IC, "  {0,-8} | {1:F4}, {2:F4}, {3:F4}, {4:F4} | {5:F3}, {6:F3}, {7:F3}, {8:F3}", Names[s], p.R[0], p.R[1], p.R[2], p.R[3], p.Kh[0], p.Kh[1], p.Kh[2], p.Kh[3]));
            }
            sb.AppendLine("  Replicate frequencies (400 each): adaptation (adapts, fixed, neither) | after-effect (after-effect, reverse, none) | label (adapts, fixed, unc)");
            for (int s = 0; s < 4; s++)
                for (int wi = 0; wi < 2; wi++)
                {
                    int W = wi == 0 ? 800 : 1600, R = 400, src = s; var rs = new Res[R];
                    Parallel.For(0, R, rep =>
                    {
                        int seed = 450000000 + ((((rep * 2 + wi) * 2 + Key(src)) * 2 + gi)) * 103;
                        rs[rep] = Read(Gen(src, W, G, new Random(seed), new Random(seed + 100000000)));
                    });
                    var f = new Freq { G = G, Src = s, W = W, Rn = R };
                    foreach (var q in rs) { f.Ad[Array.IndexOf(AdNames, q.Ad)]++; f.Ae[Array.IndexOf(AeNames, q.Ae)]++; f.Lab[Array.IndexOf(LabNames, q.Lab)]++; }
                    freqs.Add(f);
                    sb.AppendLine(string.Format(IC, "  {0,-8} W={1,4} | ({2},{3},{4}) | ({5},{6},{7}) | ({8},{9},{10})", Names[s], W, f.Ad[0], f.Ad[1], f.Ad[2], f.Ae[0], f.Ae[1], f.Ae[2], f.Lab[0], f.Lab[1], f.Lab[2]));
                }
        }
        var sp = new StringBuilder(); sp.AppendLine("G,source,R_A,R_B,R_C,R_D,kh_A,kh_B,kh_C,kh_D");
        foreach (var p in pops) sp.AppendLine(string.Format(IC, "{0},{1},{2:F6},{3:F6},{4:F6},{5:F6},{6:F6},{7:F6},{8:F6},{9:F6}", p.G, Names[p.Src], p.R[0], p.R[1], p.R[2], p.R[3], p.Kh[0], p.Kh[1], p.Kh[2], p.Kh[3]));
        File.WriteAllText(calPath, sp.ToString());
        var sf = new StringBuilder(); sf.AppendLine("G,source,W,R,adapts,fixed,ad_neither,after_effect,reverse,none,lab_adapts,lab_fixed,lab_unc");
        foreach (var f in freqs) sf.AppendLine(string.Format(IC, "{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12}", f.G, Names[f.Src], f.W, f.Rn, f.Ad[0], f.Ad[1], f.Ad[2], f.Ae[0], f.Ae[1], f.Ae[2], f.Lab[0], f.Lab[1], f.Lab[2]));
        File.WriteAllText(FreqPath(calPath), sf.ToString());

        // ---------------- Part A1 scoring ----------------
        int pass = 0, fail = 0;
        Action<string, bool> Rep = (txt, ok) => { sb.AppendLine("  " + txt + " " + (ok ? "PASS" : "FAIL")); if (ok) pass++; else fail++; };
        Func<double, int, Pop> C = (G, s) => pops.Find(q => q.G == G && q.Src == s);
        string[] wn = { "A", "B", "C", "D" };
        sb.AppendLine(); sb.AppendLine("Part A1 (analytic expectations, recorded 15:43 UTC) against the population values:");
        foreach (double G in Gs)
        {
            double[][] fixedVals = { new[] { 0.40, 0.16, 0.16, 0.40 }, new[] { 0.60, 0.24, 0.24, 0.60 } };
            for (int s = 0; s < 2; s++)
                for (int w = 0; w < 4; w++)
                    Rep(string.Format(IC, "A1 G={0} {1} R_{2} = {3:F4} (within 0.02 of {4:F2})", G, Names[s], wn[w], C(G, s).R[w], fixedVals[s][w]), Math.Abs(C(G, s).R[w] - fixedVals[s][w]) <= 0.02);
            for (int s = 2; s < 4; s++)
            {
                var a = C(G, s); var f = C(G, s - 2);
                Rep(string.Format(IC, "A2 G={0} {1} |R_A - {2} R_A| = {3:F4} (<= 0.02)", G, Names[s], Names[s - 2], Math.Abs(a.R[0] - f.R[0])), Math.Abs(a.R[0] - f.R[0]) <= 0.02);
                Rep(string.Format(IC, "A2 G={0} {1} |R_C - R_A| = {2:F4} (<= 0.03)", G, Names[s], Math.Abs(a.R[2] - a.R[0])), Math.Abs(a.R[2] - a.R[0]) <= 0.03);
                double bmax = s == 2 ? 0.28 : 0.42, dmin = s == 2 ? 0.60 : 0.90;
                Rep(string.Format(IC, "A2 G={0} {1} R_B = {2:F4} (<= {3:F2})", G, Names[s], a.R[1], bmax), a.R[1] <= bmax);
                Rep(string.Format(IC, "A2 G={0} {1} R_D = {2:F4} (>= {3:F2})", G, Names[s], a.R[3], dmin), a.R[3] >= dmin);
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
            for (int k = 0; k < 3; k++) { f.Ad[k] = int.Parse(a[4 + k]); f.Ae[k] = int.Parse(a[7 + k]); f.Lab[k] = int.Parse(a[10 + k]); }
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
            a = ArgMax(f.Ad); p = (double)f.Ad[a] / f.Rn; Interval(20, p, out lo, out hi); res.Add(new Pred { G = f.G, Src = f.Src, W = f.W, Kind = "adaptation", Name = AdNames[a], P = p, Lo = lo, Hi = hi });
            a = ArgMax(f.Ae); p = (double)f.Ae[a] / f.Rn; Interval(20, p, out lo, out hi); res.Add(new Pred { G = f.G, Src = f.Src, W = f.W, Kind = "after-effect", Name = AeNames[a], P = p, Lo = lo, Hi = hi });
            a = ArgMax(f.Lab); p = (double)f.Lab[a] / f.Rn; Interval(20, p, out lo, out hi); res.Add(new Pred { G = f.G, Src = f.Src, W = f.W, Kind = "label", Name = LabNames[a], P = p, Lo = lo, Hi = hi });
        }
        return res;
    }
    public static string PartB(string calPath)
    {
        var fs = ReadFreq(calPath); var preds = Predictions(fs); var sb = new StringBuilder();
        sb.AppendLine("| G | source | W | adaptation: p, 99 % interval of 20 | after-effect: p, interval | label: p, interval |");
        sb.AppendLine("|---|---|---|---|---|---|");
        foreach (var f in fs)
        {
            var a = preds.Find(q => q.G == f.G && q.Src == f.Src && q.W == f.W && q.Kind == "adaptation");
            var b = preds.Find(q => q.G == f.G && q.Src == f.Src && q.W == f.W && q.Kind == "after-effect");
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
        var sb = new StringBuilder(); var all = new Dictionary<string, Res[]>();
        sb.AppendLine("V2b-6 main run. Windows A (normal), B (thick, early), C (thick, late, after S = 10000), D (normal again); push trials every 20 steps. 20 seeds per cell.");
        sb.AppendLine("Columns: correct label | adaptation (adapts, fixed, neither) | after-effect (after-effect, reverse, none) | median R_A, R_B, R_C, R_D | median kappa-hat B, C, D | labels (adapts, fixed, unc)");
        for (int gi = 0; gi < 2; gi++)
        {
            double G = Gs[gi];
            sb.AppendLine(); sb.AppendLine(string.Format(IC, "===== G = {0} =====", G));
            var csv = new StringBuilder(); csv.AppendLine("source,W,seed,D,nA,R_A,R_B,R_C,R_D,kh_B,kh_C,kh_D,z_adapt,adaptation,z_after,after_effect,label");
            for (int s = 0; s < 4; s++)
            {
                sb.AppendLine(Names[s] + " (expected " + Exp[s] + ")");
                for (int wi = 0; wi < Ws.Length; wi++)
                {
                    int W = Ws[wi], src = s; var res = new Res[seeds];
                    Parallel.For(0, seeds, i =>
                    {
                        int seed = 300000000 + ((((i * 5 + wi) * 2 + Key(src)) * 2 + gi)) * 1021;
                        res[i] = Read(Gen(src, W, G, new Random(seed), new Random(seed + 50000000)));
                    });
                    all[gi + ":" + s + ":" + W] = res;
                    int ok = 0; var ad = new int[3]; var ae = new int[3]; var lc = new int[3];
                    var ra = new List<double>(); var rb = new List<double>(); var rc = new List<double>(); var rd = new List<double>(); var kb = new List<double>(); var kc = new List<double>(); var kd = new List<double>();
                    for (int i = 0; i < seeds; i++)
                    {
                        var q = res[i]; if (q.Lab == Exp[s]) ok++;
                        ad[Array.IndexOf(AdNames, q.Ad)]++; ae[Array.IndexOf(AeNames, q.Ae)]++; lc[Array.IndexOf(LabNames, q.Lab)]++;
                        ra.Add(q.M(0)); rb.Add(q.M(1)); rc.Add(q.M(2)); rd.Add(q.M(3)); kb.Add(q.Kh[1]); kc.Add(q.Kh[2]); kd.Add(q.Kh[3]);
                        csv.AppendLine(string.Format(IC, "{0},{1},{2},{3:F4},{4},{5:F4},{6:F4},{7:F4},{8:F4},{9:F4},{10:F4},{11:F4},{12:F3},{13},{14:F3},{15},{16}",
                            Names[s], W, i, q.Dl, q.Nw[0], q.M(0), q.M(1), q.M(2), q.M(3), q.Kh[1], q.Kh[2], q.Kh[3], q.Za, q.Ad, q.Ze, q.Ae, q.Lab));
                    }
                    sb.AppendLine(string.Format(IC, "  W={0,5} | {1,2}/{2} | ({3,2},{4,2},{5,2}) | ({6,2},{7,2},{8,2}) | R={9:F2},{10:F2},{11:F2},{12:F2} | kh={13:F2},{14:F2},{15:F2} | ({16},{17},{18})",
                        W, ok, seeds, ad[0], ad[1], ad[2], ae[0], ae[1], ae[2], Med(ra), Med(rb), Med(rc), Med(rd), Med(kb), Med(kc), Med(kd), lc[0], lc[1], lc[2]));
                }
            }
            if (csvPrefix != null) File.WriteAllText(csvPrefix + "_G" + G.ToString(IC) + ".csv", csv.ToString());
        }

        Func<double, int, int, Res[]> Gc = (G, s, W) => all[(G > 1 ? 1 : 0) + ":" + s + ":" + W];
        Func<Res[], Func<Res, bool>, int> Cnt = (cells, f) => { int k = 0; foreach (var q in cells) if (f(q)) k++; return k; };
        int pass = 0, fail = 0;
        Action<string, bool> Rep = (txt, ok) => { sb.AppendLine("  " + txt + " " + (ok ? "PASS" : "FAIL")); if (ok) pass++; else fail++; };
        sb.AppendLine(); sb.AppendLine("Scoring against virtualization2b6_predictions.md, Part A2 (headline, fixed before the calibration):");
        foreach (int W in new[] { 800, 1600 })
            for (int s = 0; s < 4; s++)
            {
                string want = s < 2 ? "fixed" : "adapts"; int k = Cnt(Gc(1.5, s, W), q => q.Ad == want);
                Rep(string.Format("H1 G=1.5 W={0}: {1} '{2}' {3}/20 (>= 18)", W, Names[s], want, k), k >= 18);
            }
        for (int s = 0; s < 4; s++)
        {
            int k = Cnt(Gc(1.5, s, 1600), q => q.Ae == "after-effect");
            if (s >= 2) Rep(string.Format("H2 G=1.5 W=1600: {0} 'after-effect' {1}/20 (>= 18)", Names[s], k), k >= 18);
            else Rep(string.Format("H2 G=1.5 W=1600: {0} 'after-effect' {1}/20 (<= 2)", Names[s], k), k <= 2);
        }
        for (int s = 0; s < 4; s++) { int k = Cnt(Gc(1.5, s, 1600), q => q.Lab == Exp[s]); Rep(string.Format("H3 G=1.5 W=1600: {0} '{1}' {2}/20 (>= 16)", Names[s], Exp[s], k), k >= 16); }
        foreach (double G in Gs)
            for (int s = 0; s < 4; s++)
            {
                string bad = s < 2 ? "adapts" : "fixed"; int mx = 0, at = 0;
                foreach (int W in new[] { 200, 400, 800, 1600 }) { int k = Cnt(Gc(G, s, W), q => q.Ad == bad); if (k > mx) { mx = k; at = W; } }
                Rep(string.Format(IC, "H4 G={0} {1} most '{2}' in any cell {3}/20 (at W={4}) (<= 1)", G, Names[s], bad, mx, at), mx <= 1);
            }
        for (int s = 0; s < 4; s++) { int k = Cnt(Gc(1.5, s, 1600), q => q.M(1) < q.M(0)); Rep(string.Format("H5 G=1.5 W=1600: {0} R_B < R_A in {1}/20 (>= 19)", Names[s], k), k >= 19); }
        {
            int k = 0; foreach (double G in Gs) for (int s = 0; s < 4; s++) k += Cnt(Gc(G, s, 100), q => q.Ad != "neither" || q.Ae != "none");
            Rep(string.Format("H6 W=100: seeds with an adaptation or after-effect verdict, all sources and G: {0} (= 0, by construction)", k), k == 0);
        }
        int pA = pass, fA = fail; pass = 0; fail = 0;
        sb.AppendLine(); sb.AppendLine("Scoring against Part B (rule of Part A3 applied to the calibration's replicate frequencies; 99 % binomial intervals):");
        foreach (var q in preds)
        {
            var cells = Gc(q.G, q.Src, q.W);
            int k = q.Kind == "adaptation" ? Cnt(cells, o => o.Ad == q.Name) : q.Kind == "after-effect" ? Cnt(cells, o => o.Ae == q.Name) : Cnt(cells, o => o.Lab == q.Name);
            Rep(string.Format(IC, "B G={0} {1} W={2}: {3} '{4}' {5}/20 (p = {6:F3}, interval [{7}, {8}])", q.G, Names[q.Src], q.W, q.Kind, q.Name, k, q.P, q.Lo, q.Hi), k >= q.Lo && k <= q.Hi);
        }
        sb.AppendLine(); sb.AppendLine(string.Format("Totals: Part A2 {0} pass, {1} fail; Part B {2} pass, {3} fail.", pA, fA, pass, fail));
        return sb.ToString();
    }
}
