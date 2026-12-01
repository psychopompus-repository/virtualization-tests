// Virtualization2b4.cs - test V2b-4: whose attractor (an own goal vs an external carrier).
// Predictions: virtualization2b4_predictions.md (Part A recorded 2026-11-22 13:17 UTC, before this code).
// Standalone:
//   Add-Type -Path Virtualization2b4.cs
//   [Virtualization2b4]::Calibrate("virtualization2b4_calibration.csv")   # population values (Part A1 scoring) + 400-replicate frequencies
//   [Virtualization2b4]::PartB("virtualization2b4_calibration.csv")       # Part B intervals (rule fixed in Part A3)
//   [Virtualization2b4]::Run(20, "virtualization2b4_perseed", "virtualization2b4_calibration.csv")
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;

public static class Virtualization2b4
{
    public const int L = 10, Gap = 20, Burn = 200;
    public static readonly string[] Names = { "GOAL", "BOWL", "SHARED", "DWB" };
    public static readonly string[] Exp = { "own", "external", "external", "landscape" };
    static readonly int[] Ns = { 50, 100, 200, 400, 800, 1600 };
    static readonly double[] Gs = { 0.6, 1.5 };
    static readonly double[] SigB = { 0.375201, 0.727885 };   // DWB noise from V2b-3 calibration v2, by G index
    const double A = 0.6, Sg = 0.4, Stay = 0.97;
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;
    static readonly string[] CarrNames = { "follows", "ignores", "neither" };
    static readonly string[] LabNames = { "own", "external", "landscape", "unclassified" };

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
    static int Key(int src) { return src == 1 ? 0 : src; }   // GOAL and BOWL share seeds by design

    // ---------------- generator ----------------
    // Phases: observation [0,N); crossing pushes on y every L steps in [N,2N); carrier trials every Gap steps in [2N,4N),
    // in pairs (one clamp, one sham, order from the separate schedule generator 'sch').
    public class RunOut
    {
        public double[] y, c, pu;          // position, visible candidate carrier (clamp value while held), push on y
        public int[] pt, ps;               // crossing trials: time, side before the push
        public int[] tt, ss; public bool[] cl; public double[] c0;   // carrier trials: onset, s = sgn(c_t), clamp?, natural c at onset
        public double P, Q; public int Nu;
    }

    public static RunOut Gen(int src, int N, double G, double sigB, Random r, Random sch)
    {
        int T = 4 * N + 1;
        var o = new RunOut { y = new double[T], c = new double[T], pu = new double[T] };
        int nx = N / L, kx = 0; o.pt = new int[nx]; o.ps = new int[nx];
        int nc = 2 * N / Gap, kc = 0; o.tt = new int[nc]; o.ss = new int[nc]; o.cl = new bool[nc]; o.c0 = new double[nc];
        // v: the primary switching variable (GOAL's goal g; BOWL's and SHARED's external c). w: SHARED's own goal.
        double v = r.NextDouble() < 0.5 ? -G : G;
        double w = src == 2 ? (r.NextDouble() < 0.5 ? -G : G) : 0.0;
        double x = src == 2 ? 0.5 * (v + w) : v;
        int holdFrom = int.MinValue, holdTo = int.MinValue; double holdVal = 0; bool firstClamp = false;
        double sig = src == 3 ? sigB : Sg;
        for (int t = -Burn; t < T; t++)
        {
            double u = r.NextDouble();
            double u2 = src == 2 ? r.NextDouble() : 1.0;
            double e = Gauss(r);
            bool held = t >= holdFrom && t < holdTo;
            bool external = src == 1 || src == 2;                 // the clamp moves the carrier itself
            if (!(held && external) && u >= Stay) v = -v;           // GOAL's goal switches regardless of the clamp
            if (src == 2 && u2 >= Stay) w = -w;
            if (t == N)
            {
                var ay = new List<double>(N); var ac = new List<double>(N); double sxy = 0;
                for (int i = 0; i < N; i++) { ay.Add(Math.Abs(o.y[i])); ac.Add(Math.Abs(o.c[i])); sxy += o.c[i] * o.y[i]; }
                o.P = 2.0 * Med(ay); o.Q = Med(ac); o.Nu = Sgn(sxy);
            }
            if (t >= 2 * N && (t - 2 * N) % Gap == 0 && kc < nc)
            {
                double cnat = src == 3 ? G * Sgn(x) : v;          // natural candidate at onset
                int s = Sgn(cnat);
                bool clamp;
                if (kc % 2 == 0) { firstClamp = sch.NextDouble() < 0.5; clamp = firstClamp; } else clamp = !firstClamp;
                o.tt[kc] = t; o.ss[kc] = s; o.cl[kc] = clamp; o.c0[kc] = cnat; kc++;
                if (clamp)
                {
                    holdFrom = t; holdTo = t + L; holdVal = -s * o.Q; held = true;
                    if (external) v = holdVal;                       // the bowl is moved and held
                }
            }
            double target, cvis;
            switch (src)
            {
                case 0: target = v; cvis = held ? holdVal : v; break;                       // GOAL: visible sign of the own goal
                case 1: target = v; cvis = v; break;                                        // BOWL: the bowl is the target
                case 2: target = 0.5 * (v + w); cvis = v; break;                            // SHARED: half own, half external
                default: target = G * Sgn(x); cvis = held ? holdVal : target; break;        // DWB: side read off the position
            }
            double push = 0;
            if (t >= N && t < 2 * N && (t - N) % L == 0 && kx < nx) { int sy = Sgn(x); push = -sy * o.P; o.pt[kx] = t; o.ps[kx] = sy; kx++; }
            if (t >= 0) { o.y[t] = x; o.c[t] = cvis; o.pu[t] = push; }
            x = target + A * (x - target) + sig * e + push;
        }
        return o;
    }

    // ---------------- exact tests ----------------
    static readonly double[] lf = BuildLf(200000);
    static double[] BuildLf(int n) { var f = new double[n + 1]; for (int i = 1; i <= n; i++) f[i] = f[i - 1] + Math.Log(i); return f; }
    static double LogC(int n, int k) { return lf[n] - lf[k] - lf[n - k]; }
    static double Pmf(int n, int k, double q)
    {
        q = Math.Min(1 - 1e-15, Math.Max(1e-15, q));
        return Math.Exp(LogC(n, k) + k * Math.Log(q) + (n - k) * Math.Log(1 - q));
    }
    public static double TailGE(int n, int k, double q) { if (k <= 0) return 1; if (k > n) return 0; double s = 0; for (int i = k; i <= n; i++) s += Pmf(n, i, q); return Math.Min(1, s); }
    public static double TailLE(int n, int k, double q) { if (k < 0) return 0; if (k >= n) return 1; double s = 0; for (int i = 0; i <= k; i++) s += Pmf(n, i, q); return Math.Min(1, s); }
    // one-sided Fisher exact: P(X >= hC), X hypergeometric (draw nC from nC + nS with hC + hS successes)
    public static double FisherGE(int nC, int hC, int nS, int hS)
    {
        int K = hC + hS, Nt = nC + nS; double den = LogC(Nt, nC), s = 0;
        for (int k = hC; k <= Math.Min(K, nC); k++) { if (K - k > nS) continue; s += Math.Exp(LogC(K, k) + LogC(Nt - K, nC - k) - den); }
        return Math.Min(1, s);
    }
    static string Bin3(int n, int k, string up, string down)
    {
        if (n == 0) return "neither";
        if (TailGE(n, k, 0.5) <= 0.02) return up;
        if (TailLE(n, k, 0.5) <= 0.02) return down;
        return "neither";
    }
    public static string Label(string cross, string carr)
    {
        if (cross == "returns" && carr == "follows") return "external";
        if (cross == "returns" && carr == "ignores") return "own";
        if (cross == "stays" && carr == "ignores") return "landscape";
        return "unclassified";
    }

    // ---------------- readouts ----------------
    public class Res
    {
        public double Rho0, Rho, PhiC, PhiS, PsiS, Lam, Fp, P, Q;
        public int n, rev, nC, hC, nS, hS, sw, Nu;
        public double SDyC, SDyS, SDcC, SDcS;
        public string Cross, Carr, Lab; public bool Eff;
    }
    public static Res Read(RunOut o, int N)
    {
        var q = new Res { P = o.P, Q = o.Q, Nu = o.Nu };
        int c0 = 0, n0 = 0;
        for (int t = 0; t + L < N; t++) { n0++; if (Sgn(o.y[t]) == Sgn(o.y[t + L])) c0++; }
        q.Rho0 = n0 > 0 ? (double)c0 / n0 : double.NaN;
        for (int j = 0; j < o.pt.Length; j++)
        {
            int t = o.pt[j], s = o.ps[j];
            if (Sgn(o.y[t] + o.pu[t]) == s) continue;               // push did not nominally cross b = 0
            q.n++; if (Sgn(o.y[t + L]) == s) q.rev++;
        }
        q.Rho = q.n > 0 ? (double)q.rev / q.n : double.NaN;
        q.Cross = Bin3(q.n, q.rev, "returns", "stays");
        for (int j = 0; j < o.tt.Length; j++)
        {
            int t = o.tt[j], s = o.ss[j];
            bool hit = Sgn(o.y[t + L]) == -o.Nu * s;
            double dy = -o.Nu * s * (o.y[t + L] - o.y[t]), dc = -s * (o.c[t + L - 1] - o.c0[j]);
            if (o.cl[j]) { q.nC++; if (hit) q.hC++; q.SDyC += dy; q.SDcC += dc; }
            else { q.nS++; if (hit) q.hS++; q.SDyS += dy; q.SDcS += dc; if (Sgn(o.c[t + L - 1]) == -s) q.sw++; }
        }
        q.PhiC = q.nC > 0 ? (double)q.hC / q.nC : double.NaN;
        q.PhiS = q.nS > 0 ? (double)q.hS / q.nS : double.NaN;
        q.PsiS = q.nS > 0 ? (double)q.sw / q.nS : double.NaN;
        double den = (q.nC > 0 && q.nS > 0) ? q.SDcC / q.nC - q.SDcS / q.nS : 0;
        q.Lam = Math.Abs(den) > 1e-12 ? (q.SDyC / q.nC - q.SDyS / q.nS) / den : double.NaN;
        q.Carr = Bin3(q.nC, q.hC, "follows", "ignores");
        q.Fp = (q.nC > 0 && q.nS > 0) ? FisherGE(q.nC, q.hC, q.nS, q.hS) : 1.0;
        q.Eff = q.Fp <= 0.02;
        q.Lab = Label(q.Cross, q.Carr);
        return q;
    }

    // ---------------- calibration (seeds disjoint from the main run) ----------------
    public class Pop { public double G, Rho0, Rho, Yield, PhiC, PhiS, PsiS, Lam; public int Src; }
    public class Freq { public double G; public int Src, N, R; public int[] Carr = new int[3], Lab = new int[4], Cross = new int[3], LamCls = new int[3]; public int Eff; }

    static int Cls(double lam) { return double.IsNaN(lam) ? -1 : lam >= 0.75 ? 0 : lam > 0.25 ? 1 : 2; }   // 0: >= 0.75, 1: (0.25, 0.75), 2: <= 0.25

    public static string Calibrate(string calPath)
    {
        var sb = new StringBuilder(); var pops = new List<Pop>(); var freqs = new List<Freq>();
        sb.AppendLine("V2b-4 calibration. Population: 8 runs x N = 50000 per source and G (seeds 1,600,000,000+).");
        sb.AppendLine("Frequencies: 400 replicates of the main-run procedure per source, G and N in {800, 1600} (seeds 1,700,000,000+).");
        for (int gi = 0; gi < 2; gi++)
        {
            double G = Gs[gi];
            sb.AppendLine();
            sb.AppendLine(string.Format(IC, "===== G = {0} (DWB sigma = {1}) =====", G, SigB[gi]));
            sb.AppendLine("  source | rho0 | rho (crossing) | yield | phi_c | phi_s | psi_s | lambda | lambda run range");
            for (int s = 0; s < 4; s++)
            {
                int R = 8, N = 50000, src = s; var rs = new Res[R];
                Parallel.For(0, R, run =>
                {
                    int seed = 1600000000 + ((gi * 4 + Key(src)) * 8 + run) * 1009;
                    var o = Gen(src, N, G, SigB[gi], new Random(seed), new Random(seed + 250000000));
                    rs[run] = Read(o, N);
                });
                int n = 0, rev = 0, nC = 0, hC = 0, nS = 0, hS = 0, sw = 0, tr = 0; double r0 = 0, dyc = 0, dys = 0, dcc = 0, dcs = 0, lmin = double.MaxValue, lmax = double.MinValue;
                foreach (var q in rs)
                {
                    n += q.n; rev += q.rev; nC += q.nC; hC += q.hC; nS += q.nS; hS += q.hS; sw += q.sw; r0 += q.Rho0 / R; tr += N / L;
                    dyc += q.SDyC; dys += q.SDyS; dcc += q.SDcC; dcs += q.SDcS; lmin = Math.Min(lmin, q.Lam); lmax = Math.Max(lmax, q.Lam);
                }
                var pp = new Pop
                {
                    G = G, Src = s, Rho0 = r0, Rho = (double)rev / n, Yield = (double)n / tr, PhiC = (double)hC / nC, PhiS = (double)hS / nS, PsiS = (double)sw / nS,
                    Lam = (dyc / nC - dys / nS) / (dcc / nC - dcs / nS)
                };
                pops.Add(pp);
                sb.AppendLine(string.Format(IC, "  {0,-6} | {1:F4} | {2:F4} | {3:F3} | {4:F4} | {5:F4} | {6:F4} | {7:F4} | [{8:F3}, {9:F3}]",
                    Names[s], pp.Rho0, pp.Rho, pp.Yield, pp.PhiC, pp.PhiS, pp.PsiS, pp.Lam, lmin, lmax));
            }
            sb.AppendLine("  Replicate frequencies (400 each): carrier (follows, ignores, neither) | label (own, external, landscape, unc) | crossing (returns, stays, neither) | effect | lambda class (>=0.75, mid, <=0.25)");
            for (int s = 0; s < 4; s++)
                for (int ni = 0; ni < 2; ni++)
                {
                    int N = ni == 0 ? 800 : 1600, R = 400, src = s; var rs = new Res[R];
                    Parallel.For(0, R, rep =>
                    {
                        int seed = 1700000000 + ((((rep * 2 + ni) * 4 + Key(src)) * 2 + gi)) * 1009;
                        var o = Gen(src, N, G, SigB[gi], new Random(seed), new Random(seed + 300000000));
                        rs[rep] = Read(o, N);
                    });
                    var f = new Freq { G = G, Src = s, N = N, R = R };
                    foreach (var q in rs)
                    {
                        f.Carr[Array.IndexOf(CarrNames, q.Carr)]++; f.Lab[Array.IndexOf(LabNames, q.Lab)]++;
                        f.Cross[q.Cross == "returns" ? 0 : q.Cross == "stays" ? 1 : 2]++; if (q.Eff) f.Eff++;
                        int k = Cls(q.Lam); if (k >= 0) f.LamCls[k]++;
                    }
                    freqs.Add(f);
                    sb.AppendLine(string.Format(IC, "  {0,-6} N={1,4} | ({2},{3},{4}) | ({5},{6},{7},{8}) | ({9},{10},{11}) | {12} | ({13},{14},{15})",
                        Names[s], N, f.Carr[0], f.Carr[1], f.Carr[2], f.Lab[0], f.Lab[1], f.Lab[2], f.Lab[3], f.Cross[0], f.Cross[1], f.Cross[2], f.Eff, f.LamCls[0], f.LamCls[1], f.LamCls[2]));
                }
        }
        var sp = new StringBuilder(); sp.AppendLine("G,source,rho0,rho,yield,phi_c,phi_s,psi_s,lambda");
        foreach (var q in pops) sp.AppendLine(string.Format(IC, "{0},{1},{2:F6},{3:F6},{4:F6},{5:F6},{6:F6},{7:F6},{8:F6}", q.G, Names[q.Src], q.Rho0, q.Rho, q.Yield, q.PhiC, q.PhiS, q.PsiS, q.Lam));
        File.WriteAllText(calPath, sp.ToString());
        var sf = new StringBuilder(); sf.AppendLine("G,source,N,R,follows,ignores,neither,own,external,landscape,unclassified,returns,stays,cross_neither,effect,lam_hi,lam_mid,lam_lo");
        foreach (var f in freqs) sf.AppendLine(string.Format(IC, "{0},{1},{2},{3},{4},{5},{6},{7},{8},{9},{10},{11},{12},{13},{14},{15},{16},{17}", f.G, Names[f.Src], f.N, f.R,
            f.Carr[0], f.Carr[1], f.Carr[2], f.Lab[0], f.Lab[1], f.Lab[2], f.Lab[3], f.Cross[0], f.Cross[1], f.Cross[2], f.Eff, f.LamCls[0], f.LamCls[1], f.LamCls[2]));
        File.WriteAllText(FreqPath(calPath), sf.ToString());

        // ---------------- Part A1 scoring ----------------
        int pass = 0, fail = 0;
        Action<string, bool> Rep = (txt, ok) => { sb.AppendLine("  " + txt + " " + (ok ? "PASS" : "FAIL")); if (ok) pass++; else fail++; };
        Func<double, int, Pop> C = (G, s) => pops.Find(q => q.G == G && q.Src == s);
        sb.AppendLine();
        sb.AppendLine("Part A1 (analytic expectations, recorded 13:17 UTC) against the population values:");
        foreach (double G in Gs)
        {
            bool hi = G > 1;
            for (int s = 0; s < 3; s++) Rep(string.Format(IC, "A1 G={0} {1} psi_s = {2:F4} (in [0.20, 0.23])", G, Names[s], C(G, s).PsiS), C(G, s).PsiS >= 0.20 && C(G, s).PsiS <= 0.23);
            var g0 = C(G, 0);
            Rep(string.Format(IC, "A2 G={0} GOAL |phi_c - phi_s| = {1:F4} (<= 0.02)", G, Math.Abs(g0.PhiC - g0.PhiS)), Math.Abs(g0.PhiC - g0.PhiS) <= 0.02);
            Rep(string.Format(IC, "A2 G={0} GOAL phi_s = {1:F4} (in {2})", G, g0.PhiS, hi ? "[0.17, 0.23]" : "[0.22, 0.31]"), hi ? g0.PhiS >= 0.17 && g0.PhiS <= 0.23 : g0.PhiS >= 0.22 && g0.PhiS <= 0.31);
            Rep(string.Format(IC, "A2 G={0} GOAL lambda = {1:F4} (in [-0.03, 0.03])", G, g0.Lam), Math.Abs(g0.Lam) <= 0.03);
            var b = C(G, 1);
            Rep(string.Format(IC, "A3 G={0} BOWL phi_c = {1:F4} ({2})", G, b.PhiC, hi ? ">= 0.995" : "in [0.85, 0.91]"), hi ? b.PhiC >= 0.995 : b.PhiC >= 0.85 && b.PhiC <= 0.91);
            Rep(string.Format(IC, "A3 G={0} BOWL |phi_s - GOAL phi_s| = {1:F4} (<= 0.02)", G, Math.Abs(b.PhiS - g0.PhiS)), Math.Abs(b.PhiS - g0.PhiS) <= 0.02);
            Rep(string.Format(IC, "A3 G={0} BOWL lambda = {1:F4} (in [0.98, 1.08])", G, b.Lam), b.Lam >= 0.98 && b.Lam <= 1.08);
            var h = C(G, 2);
            Rep(string.Format(IC, "A4 G={0} SHARED phi_c = {1:F4} (in {2})", G, h.PhiC, hi ? "[0.68, 0.78]" : "[0.62, 0.72]"), hi ? h.PhiC >= 0.68 && h.PhiC <= 0.78 : h.PhiC >= 0.62 && h.PhiC <= 0.72);
            Rep(string.Format(IC, "A4 G={0} SHARED phi_s = {1:F4} (in {2})", G, h.PhiS, hi ? "[0.31, 0.40]" : "[0.35, 0.44]"), hi ? h.PhiS >= 0.31 && h.PhiS <= 0.40 : h.PhiS >= 0.35 && h.PhiS <= 0.44);
            Rep(string.Format(IC, "A4 G={0} SHARED lambda = {1:F4} (in [0.47, 0.56])", G, h.Lam), h.Lam >= 0.47 && h.Lam <= 0.56);
            var d = C(G, 3);
            Rep(string.Format(IC, "A5 G={0} DWB |phi_c - phi_s| = {1:F4} (<= 0.02)", G, Math.Abs(d.PhiC - d.PhiS)), Math.Abs(d.PhiC - d.PhiS) <= 0.02);
            Rep(string.Format(IC, "A5 G={0} DWB phi_s = {1:F4} (in {2})", G, d.PhiS, hi ? "[0.19, 0.26]" : "[0.30, 0.38]"), hi ? d.PhiS >= 0.19 && d.PhiS <= 0.26 : d.PhiS >= 0.30 && d.PhiS <= 0.38);
            Rep(string.Format(IC, "A5 G={0} DWB lambda = {1:F4} (in [-0.03, 0.03])", G, d.Lam), Math.Abs(d.Lam) <= 0.03);
            Rep(string.Format(IC, "A5 G={0} DWB |rho0 - GOAL rho0| = {1:F4} (<= 0.02)", G, Math.Abs(d.Rho0 - g0.Rho0)), Math.Abs(d.Rho0 - g0.Rho0) <= 0.02);
            Rep(string.Format(IC, "A6 G={0} GOAL |rho - rho0| = {1:F4} (<= 0.03)", G, Math.Abs(g0.Rho - g0.Rho0)), Math.Abs(g0.Rho - g0.Rho0) <= 0.03);
            Rep(string.Format(IC, "A6 G={0} DWB |rho - (1 - rho0)| = {1:F4} (<= 0.03)", G, Math.Abs(d.Rho - (1 - d.Rho0))), Math.Abs(d.Rho - (1 - d.Rho0)) <= 0.03);
            if (hi) Rep(string.Format(IC, "A6 G={0} SHARED rho = {1:F4} (in [0.55, 0.70])", G, h.Rho), h.Rho >= 0.55 && h.Rho <= 0.70);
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
            for (int k = 0; k < 3; k++) f.Carr[k] = int.Parse(a[4 + k]);
            for (int k = 0; k < 4; k++) f.Lab[k] = int.Parse(a[7 + k]);
            for (int k = 0; k < 3; k++) f.Cross[k] = int.Parse(a[11 + k]);
            f.Eff = int.Parse(a[14]);
            for (int k = 0; k < 3; k++) f.LamCls[k] = int.Parse(a[15 + k]);
            list.Add(f);
        }
        return list;
    }

    // ---------------- Part B: the rule of Part A3, applied mechanically ----------------
    public class Pred { public double G; public int Src, N; public string Kind, Name; public double P; public int Lo, Hi; }
    static void Interval(int m, double p, out int lo, out int hi)
    {
        double c = 0; lo = 0; hi = m; bool gotLo = false;
        for (int k = 0; k <= m; k++)
        {
            c += Pmf(m, k, p);
            if (!gotLo && c > 0.005) { lo = k; gotLo = true; }
            if (c >= 0.995) { hi = k; break; }
        }
    }
    static int ArgMax(int[] v) { int b = 0; for (int i = 1; i < v.Length; i++) if (v[i] > v[b]) b = i; return b; }
    public static List<Pred> Predictions(List<Freq> fs)
    {
        var res = new List<Pred>();
        foreach (var f in fs)
        {
            int lo, hi; int a = ArgMax(f.Carr); double p = (double)f.Carr[a] / f.R; Interval(20, p, out lo, out hi);
            res.Add(new Pred { G = f.G, Src = f.Src, N = f.N, Kind = "carrier", Name = CarrNames[a], P = p, Lo = lo, Hi = hi });
            a = ArgMax(f.Lab); p = (double)f.Lab[a] / f.R; Interval(20, p, out lo, out hi);
            res.Add(new Pred { G = f.G, Src = f.Src, N = f.N, Kind = "label", Name = LabNames[a], P = p, Lo = lo, Hi = hi });
            p = (double)f.Eff / f.R; Interval(20, p, out lo, out hi);
            res.Add(new Pred { G = f.G, Src = f.Src, N = f.N, Kind = "effect", Name = "effect", P = p, Lo = lo, Hi = hi });
        }
        return res;
    }
    public static string PartB(string calPath)
    {
        var fs = ReadFreq(calPath); var preds = Predictions(fs); var sb = new StringBuilder();
        sb.AppendLine("| G | source | N | carrier verdict: p, 99 % interval of 20 | label: p, interval | causal effect: p, interval |");
        sb.AppendLine("|---|---|---|---|---|---|");
        foreach (var f in fs)
        {
            var v = preds.Find(q => q.G == f.G && q.Src == f.Src && q.N == f.N && q.Kind == "carrier");
            var l = preds.Find(q => q.G == f.G && q.Src == f.Src && q.N == f.N && q.Kind == "label");
            var e = preds.Find(q => q.G == f.G && q.Src == f.Src && q.N == f.N && q.Kind == "effect");
            sb.AppendLine(string.Format(IC, "| {0} | {1} | {2} | \"{3}\" p = {4:F3}, [{5}, {6}] | \"{7}\" p = {8:F3}, [{9}, {10}] | p = {11:F3}, [{12}, {13}] |",
                f.G, Names[f.Src], f.N, v.Name, v.P, v.Lo, v.Hi, l.Name, l.P, l.Lo, l.Hi, e.P, e.Lo, e.Hi));
        }
        return sb.ToString();
    }

    // ---------------- main run ----------------
    public static string Run(int seeds, string csvPrefix, string calPath)
    {
        var preds = Predictions(ReadFreq(calPath));
        var sb = new StringBuilder(); var all = new Dictionary<string, Res[]>(); int mismatch = 0, nuBad = 0;
        sb.AppendLine("V2b-4 main run. Crossing pushes every 10 steps in [N, 2N); carrier trials every 20 steps in [2N, 4N), half clamp, half sham. 20 seeds per cell.");
        sb.AppendLine("Columns: correct label | carrier (follows, ignores, neither) | crossing (returns, stays, neither) | effect | median phi_c, phi_s, lambda | n_c | lambda class (>=0.75, mid, <=0.25) | labels (own, external, landscape, unc)");
        for (int gi = 0; gi < 2; gi++)
        {
            double G = Gs[gi];
            sb.AppendLine();
            sb.AppendLine(string.Format(IC, "===== G = {0} (DWB sigma = {1}) =====", G, SigB[gi]));
            var csv = new StringBuilder(); csv.AppendLine("source,N,seed,P,Q,nu,rho0,n,reversed,cross,nC,hitsC,nS,hitsS,phi_c,phi_s,psi_s,lambda,fisher_p,carrier,effect,label");
            for (int s = 0; s < 4; s++)
            {
                sb.AppendLine(Names[s] + " (expected " + Exp[s] + ")");
                for (int ni = 0; ni < Ns.Length; ni++)
                {
                    int N = Ns[ni], src = s; var res = new Res[seeds]; var mm = new int[seeds];
                    Parallel.For(0, seeds, i =>
                    {
                        int seed = 600000000 + ((((i * 6 + ni) * 4 + Key(src)) * 2 + gi)) * 1013;
                        var o = Gen(src, N, G, SigB[gi], new Random(seed), new Random(seed + 100000000));
                        res[i] = Read(o, N);
                        if (src == 1)
                        {
                            var og = Gen(0, N, G, SigB[gi], new Random(seed), new Random(seed + 100000000));
                            for (int t = 0; t < 2 * N; t++) if (og.y[t] != o.y[t] || og.c[t] != o.c[t]) { mm[i] = 1; break; }
                        }
                    });
                    all[gi + ":" + s + ":" + N] = res;
                    int ok = 0, eff = 0; var cc = new int[3]; var cr = new int[3]; var lc = new int[4]; var lk = new int[3];
                    var pc = new List<double>(); var ps = new List<double>(); var lm = new List<double>(); var nc = new List<double>();
                    for (int i = 0; i < seeds; i++)
                    {
                        var q = res[i]; mismatch += mm[i]; if (N >= 100 && q.Nu != 1) nuBad++;
                        if (q.Lab == Exp[s]) ok++; if (q.Eff) eff++;
                        cc[Array.IndexOf(CarrNames, q.Carr)]++; cr[q.Cross == "returns" ? 0 : q.Cross == "stays" ? 1 : 2]++; lc[Array.IndexOf(LabNames, q.Lab)]++;
                        int k = Cls(q.Lam); if (k >= 0) lk[k]++;
                        pc.Add(q.PhiC); ps.Add(q.PhiS); lm.Add(q.Lam); nc.Add(q.nC);
                        csv.AppendLine(string.Format(IC, "{0},{1},{2},{3:F4},{4:F4},{5},{6:F4},{7},{8},{9},{10},{11},{12},{13},{14:F4},{15:F4},{16:F4},{17:F4},{18:G4},{19},{20},{21}",
                            Names[s], N, i, q.P, q.Q, q.Nu, q.Rho0, q.n, q.rev, q.Cross, q.nC, q.hC, q.nS, q.hS, q.PhiC, q.PhiS, q.PsiS, q.Lam, q.Fp, q.Carr, q.Eff ? 1 : 0, q.Lab));
                    }
                    sb.AppendLine(string.Format(IC, "  N={0,5} | {1,2}/{2} | ({3,2},{4,2},{5,2}) | ({6,2},{7,2},{8,2}) | eff {9,2} | phi_c={10:F3} phi_s={11:F3} lam={12:F3} | n_c={13,3} | ({14},{15},{16}) | ({17},{18},{19},{20})",
                        N, ok, seeds, cc[0], cc[1], cc[2], cr[0], cr[1], cr[2], eff, Med(pc), Med(ps), Med(lm), Med(nc), lk[0], lk[1], lk[2], lc[0], lc[1], lc[2], lc[3]));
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
        sb.AppendLine(string.Format("Observed association nu != +1 in {0} seed-cells with N >= 100 (all sources, both G).", nuBad));
        sb.AppendLine();
        sb.AppendLine("Scoring against virtualization2b4_predictions.md, Part A2 (headline, fixed before the calibration):");
        foreach (int N in new[] { 800, 1600 })
        {
            int k0 = Cnt(Gc(1.5, 0, N), q => q.Carr == "ignores"); Rep(string.Format("H1 G=1.5 N={0}: GOAL 'ignores' {1}/20 (>= 18)", N, k0), k0 >= 18);
            int k1 = Cnt(Gc(1.5, 1, N), q => q.Carr == "follows"); Rep(string.Format("H1 G=1.5 N={0}: BOWL 'follows' {1}/20 (>= 18)", N, k1), k1 >= 18);
        }
        Rep(string.Format("H2 GOAL and BOWL y and c bit-identical over [0, 2N): mismatching seeds {0} of {1} (= 0, by construction)", mismatch, 2 * Ns.Length * seeds), mismatch == 0);
        {
            int a = Cnt(Gc(1.5, 0, 1600), q => q.Lab == "own"), b = Cnt(Gc(1.5, 1, 1600), q => q.Lab == "external"), d = Cnt(Gc(1.5, 3, 1600), q => q.Lab == "landscape");
            Rep(string.Format("H3 G=1.5 N=1600: GOAL 'own' {0}/20 (>= 17)", a), a >= 17);
            Rep(string.Format("H3 G=1.5 N=1600: BOWL 'external' {0}/20 (>= 18)", b), b >= 18);
            Rep(string.Format("H3 G=1.5 N=1600: DWB 'landscape' {0}/20 (>= 17)", d), d >= 17);
        }
        foreach (double G in Gs)
        {
            Func<int, Func<Res, bool>, int[]> Worst = (s, f) => { int mx = 0, at = 0; foreach (int N in Ns) { int k = Cnt(Gc(G, s, N), f); if (k > mx) { mx = k; at = N; } } return new[] { mx, at }; };
            var w = Worst(0, q => q.Carr == "follows"); Rep(string.Format(IC, "H4 G={0} GOAL most 'follows' in any cell {1}/20 (at N={2}) (<= 1)", G, w[0], w[1]), w[0] <= 1);
            w = Worst(3, q => q.Carr == "follows"); Rep(string.Format(IC, "H4 G={0} DWB most 'follows' in any cell {1}/20 (at N={2}) (<= 1)", G, w[0], w[1]), w[0] <= 1);
            w = Worst(1, q => q.Carr == "ignores"); Rep(string.Format(IC, "H4 G={0} BOWL most 'ignores' in any cell {1}/20 (at N={2}) (<= 1)", G, w[0], w[1]), w[0] <= 1);
            w = Worst(0, q => q.Eff); Rep(string.Format(IC, "H4 G={0} GOAL most causal 'effect' in any cell {1}/20 (at N={2}) (<= 3)", G, w[0], w[1]), w[0] <= 3);
            w = Worst(3, q => q.Eff); Rep(string.Format(IC, "H4 G={0} DWB most causal 'effect' in any cell {1}/20 (at N={2}) (<= 3)", G, w[0], w[1]), w[0] <= 3);
        }
        {
            int b = Cnt(Gc(1.5, 1, 1600), q => q.Lam >= 0.75), h = Cnt(Gc(1.5, 2, 1600), q => q.Lam > 0.25 && q.Lam < 0.75);
            int g0 = Cnt(Gc(1.5, 0, 1600), q => q.Lam <= 0.25), d = Cnt(Gc(1.5, 3, 1600), q => q.Lam <= 0.25);
            Rep(string.Format("H5 G=1.5 N=1600: BOWL lambda >= 0.75 in {0}/20 (>= 18)", b), b >= 18);
            Rep(string.Format("H5 G=1.5 N=1600: SHARED lambda in (0.25, 0.75) in {0}/20 (>= 18)", h), h >= 18);
            Rep(string.Format("H5 G=1.5 N=1600: GOAL lambda <= 0.25 in {0}/20 (>= 18)", g0), g0 >= 18);
            Rep(string.Format("H5 G=1.5 N=1600: DWB lambda <= 0.25 in {0}/20 (>= 18)", d), d >= 18);
        }
        {
            int k = Cnt(Gc(1.5, 2, 1600), q => q.Carr == "follows"); Rep(string.Format("H6 G=1.5 N=1600: SHARED 'follows' {0}/20 (>= 15)", k), k >= 15);
        }
        {
            int a = Cnt(Gc(0.6, 0, 400), q => q.Carr == "ignores"), b = Cnt(Gc(1.5, 0, 400), q => q.Carr == "ignores");
            Rep(string.Format("H7 N=400: GOAL 'ignores' at G=0.6 {0}/20 < at G=1.5 {1}/20", a, b), a < b);
        }
        {
            int k = 0; foreach (double G in Gs) for (int s = 0; s < 4; s++) foreach (int N in new[] { 50, 100 }) k += Cnt(Gc(G, s, N), q => q.Carr != "neither");
            Rep(string.Format("H8 N<=100: seeds with 'follows' or 'ignores', all sources and G: {0} (= 0, by construction)", k), k == 0);
        }
        int pA = pass, fA = fail; pass = 0; fail = 0;
        sb.AppendLine();
        sb.AppendLine("Scoring against Part B (rule of Part A3 applied to the calibration's replicate frequencies; 99 % binomial intervals):");
        foreach (var q in preds)
        {
            var cells = Gc(q.G, q.Src, q.N);
            int k = q.Kind == "carrier" ? Cnt(cells, o => o.Carr == q.Name) : q.Kind == "label" ? Cnt(cells, o => o.Lab == q.Name) : Cnt(cells, o => o.Eff);
            Rep(string.Format(IC, "B G={0} {1} N={2}: {3} '{4}' {5}/20 (p = {6:F3}, interval [{7}, {8}])", q.G, Names[q.Src], q.N, q.Kind, q.Name, k, q.P, q.Lo, q.Hi), k >= q.Lo && k <= q.Hi);
        }
        sb.AppendLine();
        sb.AppendLine(string.Format("Totals: Part A2 {0} pass, {1} fail; Part B {2} pass, {3} fail.", pA, fA, pass, fail));
        return sb.ToString();
    }
}
