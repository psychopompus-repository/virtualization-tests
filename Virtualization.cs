// Virtualization.cs - test V1 of Virtualization-thesis_2026-11-21.md
// Predictions: virtualization_predictions.md (recorded before this code).
// Usage (PowerShell):  Add-Type -Path Virtualization.cs ; [Virtualization]::RunV1(20)
using System;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;

public static class Virtualization
{
    // ---------- the entity: a council of 3 specialists over 6 hidden contexts, action as hub ----------
    static readonly double[] W = { -1.5, 0.0, 1.5 };
    const double SA = 0.5, SO = 0.5, BETA = 0.8, STAY = 0.9;

    static double Gauss(Random r)
    {
        double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }

    public static double[][] Generate(int n, Random r)
    {
        var x = new double[n][];
        int c = r.Next(6);
        for (int t = 0; t < n; t++)
        {
            if (t > 0 && r.NextDouble() >= STAY) { int nc = r.Next(5); if (nc >= c) nc++; c = nc; }
            int k = c / 2;
            double a = W[k] + SA * Gauss(r);
            double m = (c % 2 == 0) ? -1.2 : 1.2;
            double o = m + BETA * a + SO * Gauss(r);
            x[t] = new double[] { a, o };
        }
        return x;
    }

    // ---------- the learner: Gaussian HMM, full 2x2 covariance ----------
    public class Hmm
    {
        public int K;
        public double[] Pi;
        public double[,] A;
        public double[][] Mu;   // [K][2]
        public double[][] Cov;  // [K][3] = s00, s01, s11
    }

    static double LogPdf(double[] x, double[] mu, double[] cv)
    {
        double a = cv[0], b = cv[1], d = cv[2];
        double det = a * d - b * b; if (det < 1e-12) det = 1e-12;
        double dx = x[0] - mu[0], dy = x[1] - mu[1];
        double q = (d * dx * dx - 2 * b * dx * dy + a * dy * dy) / det;
        return -Math.Log(2 * Math.PI) - 0.5 * Math.Log(det) - 0.5 * q;
    }

    // E-step. Returns log-likelihood; fills gamma and xi sums if requested.
    static double EStep(Hmm h, double[][] x, double[,] gamma, double[,] xi)
    {
        int T = x.Length, K = h.K;
        var B = new double[T, K]; var off = new double[T];
        for (int t = 0; t < T; t++)
        {
            double mx = double.NegativeInfinity;
            var lp = new double[K];
            for (int j = 0; j < K; j++) { lp[j] = LogPdf(x[t], h.Mu[j], h.Cov[j]); if (lp[j] > mx) mx = lp[j]; }
            off[t] = mx;
            for (int j = 0; j < K; j++) B[t, j] = Math.Exp(lp[j] - mx);
        }
        var al = new double[T, K]; var sc = new double[T];
        double ll = 0;
        for (int t = 0; t < T; t++)
        {
            double s = 0;
            for (int j = 0; j < K; j++)
            {
                double v;
                if (t == 0) v = h.Pi[j];
                else { v = 0; for (int i = 0; i < K; i++) v += al[t - 1, i] * h.A[i, j]; }
                v *= B[t, j]; al[t, j] = v; s += v;
            }
            if (s < 1e-300) s = 1e-300;
            sc[t] = s;
            for (int j = 0; j < K; j++) al[t, j] /= s;
            ll += Math.Log(s) + off[t];
        }
        if (gamma == null) return ll;
        var be = new double[T, K];
        for (int j = 0; j < K; j++) be[T - 1, j] = 1.0;
        for (int t = T - 2; t >= 0; t--)
            for (int i = 0; i < K; i++)
            {
                double v = 0;
                for (int j = 0; j < K; j++) v += h.A[i, j] * B[t + 1, j] * be[t + 1, j];
                be[t, i] = v / sc[t + 1];
            }
        for (int t = 0; t < T; t++)
        {
            double s = 0;
            for (int i = 0; i < K; i++) { gamma[t, i] = al[t, i] * be[t, i]; s += gamma[t, i]; }
            if (s > 0) for (int i = 0; i < K; i++) gamma[t, i] /= s;
        }
        if (xi != null)
        {
            for (int i = 0; i < K; i++) for (int j = 0; j < K; j++) xi[i, j] = 0;
            for (int t = 0; t < T - 1; t++)
                for (int i = 0; i < K; i++)
                    for (int j = 0; j < K; j++)
                        xi[i, j] += al[t, i] * h.A[i, j] * B[t + 1, j] * be[t + 1, j] / sc[t + 1];
        }
        return ll;
    }

    static double[] PooledCov(double[][] x)
    {
        int T = x.Length; double m0 = 0, m1 = 0;
        for (int t = 0; t < T; t++) { m0 += x[t][0]; m1 += x[t][1]; }
        m0 /= T; m1 /= T;
        double s00 = 0, s01 = 0, s11 = 0;
        for (int t = 0; t < T; t++)
        {
            double a = x[t][0] - m0, b = x[t][1] - m1;
            s00 += a * a; s01 += a * b; s11 += b * b;
        }
        return new double[] { s00 / T + 1e-3, s01 / T, s11 / T + 1e-3 };
    }

    static Hmm Init(double[][] x, int K, Random r)
    {
        var h = new Hmm { K = K, Pi = new double[K], A = new double[K, K], Mu = new double[K][], Cov = new double[K][] };
        var pc = PooledCov(x);
        for (int j = 0; j < K; j++)
        {
            h.Pi[j] = 1.0 / K;
            var p = x[r.Next(x.Length)];
            h.Mu[j] = new double[] { p[0], p[1] };
            h.Cov[j] = (double[])pc.Clone();
            for (int i = 0; i < K; i++) h.A[j, i] = (K == 1) ? 1.0 : (i == j ? 0.8 : 0.2 / (K - 1));
        }
        return h;
    }

    public static Hmm FitOnce(double[][] x, int K, Random r, out double ll)
    {
        int T = x.Length;
        var h = Init(x, K, r);
        var g = new double[T, K]; var xi = new double[K, K];
        double prev = double.NegativeInfinity; ll = prev;
        for (int it = 0; it < 80; it++)
        {
            ll = EStep(h, x, g, xi);
            if (it > 0 && (ll - prev) / T < 1e-4) break;
            prev = ll;
            for (int j = 0; j < K; j++) h.Pi[j] = 1e-6 + g[0, j];
            double ps = 0; for (int j = 0; j < K; j++) ps += h.Pi[j];
            for (int j = 0; j < K; j++) h.Pi[j] /= ps;
            for (int i = 0; i < K; i++)
            {
                double rs = 0; for (int j = 0; j < K; j++) rs += xi[i, j] + 1e-8;
                for (int j = 0; j < K; j++) h.A[i, j] = (xi[i, j] + 1e-8) / rs;
            }
            for (int j = 0; j < K; j++)
            {
                double w = 0, m0 = 0, m1 = 0;
                for (int t = 0; t < T; t++) { w += g[t, j]; m0 += g[t, j] * x[t][0]; m1 += g[t, j] * x[t][1]; }
                if (w < 1e-3)
                {   // dead state: re-seed at a random point
                    var p = x[r.Next(T)];
                    h.Mu[j] = new double[] { p[0], p[1] }; h.Cov[j] = PooledCov(x); continue;
                }
                m0 /= w; m1 /= w;
                double s00 = 0, s01 = 0, s11 = 0;
                for (int t = 0; t < T; t++)
                {
                    double a = x[t][0] - m0, b = x[t][1] - m1;
                    s00 += g[t, j] * a * a; s01 += g[t, j] * a * b; s11 += g[t, j] * b * b;
                }
                h.Mu[j] = new double[] { m0, m1 };
                h.Cov[j] = new double[] { s00 / w + 1e-3, s01 / w, s11 / w + 1e-3 };
            }
        }
        ll = EStep(h, x, null, null);
        return h;
    }

    public static Hmm Fit(double[][] x, int K, int restarts, Random r, out double ll)
    {
        Hmm best = null; ll = double.NegativeInfinity;
        for (int s = 0; s < restarts; s++)
        {
            double l; var h = FitOnce(x, K, r, out l);
            if (l > ll) { ll = l; best = h; }
        }
        return best;
    }

    static double[] Occupancy(Hmm h, double[][] x)
    {
        var g = new double[x.Length, h.K];
        EStep(h, x, g, null);
        var occ = new double[h.K];
        for (int t = 0; t < x.Length; t++) for (int j = 0; j < h.K; j++) occ[j] += g[t, j];
        for (int j = 0; j < h.K; j++) occ[j] /= x.Length;
        return occ;
    }

    static int Specialists(Hmm h, double[] occ)
    {
        var ms = new List<double>();
        for (int j = 0; j < h.K; j++) if (occ[j] >= 0.02) ms.Add(h.Mu[j][0]);
        ms.Sort();
        if (ms.Count == 0) return 0;
        int n = 1;
        for (int i = 1; i < ms.Count; i++) if (ms[i] - ms[i - 1] >= 0.75) n++;
        return n;
    }

    static bool HubRecovered(Hmm h, double[] occ, out double minB, out double maxB)
    {
        bool ok = true; minB = double.PositiveInfinity; maxB = double.NegativeInfinity;
        for (int j = 0; j < h.K; j++)
        {
            if (occ[j] < 0.02) continue;
            double b = h.Cov[j][1] / h.Cov[j][0];
            if (b < minB) minB = b; if (b > maxB) maxB = b;
            if (b < 0.5 || b > 1.1) ok = false;
        }
        return ok;
    }

    static double Median(List<double> v) { v.Sort(); int n = v.Count; return n % 2 == 1 ? v[n / 2] : 0.5 * (v[n / 2 - 1] + v[n / 2]); }

    public static string RunV1(int seeds)
    {
        int[] Ns = { 25, 50, 100, 200, 400, 800, 1600, 3200 };
        const int KMAX = 8, RESTARTS = 3;
        var sb = new StringBuilder();
        sb.AppendLine("V1: resolution of a virtualization vs data. Entity: 3 specialists x 2 contexts, action hub beta=0.8.");
        sb.AppendLine("Selection by held-out log-likelihood on an independent sequence of equal length; BIC reported alongside.");
        sb.AppendLine("N | k* median [dist 1..8] | k*BIC median | specialists median, frac==3 | hub recovered (selected) | hub recovered (k=1 model) | beta range k=1 | cost nats/step median");
        foreach (int N in Ns)
        {
            var kSel = new int[seeds]; var kBic = new int[seeds]; var spec = new int[seeds];
            var hub = new bool[seeds]; var hub1 = new bool[seeds]; var cost = new double[seeds];
            var b1lo = new double[seeds]; var b1hi = new double[seeds];
            int NN = N;
            Parallel.For(0, seeds, s =>
            {
                var r = new Random(7919 * (s + 1) + NN);
                var tr = Generate(NN, r); var te = Generate(NN, r);
                double bestTe = double.NegativeInfinity, bestBic = double.PositiveInfinity, te1 = 0;
                Hmm bestH = null, h1 = null; int kb = 1, kbic = 1;
                for (int K = 1; K <= KMAX; K++)
                {
                    if (K * (K + 4) > NN) break; // fewer data points than parameters: skip
                    double ltr; var h = Fit(tr, K, RESTARTS, r, out ltr);
                    double lte = EStep(h, te, null, null);
                    int p = (K - 1) + K * (K - 1) + 5 * K;
                    double bic = -2 * ltr + p * Math.Log(NN);
                    if (K == 1) { h1 = h; te1 = lte; }
                    if (lte > bestTe) { bestTe = lte; bestH = h; kb = K; }
                    if (bic < bestBic) { bestBic = bic; kbic = K; }
                }
                var occ = Occupancy(bestH, tr);
                kSel[s] = kb; kBic[s] = kbic; spec[s] = Specialists(bestH, occ);
                double lo, hi;
                hub[s] = HubRecovered(bestH, occ, out lo, out hi);
                hub1[s] = HubRecovered(h1, new double[] { 1.0 }, out lo, out hi);
                b1lo[s] = lo; b1hi[s] = hi;
                cost[s] = (bestTe - te1) / NN;
            });
            var dist = new int[KMAX + 1]; foreach (int k in kSel) dist[k]++;
            var lk = new List<double>(); foreach (int k in kSel) lk.Add(k);
            var lb = new List<double>(); foreach (int k in kBic) lb.Add(k);
            var ls = new List<double>(); int s3 = 0; foreach (int v in spec) { ls.Add(v); if (v == 3) s3++; }
            int hr = 0, hr1 = 0; foreach (bool b in hub) if (b) hr++; foreach (bool b in hub1) if (b) hr1++;
            var lc = new List<double>(cost);
            double blo = double.PositiveInfinity, bhi = double.NegativeInfinity;
            for (int s = 0; s < seeds; s++) { blo = Math.Min(blo, b1lo[s]); bhi = Math.Max(bhi, b1hi[s]); }
            var d = new StringBuilder(); for (int k = 1; k <= KMAX; k++) d.Append(dist[k]).Append(k < KMAX ? " " : "");
            sb.AppendLine(string.Format("{0,5} | {1,4} [{2}] | {3,4} | {4,4}, {5}/{6} | {7}/{6} | {8}/{6} | {9:F2}..{10:F2} | {11:F3}",
                N, Median(lk), d, Median(lb), Median(ls), s3, seeds, hr, hr1, blo, bhi, Median(lc)));
        }
        return sb.ToString();
    }
}
