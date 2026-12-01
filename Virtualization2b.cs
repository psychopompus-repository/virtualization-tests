// Virtualization2b.cs - test V2b: goal versus mood, by intervention (model-free).
// Predictions: virtualization2b_predictions.md (recorded 2026-11-22 04:47 UTC, before this code).
// Usage (PowerShell, from this folder):
//   Add-Type -Path Virtualization2b.cs
//   [Virtualization2b]::Validate()                              # B1, known cases
//   [Virtualization2b]::Run(20, "virtualization2b_perseed.csv")   # main run
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

public static class Virtualization2b
{
    public const int Kn = 4, Surr = 49, H = 6, Burn = 200;
    public static readonly string[] Names = { "GOAL", "MOOD", "SPRING", "DEVICE" };
    public static readonly string[] Exp = { "goal", "mood", "regulated", "passive" };
    static readonly int[] Ns = { 50, 100, 200, 400, 800, 1600 };
    const double A = 0.6, Sg = 0.4, SpringSd = 0.625, DevSd = 0.781, PushSd = 0.5, Stay = 0.97;
    public static double Gt = 0.6;   // hidden target size (V2b: 0.6). V2b-2 also runs 1.0 and 1.5; SPRING and DEVICE do not use it.

    static readonly double[] psiTab = BuildPsi(20000);
    static double[] BuildPsi(int n)
    {
        var p = new double[n + 1]; p[1] = -0.57721566490153286;
        for (int i = 1; i < n; i++) p[i + 1] = p[i] + 1.0 / i;
        return p;
    }
    static double Gauss(Random r)
    {
        double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }
    static void ZScore(double[] v)
    {
        double m = 0; foreach (var a in v) m += a; m /= v.Length;
        double s = 0; foreach (var a in v) s += (a - m) * (a - m); s = Math.Sqrt(s / v.Length); if (s < 1e-12) s = 1;
        for (int i = 0; i < v.Length; i++) v[i] = (v[i] - m) / s;
    }
    static double Med(List<double> v) { var w = new List<double>(v); w.Sort(); int n = w.Count; return n % 2 == 1 ? w[n / 2] : 0.5 * (w[n / 2 - 1] + w[n / 2]); }

    // ---------------- sources: y[0..2N-1], pushes p[0..2N-1] (zero in the first N steps) ----------------
    public static void Generate(int src, int N, Random r, out double[] y, out double[] p)
    {
        int T = 2 * N + H + 1; y = new double[T]; p = new double[T];
        double g = r.NextDouble() < 0.5 ? -Gt : Gt, x = g, m = g, D = 0, sx = 0;
        for (int t = -Burn; t < T; t++)
        {
            if (r.NextDouble() >= Stay) g = -g;
            double e = Gauss(r), pr = Gauss(r);
            double push = (t >= N) ? PushSd * pr : 0.0;
            double yt;
            switch (src)
            {
                case 0: yt = x; x = g + A * (x - g) + Sg * e + push; break;                 // GOAL
                case 1: yt = m + D; m = g + A * (m - g) + Sg * e; D += push; break;          // MOOD
                case 2: yt = sx; sx = A * sx + SpringSd * e + push; break;                   // SPRING
                default: yt = DevSd * e + D; D += push; break;                               // DEVICE
            }
            if (t >= 0) { y[t] = yt; p[t] = push; }
        }
    }

    // ---------------- KSG (conditional) mutual information, max-norm, generic small dimension ----------------
    // cols: z-scored columns; X, Y, Z: index sets (Z empty -> plain MI)
    public static double Ksg(double[][] cols, int[] X, int[] Y, int[] Z)
    {
        int n = cols[0].Length; int nd = cols.Length;
        var all = new List<int>(); all.AddRange(X); all.AddRange(Y); all.AddRange(Z);
        var eps = new double[n]; var best = new double[Kn]; var d = new double[nd];
        for (int i = 0; i < n; i++)
        {
            for (int q = 0; q < Kn; q++) best[q] = double.MaxValue;
            for (int j = 0; j < n; j++)
            {
                if (j == i) continue;
                double dm = 0; foreach (int a in all) { double e = Math.Abs(cols[a][i] - cols[a][j]); if (e > dm) dm = e; }
                if (dm < best[Kn - 1]) { int q = Kn - 1; while (q > 0 && best[q - 1] > dm) { best[q] = best[q - 1]; q--; } best[q] = dm; }
            }
            eps[i] = best[Kn - 1];
        }
        double s = 0;
        for (int i = 0; i < n; i++)
        {
            int nx = 0, ny = 0, nz = 0; double ei = eps[i];
            for (int j = 0; j < n; j++)
            {
                if (j == i) continue;
                double dx = 0, dy = 0, dz = 0;
                foreach (int a in X) { double e = Math.Abs(cols[a][i] - cols[a][j]); if (e > dx) dx = e; }
                foreach (int a in Y) { double e = Math.Abs(cols[a][i] - cols[a][j]); if (e > dy) dy = e; }
                foreach (int a in Z) { double e = Math.Abs(cols[a][i] - cols[a][j]); if (e > dz) dz = e; }
                if (Z.Length == 0) { if (dx < ei) nx++; if (dy < ei) ny++; }
                else if (dz < ei) { nz++; if (dx < ei) nx++; if (dy < ei) ny++; }
            }
            if (Z.Length == 0) s += psiTab[nx + 1] + psiTab[ny + 1];
            else s += psiTab[nx + 1] + psiTab[ny + 1] - psiTab[nz + 1];
        }
        return Z.Length == 0 ? psiTab[Kn] + psiTab[n] - s / n : psiTab[Kn] - s / n;
    }

    static readonly int[] I0 = { 0 }, I1 = { 1 }, I2 = { 2 }, None = { };

    // lag-1 memory M = I(y_t ; y_{t-1}); columns 0 = y_t, 1 = y_{t-1}
    public static double[][] Lag1Cols(double[] y, int from, int to)
    {
        int n = to - from - 1; var c = new double[2][]; c[0] = new double[n]; c[1] = new double[n];
        for (int i = 0; i < n; i++) { c[0][i] = y[from + i + 1]; c[1][i] = y[from + i]; }
        ZScore(c[0]); ZScore(c[1]); return c;
    }
    // hidden memory M2 = I(y_t ; y_{t-2} | y_{t-1}); columns 0 = y_t, 1 = y_{t-2}, 2 = y_{t-1}
    public static double[][] Lag2Cols(double[] y, int from, int to)
    {
        int n = to - from - 2; var c = new double[3][]; for (int a = 0; a < 3; a++) c[a] = new double[n];
        for (int i = 0; i < n; i++) { c[0][i] = y[from + i + 2]; c[1][i] = y[from + i]; c[2][i] = y[from + i + 1]; }
        for (int a = 0; a < 3; a++) ZScore(c[a]); return c;
    }

    public static double M1(double[][] c) { return Ksg(c, I0, I1, None); }
    public static double M2(double[][] c) { return Ksg(c, I0, I1, I2); }

    // global permutation of y_{t-1}: how many surrogates reach M
    public static int RankM1(double[][] c, double M, Random r)
    {
        int n = c[0].Length, ge = 0; var s = new double[2][]; s[0] = c[0]; s[1] = new double[n];
        for (int k = 0; k < Surr; k++)
        {
            Array.Copy(c[1], s[1], n);
            for (int i = n - 1; i > 0; i--) { int j = r.Next(i + 1); double t = s[1][i]; s[1][i] = s[1][j]; s[1][j] = t; }
            if (M1(s) >= M) ge++;
        }
        return ge;
    }
    // local permutation of y_{t-2} within blocks of 4 after sorting by y_{t-1} (approximate conditional permutation)
    public static int RankM2(double[][] c, double M, Random r)
    {
        int n = c[0].Length, ge = 0;
        var order = new int[n]; for (int i = 0; i < n; i++) order[i] = i;
        var key = (double[])c[2].Clone(); Array.Sort(key, order);
        var s = new double[3][]; s[0] = c[0]; s[2] = c[2]; s[1] = new double[n];
        for (int k = 0; k < Surr; k++)
        {
            Array.Copy(c[1], s[1], n);
            for (int b = 0; b < n; b += 4)
            {
                int e = Math.Min(n, b + 4);
                for (int i = e - 1; i > b; i--)
                {
                    int j = b + r.Next(i - b + 1);
                    int oi = order[i], oj = order[j]; double t = s[1][oi]; s[1][oi] = s[1][oj]; s[1][oj] = t;
                }
            }
            if (M2(s) >= M) ge++;
        }
        return ge;
    }

    // push response: OLS slope of (y_{t+k} - y_t) on p_t over the intervention phase [N, 2N)
    public static double Beta(double[] y, double[] p, int N, int k)
    {
        double sp = 0, sd = 0; int n = 0;
        for (int t = N; t < 2 * N; t++) { sp += p[t]; sd += y[t + k] - y[t]; n++; }
        double mp = sp / n, md = sd / n, cov = 0, var = 0;
        for (int t = N; t < 2 * N; t++) { double a = p[t] - mp; cov += a * (y[t + k] - y[t] - md); var += a * a; }
        return cov / var;
    }

    public static string Label(bool hidden, double K)
    {
        bool comp = K >= 0.5, pass = K < 0.2;
        if (hidden && comp) return "goal";
        if (hidden && pass) return "mood";
        if (!hidden && comp) return "regulated";
        if (!hidden && pass) return "passive";
        return "unclassified";
    }

    // ---------------- B1: validation on known cases ----------------
    public static string Validate()
    {
        var sb = new StringBuilder();
        sb.AppendLine("V2b validation (B1)");
        foreach (int kind in new[] { 0, 1 })
        {
            int fp = 0; object lk = new object();
            Parallel.For(0, 100, rep =>
            {
                var r = new Random(31001 + 1000 * kind + rep); int N = 400; var y = new double[N]; double x = 0;
                for (int t = -Burn; t < N; t++) { double e = Gauss(r); x = kind == 0 ? e : 0.6 * x + e; if (t >= 0) y[t] = x; }
                var c = Lag2Cols(y, 0, N); double m2 = M2(c);
                if (RankM2(c, m2, new Random(41001 + 1000 * kind + rep)) == 0) lock (lk) fp++;
            });
            sb.AppendLine(string.Format("  B1a {0}: M2 test false positives {1}/100 at N=400 (<= 5) {2}", kind == 0 ? "white noise" : "AR(1) phi=0.6", fp, fp <= 5 ? "PASS" : "FAIL"));
        }
        {
            var est = new double[20]; var det = new bool[20];
            Parallel.For(0, 20, rep =>
            {
                var r = new Random(51001 + rep); int N = 800; var y = new double[N]; double x1 = 0, x2 = 0;
                for (int t = -Burn; t < N; t++) { double x = 0.4 * x1 + 0.3 * x2 + Gauss(r); x2 = x1; x1 = x; if (t >= 0) y[t] = x; }
                var c = Lag2Cols(y, 0, N); est[rep] = M2(c); det[rep] = RankM2(c, est[rep], new Random(61001 + rep)) == 0;
            });
            var l = new List<double>(est); int nd = 0; foreach (var b in det) if (b) nd++;
            double tr = -0.5 * Math.Log(1 - 0.09), md = Med(l);
            sb.AppendLine(string.Format("  B1b AR(2) pacf2=0.3 at N=800: median M2 {0:F4} (true {1:F4}, +-0.03) {2}; detected {3}/20 (>= 15) {4}",
                md, tr, Math.Abs(md - tr) <= 0.03 ? "PASS" : "FAIL", nd, nd >= 15 ? "PASS" : "FAIL"));
        }
        foreach (int src in new[] { 0, 1 })
        {
            var b1 = new double[20];
            Parallel.For(0, 20, rep => { double[] y, p; Generate(src, 800, new Random(71001 + 100 * src + rep), out y, out p); b1[rep] = Beta(y, p, 800, 1); });
            double md = Med(new List<double>(b1));
            sb.AppendLine(string.Format("  B1c {0}: median beta1 at N=800 = {1:F3} (1 +- 0.15) {2}", Names[src], md, Math.Abs(md - 1) <= 0.15 ? "PASS" : "FAIL"));
        }
        return sb.ToString();
    }

    // ---------------- main run ----------------
    class Cell { public double M, M2v, B1, B6, K; public int R1, R2; public string Obs, Lab; }

    public static string Run(int seeds, string csvPath)
    {
        var sb = new StringBuilder(); var csv = new StringBuilder();
        csv.AppendLine("source,N,seed,M,M_surr_ge,M2,M2_surr_ge,beta1,beta6,K,label_obs,label_v2b");
        sb.AppendLine("V2b: goal vs mood by intervention. Observation phase N steps (M, M2), intervention phase N steps (K). 20 seeds.");
        sb.AppendLine("Columns: V2b correct | obs 'agent' | median M | M2 flagged | median M2 | median beta1 | median K | K>=0.5 | K<0.2 | V2b labels (goal,mood,regulated,passive,unc)");
        var all = new Dictionary<string, Cell[]>();
        for (int s = 0; s < Names.Length; s++)
        {
            sb.AppendLine(Names[s] + " (expected " + Exp[s] + ")");
            foreach (int N in Ns)
            {
                var res = new Cell[seeds]; int src = s, NN = N;
                Parallel.For(0, seeds, i =>
                {
                    double[] y, p; Generate(src, NN, new Random(200003 * (i + 1) + 37 * NN + src), out y, out p);
                    var c1 = Lag1Cols(y, 0, NN); double m = M1(c1); int r1 = RankM1(c1, m, new Random(300007 + 1009 * src + 7 * NN + i));
                    var c2 = Lag2Cols(y, 0, NN); double m2 = M2(c2); int r2 = RankM2(c2, m2, new Random(400009 + 1009 * src + 7 * NN + i));
                    double b1 = Beta(y, p, NN, 1), b6 = Beta(y, p, NN, H), K = 1 - b6 / b1;
                    res[i] = new Cell { M = m, R1 = r1, M2v = m2, R2 = r2, B1 = b1, B6 = b6, K = K, Obs = r1 == 0 ? "agent" : "device", Lab = Label(r2 == 0, K) };
                });
                all[s + ":" + N] = res;
                int ok = 0, obsA = 0, flag = 0, comp = 0, pass = 0; var lc = new int[5];
                var lm = new List<double>(); var lm2 = new List<double>(); var lb = new List<double>(); var lk = new List<double>();
                for (int i = 0; i < seeds; i++)
                {
                    var o = res[i];
                    if (o.Lab == Exp[s]) ok++; if (o.Obs == "agent") obsA++; if (o.R2 == 0) flag++;
                    if (o.K >= 0.5) comp++; if (o.K < 0.2) pass++;
                    lc[Idx(o.Lab)]++; lm.Add(o.M); lm2.Add(o.M2v); lb.Add(o.B1); lk.Add(o.K);
                    csv.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0},{1},{2},{3:F4},{4},{5:F4},{6},{7:F4},{8:F4},{9:F4},{10},{11}",
                        Names[s], N, i, o.M, o.R1, o.M2v, o.R2, o.B1, o.B6, o.K, o.Obs, o.Lab));
                }
                sb.AppendLine(string.Format("  N={0,5} | {1,2}/{2} | obs agent {3,2} | M={4:F3} | M2 flag {5,2} | M2={6:F3} | b1={7:F2} | K={8:F2} | comp {9,2} | pass {10,2} | ({11},{12},{13},{14},{15})",
                    N, ok, seeds, obsA, Med(lm), flag, Med(lm2), Med(lb), Med(lk), comp, pass, lc[0], lc[1], lc[2], lc[3], lc[4]));
            }
        }
        if (csvPath != null) File.WriteAllText(csvPath, csv.ToString());

        sb.AppendLine();
        sb.AppendLine("Scoring against virtualization2b_predictions.md:");
        Func<int, int, Cell[]> G = (s, N) => all[s + ":" + N];
        Func<Cell[], Func<Cell, bool>, int> Cnt = (cells, f) => { int k = 0; foreach (var o in cells) if (f(o)) k++; return k; };
        Func<Cell[], double> MedM2 = cells => { var l = new List<double>(); foreach (var o in cells) l.Add(o.M2v); return Med(l); };

        double dm = Math.Abs(MedM2(G(0, 1600)) - MedM2(G(1, 1600)));
        sb.AppendLine(string.Format("  B2 |median M2 GOAL - MOOD| at 1600 = {0:F4} (< 0.02) {1}", dm, dm < 0.02 ? "PASS" : "FAIL"));
        foreach (int s in new[] { 0, 1, 2 })
            foreach (int N in new[] { 800, 1600 })
            {
                int k = Cnt(G(s, N), o => o.Obs == "agent");
                sb.AppendLine(string.Format("  {0} {1} N={2}: observation-only 'agent' {3}/{4} (>= 18) {5}", s == 2 ? "B3" : "B2", Names[s], N, k, seeds, k >= 18 ? "PASS" : "FAIL"));
            }
        foreach (int s in new[] { 0, 1, 2, 3 })
            foreach (int N in new[] { 800, 1600 })
            {
                int k = Cnt(G(s, N), o => o.R2 == 0); bool want = s <= 1;
                bool okk = want ? k >= 18 : k <= 2;
                sb.AppendLine(string.Format("  B4 {0} N={1}: M2 flagged {2}/{3} ({4}) {5}", Names[s], N, k, seeds, want ? ">= 18" : "<= 2", okk ? "PASS" : "FAIL"));
            }
        foreach (int s in new[] { 0, 1, 2, 3 })
            foreach (int N in new[] { 800, 1600 })
            {
                bool wantComp = s == 0 || s == 2;
                int k = Cnt(G(s, N), o => wantComp ? o.K >= 0.5 : o.K < 0.2);
                sb.AppendLine(string.Format("  B5 {0} N={1}: {2} in {3}/{4} (>= 18) {5}", Names[s], N, wantComp ? "K >= 0.5" : "K < 0.2", k, seeds, k >= 18 ? "PASS" : "FAIL"));
            }
        foreach (int s in new[] { 0, 1, 2, 3 })
            foreach (int N in new[] { 800, 1600 })
            {
                int k = Cnt(G(s, N), o => o.Lab == Exp[s]);
                sb.AppendLine(string.Format("  B6 {0} N={1}: '{2}' {3}/{4} (>= 18) {5}", Names[s], N, Exp[s], k, seeds, k >= 18 ? "PASS" : "FAIL"));
            }
        int hid = Cnt(G(0, 100), o => o.Lab == "goal") + Cnt(G(1, 100), o => o.Lab == "mood");
        int vis = Cnt(G(2, 100), o => o.Lab == "regulated") + Cnt(G(3, 100), o => o.Lab == "passive");
        sb.AppendLine(string.Format("  B7 N=100: GOAL+MOOD correct {0}/40 vs SPRING+DEVICE {1}/40 (fewer) {2}", hid, vis, hid < vis ? "PASS" : "FAIL"));
        return sb.ToString();
    }

    // ================= V2b-2 (2026-11-22): hidden memory from the longer past =================
    // M_W = I(y_t ; w_t | y_{t-1}), w_t = mean of y_{t-2} .. y_{t-1-Lw}. Zero for any first-order Markov source.
    // Columns follow the M2 layout (0 = y_t, 1 = w_t, 2 = y_{t-1}), so M2() and RankM2() apply unchanged.
    public const int Lw = 20;
    public static double[][] WinCols(double[] y, int from, int to)
    {
        int start = from + Lw + 1, n = to - start; var c = new double[3][]; for (int a = 0; a < 3; a++) c[a] = new double[n];
        for (int i = 0; i < n; i++)
        {
            int t = start + i; double s = 0; for (int j = 2; j <= Lw + 1; j++) s += y[t - j];
            c[0][i] = y[t]; c[1][i] = s / Lw; c[2][i] = y[t - 1];
        }
        for (int a = 0; a < 3; a++) ZScore(c[a]); return c;
    }

    // calibration before the main run: true M_W per source (Gaussian-equivalent from partial correlation on 200k steps,
    // and KSG at N = 8000, 5 repetitions) and the window test's false-positive rate on white noise and AR(1)
    public static string Calibrate()
    {
        var sb = new StringBuilder();
        sb.AppendLine("V2b-2 calibration (seeds disjoint from the main run)");
        for (int src = 0; src < 4; src++)
        {
            double[] y, p; Generate(src, 100000, new Random(810001 + src), out y, out p);   // observation phase = first 100000 steps
            var c = WinCols(y, 0, 100000);
            double pc = PartialCorr(c[0], c[1], c[2]);
            var ks = new double[5];
            Parallel.For(0, 5, rep =>
            {
                double[] yy, pp; Generate(src, 8000, new Random(820001 + 100 * src + rep), out yy, out pp);
                ks[rep] = M2(WinCols(yy, 0, 8000));
            });
            sb.AppendLine(string.Format("  {0,-6} partial corr {1:F4} -> Gaussian-equivalent M_W {2:F4} nats | KSG N=8000: median {3:F4} [{4:F4}..{5:F4}]",
                Names[src], pc, -0.5 * Math.Log(1 - pc * pc), Med(new List<double>(ks)), Min(ks), Max(ks)));
        }
        foreach (int kind in new[] { 0, 1 })
            foreach (int N in new[] { 400, 800 })
            {
                int fp = 0; object lk = new object(); int NN = N;
                Parallel.For(0, 100, rep =>
                {
                    var r = new Random(830001 + 1000 * kind + 7 * NN + rep); var y = new double[NN]; double x = 0;
                    for (int t = -Burn; t < NN; t++) { double e = Gauss(r); x = kind == 0 ? e : 0.6 * x + e; if (t >= 0) y[t] = x; }
                    var c = WinCols(y, 0, NN); double m = M2(c);
                    if (RankM2(c, m, new Random(840001 + 1000 * kind + 7 * NN + rep)) == 0) lock (lk) fp++;
                });
                sb.AppendLine(string.Format("  window test false positives, {0}, N={1}: {2}/100", kind == 0 ? "white noise" : "AR(1) phi=0.6", N, fp));
            }
        return sb.ToString();
    }
    static double Min(double[] v) { double m = double.MaxValue; foreach (var a in v) if (a < m) m = a; return m; }
    static double Max(double[] v) { double m = double.MinValue; foreach (var a in v) if (a > m) m = a; return m; }
    static double PartialCorr(double[] a, double[] b, double[] z)
    {
        var ra = Res(a, z); var rb = Res(b, z); int n = a.Length; double s1 = 0, s2 = 0, s3 = 0;
        for (int i = 0; i < n; i++) { s1 += ra[i] * rb[i]; s2 += ra[i] * ra[i]; s3 += rb[i] * rb[i]; }
        return s1 / Math.Sqrt(s2 * s3);
    }
    static double[] Res(double[] v, double[] z)
    {
        int n = v.Length; double mv = 0, mz = 0; for (int i = 0; i < n; i++) { mv += v[i]; mz += z[i]; } mv /= n; mz /= n;
        double szz = 0, svz = 0; for (int i = 0; i < n; i++) { szz += (z[i] - mz) * (z[i] - mz); svz += (v[i] - mv) * (z[i] - mz); }
        double b = svz / szz; var r = new double[n]; for (int i = 0; i < n; i++) r[i] = (v[i] - mv) - b * (z[i] - mz); return r;
    }

    class Cell2 { public double MW, K; public int RW; public string Lab; }

    // main V2b-2 run: same generators and seeds as V2b; hidden axis = M_W (window); compensation axis = K (unchanged)
    public static string Run2(int seeds, string csvPath, int minFlag800, int minFlag1600)
    {
        var sb = new StringBuilder(); var csv = new StringBuilder();
        csv.AppendLine("source,N,seed,MW,MW_surr_ge,K,label");
        sb.AppendLine("V2b-2: hidden memory from the longer past, M_W = I(y_t ; mean y_{t-2..t-21} | y_{t-1}); compensation K as in V2b. Same data as V2b.");
        sb.AppendLine("Columns: correct | M_W flagged | median M_W | median K | labels (goal,mood,regulated,passive,unc)");
        var all = new Dictionary<string, Cell2[]>();
        for (int s = 0; s < Names.Length; s++)
        {
            sb.AppendLine(Names[s] + " (expected " + Exp[s] + ")");
            foreach (int N in Ns)
            {
                if (N < 2 * Lw) { sb.AppendLine(string.Format("  N={0,5} | skipped (window needs N >= {1})", N, 2 * Lw)); continue; }
                var res = new Cell2[seeds]; int src = s, NN = N;
                Parallel.For(0, seeds, i =>
                {
                    double[] y, p; Generate(src, NN, new Random(200003 * (i + 1) + 37 * NN + src), out y, out p);   // V2b's seeds
                    var c = WinCols(y, 0, NN); double mw = M2(c); int rw = RankM2(c, mw, new Random(500011 + 1009 * src + 7 * NN + i));
                    double K = 1 - Beta(y, p, NN, H) / Beta(y, p, NN, 1);
                    res[i] = new Cell2 { MW = mw, RW = rw, K = K, Lab = Label(rw == 0, K) };
                });
                all[s + ":" + N] = res;
                int ok = 0, flag = 0; var lc = new int[5]; var lm = new List<double>(); var lk = new List<double>();
                for (int i = 0; i < seeds; i++)
                {
                    var o = res[i]; if (o.Lab == Exp[s]) ok++; if (o.RW == 0) flag++; lc[Idx(o.Lab)]++; lm.Add(o.MW); lk.Add(o.K);
                    csv.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0},{1},{2},{3:F4},{4},{5:F4},{6}", Names[s], N, i, o.MW, o.RW, o.K, o.Lab));
                }
                sb.AppendLine(string.Format("  N={0,5} | {1,2}/{2} | M_W flag {3,2} | M_W={4:F4} | K={5:F2} | ({6},{7},{8},{9},{10})",
                    N, ok, seeds, flag, Med(lm), Med(lk), lc[0], lc[1], lc[2], lc[3], lc[4]));
            }
        }
        if (csvPath != null) File.WriteAllText(csvPath, csv.ToString());
        sb.AppendLine();
        sb.AppendLine("Scoring against virtualization2b2_predictions.md:");
        Func<int, int, Cell2[]> G = (s, N) => all[s + ":" + N];
        Func<Cell2[], Func<Cell2, bool>, int> Cnt = (cells, f) => { int k = 0; foreach (var o in cells) if (f(o)) k++; return k; };
        // registered (virtualization2b2_predictions.md): C3 GOAL/MOOD flagged <= minFlag800 (= 5); C4 SPRING/DEVICE <= minFlag1600 (= 3);
        // C5 GOAL 'goal' and MOOD 'mood' <= 5, SPRING 'regulated' and DEVICE 'passive' >= 18, at N = 1600
        foreach (int s in new[] { 0, 1 })
            foreach (int N in new[] { 800, 1600 })
            {
                int k = Cnt(G(s, N), o => o.RW == 0);
                sb.AppendLine(string.Format("  C3 {0} N={1}: M_W flagged {2}/{3} (<= {4}) {5}", Names[s], N, k, seeds, minFlag800, k <= minFlag800 ? "PASS" : "FAIL"));
            }
        foreach (int s in new[] { 2, 3 })
            foreach (int N in new[] { 800, 1600 })
            {
                int k = Cnt(G(s, N), o => o.RW == 0);
                sb.AppendLine(string.Format("  C4 {0} N={1}: M_W flagged {2}/{3} (<= {4}) {5}", Names[s], N, k, seeds, minFlag1600, k <= minFlag1600 ? "PASS" : "FAIL"));
            }
        foreach (int s in new[] { 0, 1, 2, 3 })
        {
            int k = Cnt(G(s, 1600), o => o.Lab == Exp[s]); bool low = s <= 1;
            sb.AppendLine(string.Format("  C5 {0} N=1600: '{1}' {2}/{3} ({4}) {5}", Names[s], Exp[s], k, seeds, low ? "<= 5" : ">= 18", (low ? k <= 5 : k >= 18) ? "PASS" : "FAIL"));
        }
        var g16 = new List<double>(); foreach (var o in G(0, 1600)) g16.Add(o.MW);
        var m16 = new List<double>(); foreach (var o in G(1, 1600)) m16.Add(o.MW);
        double dmw = Math.Abs(Med(g16) - Med(m16));
        sb.AppendLine(string.Format("  C6 |median M_W GOAL - MOOD| at 1600 = {0:F4} (< 0.02) {1}", dmw, dmw < 0.02 ? "PASS" : "FAIL"));
        return sb.ToString();
    }

    static int Idx(string lab)
    {
        switch (lab) { case "goal": return 0; case "mood": return 1; case "regulated": return 2; case "passive": return 3; default: return 4; }
    }
}
