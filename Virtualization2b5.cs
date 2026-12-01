// Virtualization2b5.cs - test V2b-5: who does the pulling (a sustained load, and where the regulator sits).
// Predictions: virtualization2b5_predictions.md (Part A recorded 2026-11-22 14:22 UTC, before this code).
// Standalone:
//   Add-Type -Path Virtualization2b5.cs
//   [Virtualization2b5]::Calibrate("virtualization2b5_calibration.csv")   # population values (Part A1 scoring) + 400-replicate frequencies
//   [Virtualization2b5]::PartB("virtualization2b5_calibration.csv")       # Part B intervals (rule fixed in Part A3)
//   [Virtualization2b5]::Run(20, "virtualization2b5_perseed", "virtualization2b5_calibration.csv")
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;

public static class Virtualization2b5
{
    public const int L = 10, Gap = 20, Blk = 40, LoadLen = 20, Burn = 200, MinBlocks = 10;
    public static readonly string[] Names = { "GOAL", "BOWL", "SELFREG", "HAND", "DOG" };
    public static readonly string[] LabNames = { "pulled/own", "pulled/outside", "self-regulating/own", "self-regulating/outside", "regulated from outside", "unclassified" };
    public static readonly string[] Exp = { "pulled/own", "pulled/outside", "self-regulating/own", "regulated from outside", "self-regulating/outside" };
    static readonly string[] LoadNames = { "cancels", "keeps", "neither" };
    static readonly string[] CarrNames = { "follows", "ignores", "neither" };
    static readonly int[] Ns = { 50, 100, 200, 400, 800, 1600 };
    static readonly double[] Gs = { 0.6, 1.5 };
    const double A = 0.6, Sg = 0.4, Stay = 0.97, Kint = 0.5;
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;

    static double Gauss(Random r)
    {
        double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }
    static int Sgn(double v) { return v >= 0 ? 1 : -1; }
    static double Med(List<double> v)
    {
        var w = new List<double>(); foreach (var a in v) if (!double.IsNaN(a)) w.Add(a);
        if (w.Count == 0) return double.NaN; w.Sort(); int n = w.Count; return n % 2 == 1 ? w[n / 2] : 0.5 * (w[n / 2 - 1] + w[n / 2]);
    }
    static int Key(int src) { return src <= 1 ? 0 : 1; }   // GOAL/BOWL share seeds; SELFREG/HAND/DOG share seeds
    static bool Integral(int src) { return src >= 2; }

    // ---------------- generator ----------------
    public class RunOut
    {
        public double[] y, c;
        public int[] tb, sb; public bool[] fz;                      // load blocks: onset, sign, frozen?
        public int[] tt, ss; public bool[] cl; public double[] c0;  // plain-clamp trials: onset, s, clamp?, natural c at onset
        public double Dl, Q; public int Nu;
    }

    public static RunOut Gen(int src, int N, double G, Random r, Random sch)
    {
        int T = 7 * N + 1;
        var o = new RunOut { y = new double[T], c = new double[T] };
        int nb = 2 * N / Blk; o.tb = new int[2 * nb]; o.sb = new int[2 * nb]; o.fz = new bool[2 * nb]; int kb = 0;
        int nc = 2 * N / Gap; o.tt = new int[nc]; o.ss = new int[nc]; o.cl = new bool[nc]; o.c0 = new double[nc]; int kc = 0;
        double v = r.NextDouble() < 0.5 ? -G : G;     // the reference: GOAL's and SELFREG's own g, BOWL's bowl, HAND's hidden r, DOG's owner
        double J = 0, x = v;
        int holdFrom = int.MinValue, holdTo = int.MinValue; double holdVal = 0;
        int loadFrom = int.MinValue, loadTo = int.MinValue; double load = 0;
        int firstSign = 1; bool firstClamp = false;
        bool refVisible = src == 1 || src == 4;        // the visible candidate is the reference itself (BOWL, DOG)
        for (int t = -Burn; t < T; t++)
        {
            double u = r.NextDouble();
            double e = Gauss(r);
            bool held = t >= holdFrom && t < holdTo;
            if (!(held && refVisible) && u >= Stay) v = -v;
            if (t == N)
            {
                var ay = new List<double>(N); var ac = new List<double>(N); double sxy = 0;
                for (int i = 0; i < N; i++) { ay.Add(Math.Abs(o.y[i])); ac.Add(Math.Abs(o.c[i])); sxy += o.c[i] * o.y[i]; }
                o.Dl = Med(ay); o.Q = Med(ac); o.Nu = Sgn(sxy);
            }
            double cnat = (src == 2 || src == 3) ? v + J : v;   // natural visible candidate
            // load blocks: phase 2 (free) [N, 3N), phase 3 (frozen) [3N, 5N)
            bool inP2 = t >= N && t < 3 * N, inP3 = t >= 3 * N && t < 5 * N;
            if ((inP2 || inP3) && (t - (inP2 ? N : 3 * N)) % Blk == 0)
            {
                int m = (t - (inP2 ? N : 3 * N)) / Blk;
                if (m < nb)
                {
                    int s;
                    if (m % 2 == 0) { firstSign = sch.NextDouble() < 0.5 ? 1 : -1; s = firstSign; } else s = -firstSign;
                    o.tb[kb] = t; o.sb[kb] = s; o.fz[kb] = inP3; kb++;
                    loadFrom = t; loadTo = t + LoadLen; load = s * o.Dl;
                    if (inP3) { holdFrom = t; holdTo = t + LoadLen; holdVal = cnat; held = true; if (refVisible) v = holdVal; }
                }
            }
            // plain clamps: phase 4 [5N, 7N)
            if (t >= 5 * N && (t - 5 * N) % Gap == 0 && kc < nc)
            {
                int s = Sgn(cnat); bool clamp;
                if (kc % 2 == 0) { firstClamp = sch.NextDouble() < 0.5; clamp = firstClamp; } else clamp = !firstClamp;
                o.tt[kc] = t; o.ss[kc] = s; o.cl[kc] = clamp; o.c0[kc] = cnat; kc++;
                if (clamp) { holdFrom = t; holdTo = t + L; holdVal = -s * o.Q; held = true; if (refVisible) v = holdVal; }
            }
            double target, cvis;
            switch (src)
            {
                case 0: target = v; cvis = held ? holdVal : v; break;                          // GOAL: sign of its own target
                case 1: target = v; cvis = v; break;                                           // BOWL: the bowl
                case 2: target = v + J; cvis = held ? holdVal : v + J; break;                  // SELFREG: visible aim, own integrator
                case 3: { double bowl = held ? holdVal : v + J; target = bowl; cvis = bowl; break; }   // HAND: bowl moved by a hidden regulator
                default: target = v + J; cvis = v; break;                                      // DOG: follows the owner with its own integrator
            }
            double d = (t >= loadFrom && t < loadTo) ? load : 0.0;
            if (t >= 0) { o.y[t] = x; o.c[t] = cvis; }
            x = target + A * (x - target) + Sg * e + d;
            if (Integral(src) && !(src == 3 && held)) J += Kint * (v - x);   // HAND's integrator is blocked while its bowl is held
        }
        return o;
    }

    // ---------------- exact tests ----------------
    static readonly double[] lf = BuildLf(100000);
    static double[] BuildLf(int n) { var f = new double[n + 1]; for (int i = 1; i <= n; i++) f[i] = f[i - 1] + Math.Log(i); return f; }
    static double LogC(int n, int k) { return lf[n] - lf[k] - lf[n - k]; }
    static double Pmf(int n, int k, double q) { q = Math.Min(1 - 1e-15, Math.Max(1e-15, q)); return Math.Exp(LogC(n, k) + k * Math.Log(q) + (n - k) * Math.Log(1 - q)); }
    public static double TailGE(int n, int k, double q) { if (k <= 0) return 1; if (k > n) return 0; double s = 0; for (int i = k; i <= n; i++) s += Pmf(n, i, q); return Math.Min(1, s); }
    public static double TailLE(int n, int k, double q) { if (k < 0) return 0; if (k >= n) return 1; double s = 0; for (int i = 0; i <= k; i++) s += Pmf(n, i, q); return Math.Min(1, s); }
    static double LogGamma(double z)
    {
        double[] g = { 676.5203681218851, -1259.1392167224028, 771.32342877765313, -176.61502916214059, 12.507343278686905, -0.13857109526572012, 9.9843695780195716e-6, 1.5056327351493116e-7 };
        if (z < 0.5) return Math.Log(Math.PI / Math.Sin(Math.PI * z)) - LogGamma(1 - z);
        z -= 1; double a = 0.99999999999980993; double t = z + 7.5;
        for (int i = 0; i < 8; i++) a += g[i] / (z + i + 1);
        return 0.5 * Math.Log(2 * Math.PI) + (z + 0.5) * Math.Log(t) - t + Math.Log(a);
    }
    static double BetaCf(double a, double b, double x)
    {
        double qab = a + b, qap = a + 1, qam = a - 1, c = 1, d = 1 - qab * x / qap; if (Math.Abs(d) < 1e-300) d = 1e-300; d = 1 / d; double h = d;
        for (int m = 1; m <= 300; m++)
        {
            int m2 = 2 * m; double aa = m * (b - m) * x / ((qam + m2) * (a + m2));
            d = 1 + aa * d; if (Math.Abs(d) < 1e-300) d = 1e-300; c = 1 + aa / c; if (Math.Abs(c) < 1e-300) c = 1e-300; d = 1 / d; h *= d * c;
            aa = -(a + m) * (qab + m) * x / ((a + m2) * (qap + m2));
            d = 1 + aa * d; if (Math.Abs(d) < 1e-300) d = 1e-300; c = 1 + aa / c; if (Math.Abs(c) < 1e-300) c = 1e-300; d = 1 / d; double del = d * c; h *= del;
            if (Math.Abs(del - 1) < 1e-14) break;
        }
        return h;
    }
    static double BetaI(double a, double b, double x)
    {
        if (x <= 0) return 0; if (x >= 1) return 1;
        double bt = Math.Exp(LogGamma(a + b) - LogGamma(a) - LogGamma(b) + a * Math.Log(x) + b * Math.Log(1 - x));
        return x < (a + 1) / (a + b + 2) ? bt * BetaCf(a, b, x) / a : 1 - bt * BetaCf(b, a, 1 - x) / b;
    }
    public static double TCdf(double t, double nu) { double p = 0.5 * BetaI(nu / 2, 0.5, nu / (nu + t * t)); return t > 0 ? 1 - p : p; }
    static string Bin3(int n, int k)
    {
        if (n == 0) return "neither";
        if (TailGE(n, k, 0.5) <= 0.02) return "follows";
        if (TailLE(n, k, 0.5) <= 0.02) return "ignores";
        return "neither";
    }
    // two one-sided t-tests of mean(Z) against 0 at 0.02
    static string LoadVerdict(List<double> z, out double tstat)
    {
        tstat = double.NaN; int n = z.Count; if (n < MinBlocks) return "neither";
        double m = 0; foreach (var a in z) m += a; m /= n; double s2 = 0; foreach (var a in z) s2 += (a - m) * (a - m); s2 /= (n - 1);
        if (s2 <= 0) return "neither";
        tstat = m / Math.Sqrt(s2 / n); double lo = TCdf(tstat, n - 1);
        if (lo <= 0.02) return "cancels"; if (1 - lo <= 0.02) return "keeps"; return "neither";
    }
    public static string Label(string free, string frozen, string plain)
    {
        if (free == "keeps" && frozen == "keeps") return plain == "ignores" ? "pulled/own" : plain == "follows" ? "pulled/outside" : "unclassified";
        if (free == "cancels" && frozen == "cancels") return plain == "ignores" ? "self-regulating/own" : plain == "follows" ? "self-regulating/outside" : "unclassified";
        if (free == "cancels" && frozen == "keeps" && plain == "follows") return "regulated from outside";
        return "unclassified";
    }

    // ---------------- readouts ----------------
    public class Res
    {
        public double Dl, Q; public int Nu;
        public int nF, nZ; public double SumEF, SumLF, SumEZ, SumLZ, SumGc, TF, TZ; public string Free, Frozen;
        public int nC, hC, nS, hS; public double SDyC, SDyS, SDcC, SDcS, Lam; public string Plain, Lab;
        public double KapF { get { return SumLF / SumEF; } }
        public double KapZ { get { return SumLZ / SumEZ; } }
        public double Gc { get { return nF > 0 ? SumGc / nF : double.NaN; } }
    }
    static double MeanRange(double[] a, int from, int to) { double s = 0; for (int i = from; i <= to; i++) s += a[i]; return s / (to - from + 1); }
    public static Res Read(RunOut o, int N)
    {
        var q = new Res { Dl = o.Dl, Q = o.Q, Nu = o.Nu };
        var zF = new List<double>(); var zZ = new List<double>();
        for (int j = 0; j < o.tb.Length; j++)
        {
            int t = o.tb[j], s = o.sb[j]; if (t == 0 && s == 0) continue;
            double pre = MeanRange(o.y, t - 5, t - 1);
            double E = s * (MeanRange(o.y, t + 1, t + 3) - pre) / o.Dl, Lt = s * (MeanRange(o.y, t + 11, t + 20) - pre) / o.Dl, Z = Lt - 0.5 * E;
            if (!o.fz[j])
            {
                q.nF++; q.SumEF += E; q.SumLF += Lt; zF.Add(Z);
                q.SumGc += s * (MeanRange(o.c, t + 11, t + 20) - MeanRange(o.c, t - 5, t - 1)) / o.Dl;
            }
            else { q.nZ++; q.SumEZ += E; q.SumLZ += Lt; zZ.Add(Z); }
        }
        q.Free = LoadVerdict(zF, out q.TF); q.Frozen = LoadVerdict(zZ, out q.TZ);
        for (int j = 0; j < o.tt.Length; j++)
        {
            int t = o.tt[j], s = o.ss[j];
            bool hit = Sgn(o.y[t + L]) == -o.Nu * s;
            double dy = -o.Nu * s * (o.y[t + L] - o.y[t]), dc = -s * (o.c[t + L - 1] - o.c0[j]);
            if (o.cl[j]) { q.nC++; if (hit) q.hC++; q.SDyC += dy; q.SDcC += dc; } else { q.nS++; if (hit) q.hS++; q.SDyS += dy; q.SDcS += dc; }
        }
        double den = (q.nC > 0 && q.nS > 0) ? q.SDcC / q.nC - q.SDcS / q.nS : 0;
        q.Lam = Math.Abs(den) > 1e-12 ? (q.SDyC / q.nC - q.SDyS / q.nS) / den : double.NaN;
        q.Plain = Bin3(q.nC, q.hC);
        q.Lab = Label(q.Free, q.Frozen, q.Plain);
        return q;
    }

    // ---------------- calibration ----------------
    public class Pop { public double G, EF, LF, EZ, LZ, Gc, Lam; public int Src; }
    public class Freq { public double G; public int Src, N, R; public int[] Fr = new int[3], Fz = new int[3], Pl = new int[3], Lab = new int[6]; }

    public static string Calibrate(string calPath)
    {
        var sb = new StringBuilder(); var pops = new List<Pop>(); var freqs = new List<Freq>();
        sb.AppendLine("V2b-5 calibration. Population: 8 runs x N = 50000 per source and G (seeds 1,000,000,000+).");
        sb.AppendLine("Frequencies: 400 replicates of the main-run procedure per source, G and N in {800, 1600} (seeds 1,100,000,000+).");
        for (int gi = 0; gi < 2; gi++)
        {
            double G = Gs[gi];
            sb.AppendLine();
            sb.AppendLine(string.Format(IC, "===== G = {0} =====", G));
            sb.AppendLine("  source | free: E, L, kappa | frozen: E, L, kappa | Gamma_c (free) | lambda (plain clamp) | D (mean)");
            for (int s = 0; s < 5; s++)
            {
                int R = 8, N = 50000, src = s; var rs = new Res[R];
                Parallel.For(0, R, run =>
                {
                    int seed = 1000000000 + ((gi * 2 + Key(src)) * 8 + run) * 1009;
                    rs[run] = Read(Gen(src, N, G, new Random(seed), new Random(seed + 50000000)), N);
                });
                double eF = 0, lF = 0, eZ = 0, lZ = 0, gc = 0, dyc = 0, dys = 0, dcc = 0, dcs = 0, dm = 0; int nF = 0, nZ = 0, nC = 0, nS = 0;
                foreach (var q in rs)
                {
                    eF += q.SumEF; lF += q.SumLF; eZ += q.SumEZ; lZ += q.SumLZ; gc += q.SumGc; nF += q.nF; nZ += q.nZ;
                    dyc += q.SDyC; dys += q.SDyS; dcc += q.SDcC; dcs += q.SDcS; nC += q.nC; nS += q.nS; dm += q.Dl / R;
                }
                var p = new Pop { G = G, Src = s, EF = eF / nF, LF = lF / nF, EZ = eZ / nZ, LZ = lZ / nZ, Gc = gc / nF, Lam = (dyc / nC - dys / nS) / (dcc / nC - dcs / nS) };
                pops.Add(p);
                sb.AppendLine(string.Format(IC, "  {0,-7} | {1:F4}, {2:F4}, {3:F3} | {4:F4}, {5:F4}, {6:F3} | {7:F4} | {8:F4} | {9:F3}",
                    Names[s], p.EF, p.LF, p.LF / p.EF, p.EZ, p.LZ, p.LZ / p.EZ, p.Gc, p.Lam, dm));
            }
            sb.AppendLine("  Replicate frequencies (400 each): free (cancels, keeps, neither) | frozen (cancels, keeps, neither) | plain (follows, ignores, neither) | labels (pulled/own, pulled/outside, selfreg/own, selfreg/outside, reg-outside, unc)");
            for (int s = 0; s < 5; s++)
                for (int ni = 0; ni < 2; ni++)
                {
                    int N = ni == 0 ? 800 : 1600, R = 400, src = s; var rs = new Res[R];
                    Parallel.For(0, R, rep =>
                    {
                        int seed = 1100000000 + ((((rep * 2 + ni) * 2 + Key(src)) * 2 + gi)) * 1009;
                        rs[rep] = Read(Gen(src, N, G, new Random(seed), new Random(seed + 200000000)), N);
                    });
                    var f = new Freq { G = G, Src = s, N = N, R = R };
                    foreach (var q in rs)
                    {
                        f.Fr[Array.IndexOf(LoadNames, q.Free)]++; f.Fz[Array.IndexOf(LoadNames, q.Frozen)]++;
                        f.Pl[Array.IndexOf(CarrNames, q.Plain)]++; f.Lab[Array.IndexOf(LabNames, q.Lab)]++;
                    }
                    freqs.Add(f);
                    sb.AppendLine(string.Format(IC, "  {0,-7} N={1,4} | ({2},{3},{4}) | ({5},{6},{7}) | ({8},{9},{10}) | ({11},{12},{13},{14},{15},{16})",
                        Names[s], N, f.Fr[0], f.Fr[1], f.Fr[2], f.Fz[0], f.Fz[1], f.Fz[2], f.Pl[0], f.Pl[1], f.Pl[2], f.Lab[0], f.Lab[1], f.Lab[2], f.Lab[3], f.Lab[4], f.Lab[5]));
                }
        }
        var sp = new StringBuilder(); sp.AppendLine("G,source,E_free,L_free,E_frozen,L_frozen,Gamma_c,lambda");
        foreach (var p in pops) sp.AppendLine(string.Format(IC, "{0},{1},{2:F6},{3:F6},{4:F6},{5:F6},{6:F6},{7:F6}", p.G, Names[p.Src], p.EF, p.LF, p.EZ, p.LZ, p.Gc, p.Lam));
        File.WriteAllText(calPath, sp.ToString());
        var sf = new StringBuilder(); sf.Append("G,source,N,R,free_cancels,free_keeps,free_neither,frozen_cancels,frozen_keeps,frozen_neither,follows,ignores,plain_neither");
        for (int k = 0; k < 6; k++) sf.Append(",L" + k); sf.AppendLine();
        foreach (var f in freqs)
        {
            sf.Append(string.Format(IC, "{0},{1},{2},{3}", f.G, Names[f.Src], f.N, f.R));
            foreach (var a in f.Fr) sf.Append("," + a); foreach (var a in f.Fz) sf.Append("," + a); foreach (var a in f.Pl) sf.Append("," + a); foreach (var a in f.Lab) sf.Append("," + a);
            sf.AppendLine();
        }
        File.WriteAllText(FreqPath(calPath), sf.ToString());

        // ---------------- Part A1 scoring ----------------
        int pass = 0, fail = 0;
        Action<string, bool> Rep = (txt, ok) => { sb.AppendLine("  " + txt + " " + (ok ? "PASS" : "FAIL")); if (ok) pass++; else fail++; };
        Func<double, int, Pop> C = (G, s) => pops.Find(q => q.G == G && q.Src == s);
        sb.AppendLine();
        sb.AppendLine("Part A1 (analytic expectations, recorded 14:22 UTC) against the population values:");
        foreach (double G in Gs)
        {
            Action<string, int, double, double> PType = (cond, s, e, l) =>
            {
                Rep(string.Format(IC, "A1 G={0} {1} {2}: E = {3:F4} (in [1.42, 1.62])", G, Names[s], cond, e), e >= 1.42 && e <= 1.62);
                Rep(string.Format(IC, "A1 G={0} {1} {2}: L = {3:F4} (in [2.35, 2.65])", G, Names[s], cond, l), l >= 2.35 && l <= 2.65);
            };
            Action<string, int, double, double> IType = (cond, s, e, l) =>
            {
                Rep(string.Format(IC, "A2 G={0} {1} {2}: E = {3:F4} (in [1.15, 1.35])", G, Names[s], cond, e), e >= 1.15 && e <= 1.35);
                Rep(string.Format(IC, "A2 G={0} {1} {2}: L = {3:F4} (in [-0.15, 0.15])", G, Names[s], cond, l), l >= -0.15 && l <= 0.15);
            };
            PType("free", 0, C(G, 0).EF, C(G, 0).LF); PType("frozen", 0, C(G, 0).EZ, C(G, 0).LZ);
            PType("free", 1, C(G, 1).EF, C(G, 1).LF); PType("frozen", 1, C(G, 1).EZ, C(G, 1).LZ);
            PType("frozen", 3, C(G, 3).EZ, C(G, 3).LZ);
            IType("free", 2, C(G, 2).EF, C(G, 2).LF); IType("frozen", 2, C(G, 2).EZ, C(G, 2).LZ);
            IType("free", 3, C(G, 3).EF, C(G, 3).LF);
            IType("free", 4, C(G, 4).EF, C(G, 4).LF); IType("frozen", 4, C(G, 4).EZ, C(G, 4).LZ);
            foreach (int s in new[] { 2, 3 }) Rep(string.Format(IC, "A3 G={0} {1} Gamma_c = {2:F4} (in [-2.65, -2.30])", G, Names[s], C(G, s).Gc), C(G, s).Gc >= -2.65 && C(G, s).Gc <= -2.30);
            foreach (int s in new[] { 0, 1, 4 }) Rep(string.Format(IC, "A3 G={0} {1} |Gamma_c| = {2:F4} (<= 0.10)", G, Names[s], Math.Abs(C(G, s).Gc)), Math.Abs(C(G, s).Gc) <= 0.10);
            foreach (int s in new[] { 0, 2 }) Rep(string.Format(IC, "A4 G={0} {1} lambda = {2:F4} (in [-0.05, 0.05])", G, Names[s], C(G, s).Lam), Math.Abs(C(G, s).Lam) <= 0.05);
            Rep(string.Format(IC, "A4 G={0} BOWL lambda = {1:F4} (in [0.98, 1.08])", G, C(G, 1).Lam), C(G, 1).Lam >= 0.98 && C(G, 1).Lam <= 1.08);
            foreach (int s in new[] { 3, 4 }) Rep(string.Format(IC, "A4 G={0} {1} lambda = {2:F4} (in [0.85, 1.25])", G, Names[s], C(G, s).Lam), C(G, s).Lam >= 0.85 && C(G, s).Lam <= 1.25);
        }
        sb.AppendLine(string.Format("Part A1 totals: {0} pass, {1} fail.", pass, fail));
        return sb.ToString();
    }
    static string FreqPath(string calPath) { return Path.Combine(Path.GetDirectoryName(Path.GetFullPath(calPath)), Path.GetFileNameWithoutExtension(calPath) + "_freq.csv"); }

    public static List<Freq> ReadFreq(string calPath)
    {
        var list = new List<Freq>(); var lines = File.ReadAllLines(FreqPath(calPath));
        for (int i = 1; i < lines.Length; i++)
        {
            if (lines[i].Trim().Length == 0) continue;
            var a = lines[i].Split(','); var f = new Freq { G = double.Parse(a[0], IC), Src = Array.IndexOf(Names, a[1]), N = int.Parse(a[2]), R = int.Parse(a[3]) };
            for (int k = 0; k < 3; k++) { f.Fr[k] = int.Parse(a[4 + k]); f.Fz[k] = int.Parse(a[7 + k]); f.Pl[k] = int.Parse(a[10 + k]); }
            for (int k = 0; k < 6; k++) f.Lab[k] = int.Parse(a[13 + k]);
            list.Add(f);
        }
        return list;
    }

    // ---------------- Part B ----------------
    public class Pred { public double G; public int Src, N; public string Kind, Name; public double P; public int Lo, Hi; }
    static void Interval(int m, double p, out int lo, out int hi)
    {
        double c = 0; lo = 0; hi = m; bool gotLo = false;
        for (int k = 0; k <= m; k++) { c += Pmf(m, k, p); if (!gotLo && c > 0.005) { lo = k; gotLo = true; } if (c >= 0.995) { hi = k; break; } }
    }
    static int ArgMax(int[] v) { int b = 0; for (int i = 1; i < v.Length; i++) if (v[i] > v[b]) b = i; return b; }
    public static List<Pred> Predictions(List<Freq> fs)
    {
        var res = new List<Pred>();
        foreach (var f in fs)
        {
            int lo, hi, a; double p;
            a = ArgMax(f.Fr); p = (double)f.Fr[a] / f.R; Interval(20, p, out lo, out hi); res.Add(new Pred { G = f.G, Src = f.Src, N = f.N, Kind = "free", Name = LoadNames[a], P = p, Lo = lo, Hi = hi });
            a = ArgMax(f.Fz); p = (double)f.Fz[a] / f.R; Interval(20, p, out lo, out hi); res.Add(new Pred { G = f.G, Src = f.Src, N = f.N, Kind = "frozen", Name = LoadNames[a], P = p, Lo = lo, Hi = hi });
            a = ArgMax(f.Lab); p = (double)f.Lab[a] / f.R; Interval(20, p, out lo, out hi); res.Add(new Pred { G = f.G, Src = f.Src, N = f.N, Kind = "label", Name = LabNames[a], P = p, Lo = lo, Hi = hi });
        }
        return res;
    }
    public static string PartB(string calPath)
    {
        var fs = ReadFreq(calPath); var preds = Predictions(fs); var sb = new StringBuilder();
        sb.AppendLine("| G | source | N | free load: p, 99 % interval of 20 | frozen load: p, interval | label: p, interval |");
        sb.AppendLine("|---|---|---|---|---|---|");
        foreach (var f in fs)
        {
            var a = preds.Find(q => q.G == f.G && q.Src == f.Src && q.N == f.N && q.Kind == "free");
            var b = preds.Find(q => q.G == f.G && q.Src == f.Src && q.N == f.N && q.Kind == "frozen");
            var l = preds.Find(q => q.G == f.G && q.Src == f.Src && q.N == f.N && q.Kind == "label");
            sb.AppendLine(string.Format(IC, "| {0} | {1} | {2} | \"{3}\" p = {4:F3}, [{5}, {6}] | \"{7}\" p = {8:F3}, [{9}, {10}] | \"{11}\" p = {12:F3}, [{13}, {14}] |",
                f.G, Names[f.Src], f.N, a.Name, a.P, a.Lo, a.Hi, b.Name, b.P, b.Lo, b.Hi, l.Name, l.P, l.Lo, l.Hi));
        }
        return sb.ToString();
    }

    // ---------------- main run ----------------
    public static string Run(int seeds, string csvPrefix, string calPath)
    {
        var preds = Predictions(ReadFreq(calPath));
        var sb = new StringBuilder(); var all = new Dictionary<string, Res[]>(); var mism = new int[5];
        sb.AppendLine("V2b-5 main run. Free loads [N, 3N), frozen loads [3N, 5N) (blocks of 40: load 20, free 20), plain clamps [5N, 7N). 20 seeds per cell.");
        sb.AppendLine("Columns: correct label | free (cancels, keeps, neither) | frozen (cancels, keeps, neither) | plain (follows, ignores, neither) | median kappa free, kappa frozen, Gamma_c, lambda | labels (p/own, p/out, sr/own, sr/out, reg-out, unc)");
        for (int gi = 0; gi < 2; gi++)
        {
            double G = Gs[gi];
            sb.AppendLine();
            sb.AppendLine(string.Format(IC, "===== G = {0} =====", G));
            var csv = new StringBuilder(); csv.AppendLine("source,N,seed,D,Q,nu,blocks_free,blocks_frozen,E_free,L_free,t_free,free,E_frozen,L_frozen,t_frozen,frozen,Gamma_c,nC,hitsC,nS,hitsS,lambda,plain,label");
            for (int s = 0; s < 5; s++)
            {
                sb.AppendLine(Names[s] + " (expected " + Exp[s] + ")");
                for (int ni = 0; ni < Ns.Length; ni++)
                {
                    int N = Ns[ni], src = s; var res = new Res[seeds]; var mm = new int[seeds];
                    Parallel.For(0, seeds, i =>
                    {
                        int seed = 800000000 + ((((i * 6 + ni) * 2 + Key(src)) * 2 + gi)) * 1019;
                        var o = Gen(src, N, G, new Random(seed), new Random(seed + 100000000));
                        res[i] = Read(o, N);
                        if (src == 1 || src == 3 || src == 4)
                        {
                            var p = Gen(src == 1 ? 0 : 2, N, G, new Random(seed), new Random(seed + 100000000));
                            for (int t = 0; t < 3 * N; t++) if (p.y[t] != o.y[t] || (src != 4 && p.c[t] != o.c[t])) { mm[i] = 1; break; }
                        }
                    });
                    all[gi + ":" + s + ":" + N] = res;
                    int ok = 0; var fr = new int[3]; var fz = new int[3]; var pl = new int[3]; var lc = new int[6];
                    var kf = new List<double>(); var kz = new List<double>(); var gcl = new List<double>(); var lm = new List<double>();
                    for (int i = 0; i < seeds; i++)
                    {
                        var q = res[i]; mism[s] += mm[i];
                        if (q.Lab == Exp[s]) ok++;
                        fr[Array.IndexOf(LoadNames, q.Free)]++; fz[Array.IndexOf(LoadNames, q.Frozen)]++; pl[Array.IndexOf(CarrNames, q.Plain)]++; lc[Array.IndexOf(LabNames, q.Lab)]++;
                        kf.Add(q.nF > 0 ? q.KapF : double.NaN); kz.Add(q.nZ > 0 ? q.KapZ : double.NaN); gcl.Add(q.Gc); lm.Add(q.Lam);
                        csv.AppendLine(string.Format(IC, "{0},{1},{2},{3:F4},{4:F4},{5},{6},{7},{8:F4},{9:F4},{10:F3},{11},{12:F4},{13:F4},{14:F3},{15},{16:F4},{17},{18},{19},{20},{21:F4},{22},{23}",
                            Names[s], N, i, q.Dl, q.Q, q.Nu, q.nF, q.nZ, q.nF > 0 ? q.SumEF / q.nF : double.NaN, q.nF > 0 ? q.SumLF / q.nF : double.NaN, q.TF, q.Free,
                            q.nZ > 0 ? q.SumEZ / q.nZ : double.NaN, q.nZ > 0 ? q.SumLZ / q.nZ : double.NaN, q.TZ, q.Frozen, q.Gc, q.nC, q.hC, q.nS, q.hS, q.Lam, q.Plain, q.Lab));
                    }
                    sb.AppendLine(string.Format(IC, "  N={0,5} | {1,2}/{2} | ({3,2},{4,2},{5,2}) | ({6,2},{7,2},{8,2}) | ({9,2},{10,2},{11,2}) | kF={12:F2} kZ={13:F2} Gc={14:F2} lam={15:F2} | ({16},{17},{18},{19},{20},{21})",
                        N, ok, seeds, fr[0], fr[1], fr[2], fz[0], fz[1], fz[2], pl[0], pl[1], pl[2], Med(kf), Med(kz), Med(gcl), Med(lm), lc[0], lc[1], lc[2], lc[3], lc[4], lc[5]));
                }
            }
            if (csvPrefix != null) File.WriteAllText(csvPrefix + "_G" + G.ToString(IC) + ".csv", csv.ToString());
        }

        // ---------------- scoring ----------------
        Func<double, int, int, Res[]> Gc = (G, s, N) => all[(G > 1 ? 1 : 0) + ":" + s + ":" + N];
        Func<Res[], Func<Res, bool>, int> Cnt = (cells, f) => { int k = 0; foreach (var q in cells) if (f(q)) k++; return k; };
        int pass = 0, fail = 0;
        Action<string, bool> Rep = (txt, ok) => { sb.AppendLine("  " + txt + " " + (ok ? "PASS" : "FAIL")); if (ok) pass++; else fail++; };
        sb.AppendLine();
        sb.AppendLine("Scoring against virtualization2b5_predictions.md, Part A2 (headline, fixed before the calibration):");
        foreach (int N in new[] { 800, 1600 })
            for (int s = 0; s < 5; s++)
            {
                string want = s <= 1 ? "keeps" : "cancels"; int k = Cnt(Gc(1.5, s, N), q => q.Free == want);
                Rep(string.Format("H1 G=1.5 N={0}: {1} free load '{2}' {3}/20 (>= 18)", N, Names[s], want, k), k >= 18);
            }
        Rep(string.Format("H2 BOWL = GOAL (y, c) over [0, 3N): mismatching seeds {0} of 240 (= 0, by construction)", mism[1]), mism[1] == 0);
        Rep(string.Format("H2 HAND = SELFREG (y, c) over [0, 3N): mismatching seeds {0} of 240 (= 0, by construction)", mism[3]), mism[3] == 0);
        Rep(string.Format("H2 DOG y = SELFREG y over [0, 3N): mismatching seeds {0} of 240 (= 0, by construction)", mism[4]), mism[4] == 0);
        for (int s = 0; s < 5; s++)
        {
            string want = (s <= 1 || s == 3) ? "keeps" : "cancels"; int k = Cnt(Gc(1.5, s, 1600), q => q.Frozen == want);
            Rep(string.Format("H3 G=1.5 N=1600: {0} frozen load '{1}' {2}/20 (>= 18)", Names[s], want, k), k >= 18);
        }
        for (int s = 0; s < 5; s++) { int k = Cnt(Gc(1.5, s, 1600), q => q.Lab == Exp[s]); Rep(string.Format("H4 G=1.5 N=1600: {0} '{1}' {2}/20 (>= 16)", Names[s], Exp[s], k), k >= 16); }
        foreach (double G in Gs)
        {
            Func<int, Func<Res, bool>, int[]> Worst = (s, f) => { int mx = 0, at = 0; foreach (int N in new[] { 200, 400, 800, 1600 }) { int k = Cnt(Gc(G, s, N), f); if (k > mx) { mx = k; at = N; } } return new[] { mx, at }; };
            foreach (int s in new[] { 0, 1 }) { var w = Worst(s, q => q.Free == "cancels" || q.Frozen == "cancels"); Rep(string.Format(IC, "H5 G={0} {1} most 'cancels' (free or frozen) in any cell {2}/20 (at N={3}) (<= 1)", G, Names[s], w[0], w[1]), w[0] <= 1); }
            { var w = Worst(3, q => q.Frozen == "cancels"); Rep(string.Format(IC, "H5 G={0} HAND most frozen 'cancels' in any cell {1}/20 (at N={2}) (<= 1)", G, w[0], w[1]), w[0] <= 1); }
            foreach (int s in new[] { 2, 3, 4 }) { var w = Worst(s, q => q.Free == "keeps"); Rep(string.Format(IC, "H5 G={0} {1} most free 'keeps' in any cell {2}/20 (at N={3}) (<= 1)", G, Names[s], w[0], w[1]), w[0] <= 1); }
        }
        {
            int a = Cnt(Gc(1.5, 2, 1600), q => q.Gc <= -1.5), b = Cnt(Gc(1.5, 3, 1600), q => q.Gc <= -1.5), d = Cnt(Gc(1.5, 4, 1600), q => Math.Abs(q.Gc) <= 0.5);
            Rep(string.Format("H6 G=1.5 N=1600: SELFREG candidate leans (Gamma_c <= -1.5) {0}/20 (>= 18)", a), a >= 18);
            Rep(string.Format("H6 G=1.5 N=1600: HAND candidate leans (Gamma_c <= -1.5) {0}/20 (>= 18)", b), b >= 18);
            Rep(string.Format("H6 G=1.5 N=1600: DOG candidate stays (|Gamma_c| <= 0.5) {0}/20 (>= 18)", d), d >= 18);
        }
        {
            int k = 0; foreach (double G in Gs) for (int s = 0; s < 5; s++) foreach (int N in new[] { 50, 100 }) k += Cnt(Gc(G, s, N), q => q.Free != "neither" || q.Frozen != "neither");
            Rep(string.Format("H7 N<=100: seeds with a load verdict, all sources and G: {0} (= 0, by construction)", k), k == 0);
        }
        int pA = pass, fA = fail; pass = 0; fail = 0;
        sb.AppendLine();
        sb.AppendLine("Scoring against Part B (rule of Part A3 applied to the calibration's replicate frequencies; 99 % binomial intervals):");
        foreach (var q in preds)
        {
            var cells = Gc(q.G, q.Src, q.N);
            int k = q.Kind == "free" ? Cnt(cells, o => o.Free == q.Name) : q.Kind == "frozen" ? Cnt(cells, o => o.Frozen == q.Name) : Cnt(cells, o => o.Lab == q.Name);
            Rep(string.Format(IC, "B G={0} {1} N={2}: {3} '{4}' {5}/20 (p = {6:F3}, interval [{7}, {8}])", q.G, Names[q.Src], q.N, q.Kind, q.Name, k, q.P, q.Lo, q.Hi), k >= q.Lo && k <= q.Hi);
        }
        sb.AppendLine();
        sb.AppendLine(string.Format("Totals: Part A2 {0} pass, {1} fail; Part B {2} pass, {3} fail.", pA, fA, pass, fail));
        return sb.ToString();
    }
}
