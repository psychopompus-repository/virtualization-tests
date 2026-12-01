// Virtualization2b3.cs - test V2b-3: a push across the boundary (goal vs double well).
// Predictions: virtualization2b3_predictions.md (Part A recorded 2026-11-22 11:10 UTC, before this code).
// Uses Virtualization2b.cs (KSG, window columns, local permutation) - compile both together:
//   Add-Type -Path Virtualization2b.cs, Virtualization2b3.cs
//   [Virtualization2b3]::Calibrate("virtualization2b3_calibration.csv")      # population values, Part A1 scoring
//   [Virtualization2b3]::PartB("virtualization2b3_calibration.csv")          # Part B intervals (rule fixed in Part A3)
//   [Virtualization2b3]::Run(20, "virtualization2b3_perseed", "virtualization2b3_calibration.csv")
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading.Tasks;

public static class Virtualization2b3
{
    public const int H = 6, L = 10, Burn = 200;
    public static readonly string[] Names = { "GOAL", "MOOD", "SPRING", "DEVICE", "DWA", "DWB" };
    public static readonly string[] Exp = { "goal", "passive", "regulated", "passive", "landscape", "landscape" };
    static readonly int[] Ns = { 50, 100, 200, 400, 800, 1600 };
    static readonly double[] Gs = { 0.6, 1.5 };
    const double A = 0.6, Sg = 0.4, SpringSd = 0.625, DevSd = 0.781, PushSd = 0.5, Stay = 0.97;
    public static double Gt = 1.5;    // target size (GOAL, MOOD) = well position (DWA, DWB)
    public static double SigB = 0.4;  // DWB noise (calibrated to match GOAL's side persistence)
    // Amendment 1 (11:15 UTC, after calibration v1): primary boundary b = 0 (centre of symmetry); the registered median boundary is the secondary readout.
    public static bool MedianBoundary = false;
    static readonly CultureInfo IC = CultureInfo.InvariantCulture;

    static double Gauss(Random r)
    {
        double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }
    static int Sgn(double v) { return v >= 0 ? 1 : -1; }
    static double Med(List<double> v) { var w = new List<double>(v); w.Sort(); int n = w.Count; return n % 2 == 1 ? w[n / 2] : 0.5 * (w[n / 2 - 1] + w[n / 2]); }
    static double MedRange(double[] y, int from, int to, double centre, bool abs)
    {
        var w = new List<double>(to - from);
        for (int i = from; i < to; i++) w.Add(abs ? Math.Abs(y[i] - centre) : y[i]);
        return Med(w);
    }

    // ---------------- generator: observation [0,N), crossing pushes [N,2N) every L steps, small pushes [2N,3N) ----------------
    public static double[] Gen(int src, int N, Random r, out double[] p, out double b, out double P, out int[] pt, out int[] ps)
    {
        int T = 3 * N + H + 1; var y = new double[T]; p = new double[T];
        int nt = N / L, k = 0; pt = new int[nt]; ps = new int[nt];
        double g = r.NextDouble() < 0.5 ? -Gt : Gt, x = g, m = g, D = 0, sx = 0, z = g;
        double sig = src == 5 ? SigB : Sg;
        b = 0; P = 0;
        for (int t = -Burn; t < T; t++)
        {
            if (r.NextDouble() >= Stay) g = -g;
            double e = Gauss(r), pr = Gauss(r);
            double yt;
            switch (src)
            {
                case 0: yt = x; break;
                case 1: yt = m + D; break;
                case 2: yt = sx; break;
                case 3: yt = DevSd * e + D; break;
                default: yt = z; break;
            }
            if (t == N) { b = MedianBoundary ? MedRange(y, 0, N, 0, false) : 0.0; P = 2.0 * MedRange(y, 0, N, b, true); }
            double push = 0;
            if (t >= N && t < 2 * N && (t - N) % L == 0 && k < nt) { int s = Sgn(yt - b); push = -s * P; pt[k] = t; ps[k] = s; k++; }
            else if (t >= 2 * N) push = PushSd * pr;
            switch (src)
            {
                case 0: x = g + A * (x - g) + Sg * e + push; break;                       // GOAL: internal target g
                case 1: m = g + A * (m - g) + Sg * e; D += push; break;                    // MOOD
                case 2: sx = A * sx + SpringSd * e + push; break;                          // SPRING
                case 3: D += push; break;                                                  // DEVICE
                default: { double w = z >= 0 ? Gt : -Gt; z = w + A * (z - w) + sig * e + push; break; }   // DWA/DWB: target read off the position
            }
            if (t >= 0) { y[t] = yt; p[t] = push; }
        }
        return y;
    }

    public static double Rho0(double[] y, int N, double b)
    {
        int c = 0, n = 0;
        for (int t = 0; t + L < N; t++) { n++; if (Sgn(y[t] - b) == Sgn(y[t + L] - b)) c++; }
        return n == 0 ? double.NaN : (double)c / n;
    }
    public static void Trials(double[] y, double[] p, double b, int[] pt, int[] ps, out int n, out int rev)
    {
        n = 0; rev = 0;
        for (int j = 0; j < pt.Length; j++)
        {
            int t = pt[j], s = ps[j];
            if (Sgn(y[t] + p[t] - b) == s) continue;      // push did not nominally cross the boundary
            n++; if (Sgn(y[t + L] - b) == s) rev++;
        }
    }
    // OLS slope of (y_{t+k} - y_t) on p_t over the small-push phase [2N, 3N)
    public static double Beta(double[] y, double[] p, int N, int k)
    {
        double sp = 0, sd = 0; int n = 0;
        for (int t = 2 * N; t < 3 * N; t++) { sp += p[t]; sd += y[t + k] - y[t]; n++; }
        double mp = sp / n, md = sd / n, cov = 0, var = 0;
        for (int t = 2 * N; t < 3 * N; t++) { double a = p[t] - mp; cov += a * (y[t + k] - y[t] - md); var += a * a; }
        return cov / var;
    }
    public static double Ks(double[] y, double[] p, int N) { return 1 - Beta(y, p, N, H) / Beta(y, p, N, 1); }

    // ---------------- exact binomial ----------------
    static readonly double[] lf = BuildLf(400000);
    static double[] BuildLf(int n) { var f = new double[n + 1]; for (int i = 1; i <= n; i++) f[i] = f[i - 1] + Math.Log(i); return f; }
    static double Pmf(int n, int k, double q)
    {
        q = Math.Min(1 - 1e-15, Math.Max(1e-15, q));
        return Math.Exp(lf[n] - lf[k] - lf[n - k] + k * Math.Log(q) + (n - k) * Math.Log(1 - q));
    }
    public static double TailGE(int n, int k, double q) { if (k <= 0) return 1; if (k > n) return 0; double s = 0; for (int i = k; i <= n; i++) s += Pmf(n, i, q); return Math.Min(1, s); }
    public static double TailLE(int n, int k, double q) { if (k < 0) return 0; if (k >= n) return 1; double s = 0; for (int i = 0; i <= k; i++) s += Pmf(n, i, q); return Math.Min(1, s); }
    public static int KRet(int n) { for (int k = 0; k <= n; k++) if (TailGE(n, k, 0.5) <= 0.02) return k; return n + 1; }
    public static int KStay(int n) { for (int k = n; k >= 0; k--) if (TailLE(n, k, 0.5) <= 0.02) return k; return -1; }
    public static string Verdict(int n, int rev)
    {
        if (n == 0) return "neither";
        if (TailGE(n, rev, 0.5) <= 0.02) return "returns";
        if (TailLE(n, rev, 0.5) <= 0.02) return "stays";
        return "neither";
    }
    public static string Label(double K, string ver)
    {
        if (K >= 0.5) return ver == "returns" ? "goal" : ver == "stays" ? "landscape" : "regulated";
        if (K < 0.2) return ver == "returns" ? "unclassified" : "passive";
        return "unclassified";
    }
    // 99 % central interval of Bin(m, p)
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

    // ---------------- calibration (seeds disjoint from the main run) ----------------
    public class Cal { public double G, Sigma, Rho0, Rho, Yield, K, B, P; public int Src; }

    static double GoalRho0(double G, int seed)
    {
        Gt = G; double[] p; double b, P; int[] pt, ps;
        var y = Gen(0, 400000, new Random(seed), out p, out b, out P, out pt, out ps);
        return Rho0(y, 400000, 0.0);   // Amendment 1: matching relative to the centre of symmetry
    }
    static double DwbRho0(double G, double sig, int seed)
    {
        Gt = G; SigB = sig; double[] p; double b, P; int[] pt, ps;
        var y = Gen(5, 400000, new Random(seed), out p, out b, out P, out pt, out ps);
        return Rho0(y, 400000, 0.0);
    }

    public static string Calibrate(string calPath)
    {
        var sb = new StringBuilder(); var cals = new List<Cal>();
        sb.AppendLine("V2b-3 calibration (seeds 9,000,001-9,030,000; disjoint from the main run)");
        foreach (double G in Gs)
        {
            int gi = G > 1 ? 1 : 0;
            double target = 0.5 * (GoalRho0(G, 9020001 + 10 * gi) + GoalRho0(G, 9020002 + 10 * gi));
            double lo = 0.05, hi = 1.5;
            double flo = DwbRho0(G, lo, 9010001 + gi) - target, fhi = DwbRho0(G, hi, 9010001 + gi) - target;
            sb.AppendLine(string.Format(IC, "G = {0}: GOAL rho0 (lag 10, 2 x 400k steps) = {1:F4}; DWB rho0 at sigma {2} = {3:F4}, at {4} = {5:F4}",
                G, target, lo, flo + target, hi, fhi + target));
            for (int it = 0; it < 30; it++)
            {
                double mid = 0.5 * (lo + hi), fm = DwbRho0(G, mid, 9010001 + gi) - target;
                if ((fm > 0) == (flo > 0)) { lo = mid; flo = fm; } else { hi = mid; fhi = fm; }
            }
            double sigB = 0.5 * (lo + hi);
            sb.AppendLine(string.Format(IC, "  matched sigma_B = {0:F4} (DWB rho0 at it = {1:F4}; a check on a fresh seed = {2:F4})",
                sigB, DwbRho0(G, sigB, 9010001 + gi) , DwbRho0(G, sigB, 9010003 + gi)));

            sb.AppendLine("  source | rho0 | rho (pooled, 4 x 5000 trials) [run range] | yield | K_s [range] | b | P");
            for (int s = 0; s < 6; s++)
            {
                Gt = G; SigB = sigB;
                int R = 4, N = 50000; var r0 = new double[R]; var rr = new double[R]; var kk = new double[R]; var bb = new double[R]; var PP = new double[R];
                var nn = new int[R]; var rv = new int[R]; var tr = new int[R]; int src = s;
                Parallel.For(0, R, run =>
                {
                    double[] p; double b, P; int[] pt, ps;
                    var y = Gen(src, N, new Random(9000001 + 1000 * src + 10 * run + 500 * gi), out p, out b, out P, out pt, out ps);
                    int n, rev; Trials(y, p, b, pt, ps, out n, out rev);
                    r0[run] = Rho0(y, N, b); nn[run] = n; rv[run] = rev; tr[run] = pt.Length; rr[run] = n > 0 ? (double)rev / n : double.NaN;
                    kk[run] = Ks(y, p, N); bb[run] = b; PP[run] = P;
                });
                int sn = 0, srv = 0, st = 0; double m0 = 0, mk = 0, mb = 0, mP = 0;
                for (int i = 0; i < R; i++) { sn += nn[i]; srv += rv[i]; st += tr[i]; m0 += r0[i] / R; mk += kk[i] / R; mb += bb[i] / R; mP += PP[i] / R; }
                var c = new Cal { G = G, Src = s, Sigma = s == 5 ? sigB : (s == 4 ? Sg : double.NaN), Rho0 = m0, Rho = sn > 0 ? (double)srv / sn : double.NaN, Yield = (double)sn / st, K = mk, B = mb, P = mP };
                cals.Add(c);
                sb.AppendLine(string.Format(IC, "  {0,-6} | {1:F4} | {2:F4} [{3:F4}..{4:F4}] | {5:F3} | {6:F3} [{7:F3}..{8:F3}] | {9:F3} | {10:F3}",
                    Names[s], c.Rho0, c.Rho, Min(rr), Max(rr), c.Yield, c.K, Min(kk), Max(kk), c.B, c.P));
            }
        }
        // write the machine-readable calibration
        var f = new StringBuilder(); f.AppendLine("G,source,sigma,rho0,rho,yield,K,b,P");
        foreach (var c in cals) f.AppendLine(string.Format(IC, "{0},{1},{2:F6},{3:F6},{4:F6},{5:F6},{6:F6},{7:F6},{8:F6}", c.G, Names[c.Src], c.Sigma, c.Rho0, c.Rho, c.Yield, c.K, c.B, c.P));
        File.WriteAllText(calPath, f.ToString());

        // ---------------- Part A1 scoring ----------------
        sb.AppendLine();
        sb.AppendLine("Part A1 (analytic expectations, recorded 11:10 UTC) against the calibration:");
        Func<double, int, Cal> C = (G, s) => cals.Find(q => q.G == G && q.Src == s);
        foreach (double G in Gs)
        {
            var g0 = C(G, 0); bool r0ok = G > 1 ? (g0.Rho0 >= 0.70 && g0.Rho0 <= 0.82) : (g0.Rho0 >= 0.57 && g0.Rho0 <= 0.71);
            sb.AppendLine(string.Format(IC, "  A1 G={0} GOAL |rho - rho0| = {1:F4} (<= 0.05) {2}; rho0 = {3:F4} (in {4}) {5}", G, Math.Abs(g0.Rho - g0.Rho0),
                Math.Abs(g0.Rho - g0.Rho0) <= 0.05 ? "PASS" : "FAIL", g0.Rho0, G > 1 ? "[0.70, 0.82]" : "[0.57, 0.71]", r0ok ? "PASS" : "FAIL"));
            foreach (int s in new[] { 4, 5 })
            {
                var c = C(G, s); double d = Math.Abs(c.Rho - (1 - c.Rho0));
                double a, bnd; string rng; bool ok2;
                if (s == 4 && G > 1) { ok2 = c.Rho <= 0.03; rng = "<= 0.03"; }
                else
                {
                    if (s == 4) { a = 0.38; bnd = 0.52; } else if (G > 1) { a = 0.18; bnd = 0.32; } else { a = 0.29; bnd = 0.43; }
                    ok2 = c.Rho >= a && c.Rho <= bnd; rng = string.Format(IC, "in [{0:F2}, {1:F2}]", a, bnd);
                }
                sb.AppendLine(string.Format(IC, "  A2 G={0} {1} |rho - (1 - rho0)| = {2:F4} (<= 0.05) {3}; rho = {4:F4} ({5}) {6}", G, Names[s], d, d <= 0.05 ? "PASS" : "FAIL", c.Rho, rng, ok2 ? "PASS" : "FAIL"));
            }
            var sp = C(G, 2); bool a3 = sp.Rho >= 0.47 && sp.Rho <= 0.53 && sp.Rho0 >= 0.47 && sp.Rho0 <= 0.53;
            sb.AppendLine(string.Format(IC, "  A3 G={0} SPRING rho = {1:F4}, rho0 = {2:F4} (both in [0.47, 0.53]) {3}", G, sp.Rho, sp.Rho0, a3 ? "PASS" : "FAIL"));
            var mo = C(G, 1); var de = C(G, 3);
            sb.AppendLine(string.Format(IC, "  A4 G={0} MOOD rho = {1:F4} (<= 0.25) {2}; DEVICE rho = {3:F4} (<= 0.35) {4}", G, mo.Rho, mo.Rho <= 0.25 ? "PASS" : "FAIL", de.Rho, de.Rho <= 0.35 ? "PASS" : "FAIL"));
            foreach (int s in new[] { 0, 2 })
                sb.AppendLine(string.Format(IC, "  A5 G={0} {1} K_s = {2:F3} (>= 0.85) {3}", G, Names[s], C(G, s).K, C(G, s).K >= 0.85 ? "PASS" : "FAIL"));
            foreach (int s in new[] { 1, 3 })
                sb.AppendLine(string.Format(IC, "  A5 G={0} {1} |K_s| = {2:F3} (<= 0.10) {3}", G, Names[s], Math.Abs(C(G, s).K), Math.Abs(C(G, s).K) <= 0.10 ? "PASS" : "FAIL"));
            if (G > 1)
            {
                sb.AppendLine(string.Format(IC, "  A5 G={0} DWA K_s = {1:F3} (>= 0.85) {2}", G, C(G, 4).K, C(G, 4).K >= 0.85 ? "PASS" : "FAIL"));
                sb.AppendLine(string.Format(IC, "  A5 G={0} DWB K_s = {1:F3} (in [0.5, 0.9]) {2}", G, C(G, 5).K, C(G, 5).K >= 0.5 && C(G, 5).K <= 0.9 ? "PASS" : "FAIL"));
            }
            else sb.AppendLine(string.Format(IC, "  A5 G={0} DWA K_s = {1:F3}, DWB K_s = {2:F3} (no prediction)", G, C(G, 4).K, C(G, 5).K));
            double sg = C(G, 5).Sigma; bool a6 = G > 1 ? (sg >= 0.5 && sg <= 0.8) : (sg >= 0.25 && sg <= 0.40);
            sb.AppendLine(string.Format(IC, "  A6 G={0} sigma_B = {1:F4} (in {2}) {3}", G, sg, G > 1 ? "[0.5, 0.8]" : "[0.25, 0.40]", a6 ? "PASS" : "FAIL"));
        }
        return sb.ToString();
    }
    static double Min(double[] v) { double m = double.MaxValue; foreach (var a in v) if (a < m) m = a; return m; }
    static double Max(double[] v) { double m = double.MinValue; foreach (var a in v) if (a > m) m = a; return m; }

    public static List<Cal> ReadCal(string path)
    {
        var list = new List<Cal>(); var lines = File.ReadAllLines(path);
        for (int i = 1; i < lines.Length; i++)
        {
            if (lines[i].Trim().Length == 0) continue;
            var f = lines[i].Split(',');
            list.Add(new Cal { G = double.Parse(f[0], IC), Src = Array.IndexOf(Names, f[1]), Sigma = double.Parse(f[2], IC), Rho0 = double.Parse(f[3], IC), Rho = double.Parse(f[4], IC),
                Yield = double.Parse(f[5], IC), K = double.Parse(f[6], IC), B = double.Parse(f[7], IC), P = double.Parse(f[8], IC) });
        }
        return list;
    }

    // ---------------- Part B: the rule of Part A3, applied mechanically ----------------
    public class Pred { public double G; public int Src, N; public string Kind, Name; public double P; public int Lo, Hi; }

    public static List<Pred> Predictions(List<Cal> cals)
    {
        var res = new List<Pred>();
        foreach (var c in cals)
            foreach (int N in new[] { 800, 1600 })
            {
                int n = (int)Math.Round(c.Yield * N / L);
                int kr = KRet(n), ks = KStay(n);
                double pr = TailGE(n, kr, c.Rho), ps = TailLE(n, ks, c.Rho), pn = Math.Max(0, 1 - pr - ps);
                string vName = pr >= ps && pr >= pn ? "returns" : ps >= pn ? "stays" : "neither";
                double vP = vName == "returns" ? pr : vName == "stays" ? ps : pn;
                int lo, hi; Interval(20, vP, out lo, out hi);
                res.Add(new Pred { G = c.G, Src = c.Src, N = N, Kind = "verdict", Name = vName, P = vP, Lo = lo, Hi = hi });
                string lName = null; double lP = 0;
                if (c.K >= 0.65)
                {
                    double pg = 0.95 * pr, pl = 0.95 * ps, pre = 0.95 * pn;
                    if (pg >= pl && pg >= pre) { lName = "goal"; lP = pg; } else if (pl >= pre) { lName = "landscape"; lP = pl; } else { lName = "regulated"; lP = pre; }
                }
                else if (c.K <= 0.10) { lName = "passive"; lP = 0.95 * (ps + pn); }
                if (lName != null) { Interval(20, lP, out lo, out hi); res.Add(new Pred { G = c.G, Src = c.Src, N = N, Kind = "label", Name = lName, P = lP, Lo = lo, Hi = hi }); }
            }
        return res;
    }

    public static string PartB(string calPath)
    {
        var cals = ReadCal(calPath); var preds = Predictions(cals); var sb = new StringBuilder();
        sb.AppendLine("| G | source | N | trials n | calibrated rho | K_s | verdict: predicted p, 99 % interval of 20 | label: predicted p, 99 % interval of 20 |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|");
        foreach (var c in cals)
            foreach (int N in new[] { 800, 1600 })
            {
                var v = preds.Find(q => q.G == c.G && q.Src == c.Src && q.N == N && q.Kind == "verdict");
                var l = preds.Find(q => q.G == c.G && q.Src == c.Src && q.N == N && q.Kind == "label");
                sb.AppendLine(string.Format(IC, "| {0} | {1} | {2} | {3} | {4:F3} | {5:F2} | \"{6}\" p = {7:F3}, [{8}, {9}] | {10} |",
                    c.G, Names[c.Src], N, (int)Math.Round(c.Yield * N / L), c.Rho, c.K, v.Name, v.P, v.Lo, v.Hi,
                    l == null ? "no prediction (K_s between 0.10 and 0.65)" : string.Format(IC, "\"{0}\" p = {1:F3}, [{2}, {3}]", l.Name, l.P, l.Lo, l.Hi)));
            }
        return sb.ToString();
    }

    // ---------------- main run ----------------
    class Cell { public double B, P, Rho0, Rho, K, MW = double.NaN; public int n, rev, RW = -1; public string Ver, Lab; }
    static readonly string[] LabNames = { "goal", "landscape", "regulated", "passive", "unclassified" };

    public static string Run(int seeds, string csvPrefix, string calPath, bool median)
    {
        MedianBoundary = median;
        var cals = ReadCal(calPath); var preds = Predictions(cals);
        var sb = new StringBuilder(); var all = new Dictionary<string, Cell[]>();
        sb.AppendLine("V2b-3 main run, " + (median ? "SECONDARY readout: boundary b = median of the observation phase (as first registered)" : "PRIMARY readout: boundary b = 0 (Amendment 1)") + ".");
        sb.AppendLine("Crossing pushes every 10 steps in [N, 2N), small pushes in [2N, 3N). 20 seeds per cell.");
        sb.AppendLine("Columns: correct | verdicts (returns, stays, neither) | median rho0 | median rho | median n | median K_s | K_s>=0.5 | M_W flagged | labels (goal, landscape, regulated, passive, unc)");
        foreach (double G in Gs)
        {
            Gt = G; SigB = cals.Find(q => q.G == G && q.Src == 5).Sigma; int gi = G > 1 ? 1 : 0;
            sb.AppendLine();
            sb.AppendLine(string.Format(IC, "===== G = {0} (DWB sigma = {1:F4}) =====", G, SigB));
            var csv = new StringBuilder(); csv.AppendLine("source,N,seed,b,P,rho0,n,reversed,rho,verdict,K,MW,MW_surr_ge,label");
            for (int s = 0; s < 6; s++)
            {
                sb.AppendLine(Names[s] + " (expected " + Exp[s] + ")");
                foreach (int N in Ns)
                {
                    var res = new Cell[seeds]; int src = s, NN = N;
                    Parallel.For(0, seeds, i =>
                    {
                        double[] p; double b, P; int[] pt, ps;
                        var y = Gen(src, NN, new Random(700001 * (i + 1) + 41 * NN + 13 * src + 7 * gi), out p, out b, out P, out pt, out ps);
                        int n, rev; Trials(y, p, b, pt, ps, out n, out rev);
                        var o = new Cell { B = b, P = P, Rho0 = Rho0(y, NN, b), n = n, rev = rev, Rho = n > 0 ? (double)rev / n : double.NaN, K = Ks(y, p, NN) };
                        o.Ver = Verdict(n, rev); o.Lab = Label(o.K, o.Ver);
                        if (!median && NN >= 800 && (src == 0 || src == 4 || src == 5))
                        {
                            var c = Virtualization2b.WinCols(y, 0, NN); o.MW = Virtualization2b.M2(c);
                            o.RW = Virtualization2b.RankM2(c, o.MW, new Random(810013 + 1009 * src + 7 * NN + i + 50000 * gi));
                        }
                        res[i] = o;
                    });
                    all[G + ":" + s + ":" + N] = res;
                    int ok = 0, ret = 0, sty = 0, nei = 0, comp = 0, flag = 0; var lc = new int[5];
                    var l0 = new List<double>(); var lr = new List<double>(); var ln = new List<double>(); var lk = new List<double>();
                    for (int i = 0; i < seeds; i++)
                    {
                        var o = res[i];
                        if (o.Lab == Exp[s]) ok++;
                        if (o.Ver == "returns") ret++; else if (o.Ver == "stays") sty++; else nei++;
                        if (o.K >= 0.5) comp++; if (o.RW == 0) flag++;
                        lc[Array.IndexOf(LabNames, o.Lab)]++; l0.Add(o.Rho0); if (o.n > 0) lr.Add(o.Rho); ln.Add(o.n); lk.Add(o.K);
                        csv.AppendLine(string.Format(IC, "{0},{1},{2},{3:F4},{4:F4},{5:F4},{6},{7},{8:F4},{9},{10:F4},{11:F4},{12},{13}",
                            Names[s], N, i, o.B, o.P, o.Rho0, o.n, o.rev, o.Rho, o.Ver, o.K, o.MW, o.RW, o.Lab));
                    }
                    sb.AppendLine(string.Format(IC, "  N={0,5} | {1,2}/{2} | ({3,2},{4,2},{5,2}) | rho0={6:F3} | rho={7:F3} | n={8,4} | K={9:F2} | comp {10,2} | M_W flag {11} | ({12},{13},{14},{15},{16})",
                        N, ok, seeds, ret, sty, nei, Med(l0), lr.Count > 0 ? Med(lr) : double.NaN, Med(ln), Med(lk), comp, N >= 800 && (s == 0 || s >= 4) ? flag.ToString() : "-",
                        lc[0], lc[1], lc[2], lc[3], lc[4]));
                }
            }
            if (csvPrefix != null) File.WriteAllText(csvPrefix + "_G" + G.ToString(IC) + ".csv", csv.ToString());
        }

        // ---------------- scoring ----------------
        Func<double, int, int, Cell[]> Gc = (G, s, N) => all[G + ":" + s + ":" + N];
        Func<Cell[], Func<Cell, bool>, int> Cnt = (cells, f) => { int k = 0; foreach (var o in cells) if (f(o)) k++; return k; };
        int pass = 0, fail = 0;
        Action<string, bool> Rep = (txt, ok) => { sb.AppendLine("  " + txt + " " + (ok ? "PASS" : "FAIL")); if (ok) pass++; else fail++; };
        sb.AppendLine();
        sb.AppendLine("Scoring against virtualization2b3_predictions.md, Part A2 (headline, fixed before the calibration):");
        foreach (int N in new[] { 800, 1600 })
        {
            int k0 = Cnt(Gc(1.5, 0, N), o => o.Ver == "returns"); Rep(string.Format("H1 G=1.5 N={0}: GOAL 'returns' {1}/20 (>= 18)", N, k0), k0 >= 18);
            foreach (int s in new[] { 4, 5 }) { int k = Cnt(Gc(1.5, s, N), o => o.Ver == "stays"); Rep(string.Format("H1 G=1.5 N={0}: {1} 'stays' {2}/20 (>= 18)", N, Names[s], k), k >= 18); }
        }
        foreach (int N in new[] { 800, 1600 })
            foreach (int s in new[] { 0, 4, 5 })
            {
                int k = Cnt(Gc(1.5, s, N), o => o.K >= 0.5), need = s == 5 ? 14 : 18;
                Rep(string.Format("H2 G=1.5 N={0}: {1} K_s >= 0.5 in {2}/20 (>= {3})", N, Names[s], k, need), k >= need);
            }
        if (!median)
            foreach (double G in Gs)
                foreach (int N in new[] { 800, 1600 })
                    foreach (int s in new[] { 0, 4, 5 })
                    {
                        int k = Cnt(Gc(G, s, N), o => o.RW == 0);
                        Rep(string.Format(IC, "H3 G={0} N={1}: {2} M_W flagged {3}/20 (<= 5)", G, N, Names[s], k), k <= 5);
                    }
        else sb.AppendLine("  H3 (M_W, observation phase only): identical data to the primary run; scored there.");
        foreach (double G in Gs)
            for (int s = 1; s < 6; s++)
            {
                int mx = 0, atN = 0; foreach (int N in Ns) { int k = Cnt(Gc(G, s, N), o => o.Lab == "goal"); if (k > mx) { mx = k; atN = N; } }
                int lim = (s == 4 || s == 5) ? 2 : s == 2 ? 3 : 1;
                Rep(string.Format(IC, "H4 G={0} {1}: most 'goal' in any cell {2}/20 (at N={3}) (<= {4})", G, Names[s], mx, atN, lim), mx <= lim);
            }
        {
            int a = Cnt(Gc(0.6, 0, 800), o => o.Ver == "returns"), b = Cnt(Gc(1.5, 0, 800), o => o.Ver == "returns");
            Rep(string.Format("H5 N=800: GOAL 'returns' at G=0.6 {0}/20 < at G=1.5 {1}/20", a, b), a < b);
        }
        foreach (double G in Gs)
        {
            int k2 = Cnt(Gc(G, 2, 1600), o => o.Lab == "regulated"); Rep(string.Format(IC, "H6 G={0} N=1600: SPRING 'regulated' {1}/20 (>= 17)", G, k2), k2 >= 17);
            int k1 = Cnt(Gc(G, 1, 1600), o => o.Lab == "passive"); Rep(string.Format(IC, "H6 G={0} N=1600: MOOD 'passive' {1}/20 (>= 18)", G, k1), k1 >= 18);
            int k3 = Cnt(Gc(G, 3, 1600), o => o.Lab == "passive"); Rep(string.Format(IC, "H6 G={0} N=1600: DEVICE 'passive' {1}/20 (>= 18)", G, k3), k3 >= 18);
        }
        {
            int a = Cnt(Gc(1.5, 0, 1600), o => o.Lab == "goal"), b = Cnt(Gc(1.5, 4, 1600), o => o.Lab == "landscape");
            Rep(string.Format("H7 G=1.5 N=1600: GOAL 'goal' {0}/20 (>= 16)", a), a >= 16);
            Rep(string.Format("H7 G=1.5 N=1600: DWA 'landscape' {0}/20 (>= 16)", b), b >= 16);
        }
        {
            int k = 0; foreach (double G in Gs) for (int s = 0; s < 6; s++) k += Cnt(Gc(G, s, 50), o => o.Ver != "neither");
            Rep(string.Format("H8 N=50: seeds with 'returns' or 'stays', all sources and G: {0} (= 0, by construction)", k), k == 0);
        }
        int pA = pass, fA = fail; pass = 0; fail = 0;
        if (median)
        {
            int k = Cnt(Gc(1.5, 4, 800), o => o.Ver == "stays");
            sb.AppendLine();
            sb.AppendLine("Amendment 1 prediction for this readout:");
            sb.AppendLine(string.Format("  DWA G=1.5 N=800: 'stays' {0}/20 (< 18 predicted) {1}", k, k < 18 ? "PASS" : "FAIL"));
            sb.AppendLine(string.Format("Totals: Part A2 {0} pass, {1} fail (Part B applies to the primary readout only).", pA, fA));
            return sb.ToString();
        }
        sb.AppendLine();
        sb.AppendLine("Scoring against Part B (rule of Part A3 applied to the calibration; 99 % binomial intervals):");
        foreach (var q in preds)
        {
            var cells = Gc(q.G, q.Src, q.N);
            int k = q.Kind == "verdict" ? Cnt(cells, o => o.Ver == q.Name) : Cnt(cells, o => o.Lab == q.Name);
            Rep(string.Format(IC, "B G={0} {1} N={2}: {3} '{4}' {5}/20 (p = {6:F3}, interval [{7}, {8}])", q.G, Names[q.Src], q.N, q.Kind, q.Name, k, q.P, q.Lo, q.Hi), k >= q.Lo && k <= q.Hi);
        }
        sb.AppendLine();
        sb.AppendLine(string.Format("Totals: Part A2 {0} pass, {1} fail; Part B {2} pass, {3} fail.", pA, fA, pass, fail));
        return sb.ToString();
    }
}
