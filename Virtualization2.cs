// Virtualization2.cs - test V2 of Virtualization-thesis_2026-11-21.md
// Predictions: virtualization2_predictions.md (recorded before this code).
// Usage (PowerShell):  Add-Type -Path Virtualization2.cs ; [Virtualization2]::RunV2(20)
using System;
using System.Text;
using System.Threading.Tasks;
using System.Collections.Generic;

public static class Virtualization2
{
    public static readonly string[] Sources = { "SELF", "TOOL", "AGENT", "DEVICE", "MIXED", "STICKY" };
    public static readonly string[] Expected = { "extension", "extension", "agent", "device", "mixed", "agent" };
    static readonly double[] W = { -1.5, 0.0, 1.5 };
    const int D = 3;

    static double Gauss(Random r)
    {
        double u1 = 1.0 - r.NextDouble(), u2 = r.NextDouble();
        return Math.Sqrt(-2.0 * Math.Log(u1)) * Math.Cos(2.0 * Math.PI * u2);
    }

    // World parameters. Defaults = V2 (registered in virtualization2_predictions.md).
    // V2R (virtualization2R_predictions.md) changes them via UseV2R(); the learner and readout never change.
    public static double Beta = 0.8, SdO = 0.5, Moff = 1.2, SelfSd = 0.2, ToolG = 0.8, ToolSd = 0.4,
        WScale = 1.5, AgentSd = 0.5, DevSd = 0.8, MixG = 0.8, MixH = 1.0, MixSd = 0.3, StickH = 1.0, StickSd = 0.5;
    public static int SeedSalt = 0;
    // V2E (2026-11-22) adds source 6, SYMTOOL: y1 = u^2 - 1 + SymSd*noise. Sources 0-5 are unchanged.
    public static double SymSd = 0.2;

    public static void UseV2R()
    {
        Beta = 0.6; SdO = 0.6; Moff = 1.0; SelfSd = 0.3; ToolG = 0.65; ToolSd = 0.45;
        WScale = 1.0; AgentSd = 0.45; DevSd = 1.0; MixG = 0.7; MixH = 0.8; MixSd = 0.35; StickH = 0.8; StickSd = 0.45;
        SeedSalt = 5003;
    }

    // x_t = (u, y1, y2)
    public static double[][] Generate(int src, int n, Random r)
    {
        var x = new double[n][];
        int c = r.Next(6), z = r.Next(2);
        for (int t = 0; t < n; t++)
        {
            if (t > 0 && r.NextDouble() >= 0.9) { int nc = r.Next(5); if (nc >= c) nc++; c = nc; }
            if (t > 0 && r.NextDouble() >= 0.97) z = 1 - z;
            double u = Gauss(r), y1;
            double s = z == 0 ? -1.0 : 1.0;
            switch (src)
            {
                case 0: y1 = u + SelfSd * Gauss(r); break;                          // SELF
                case 1: y1 = ToolG * u + ToolSd * Gauss(r); break;                  // TOOL
                case 2: y1 = WScale * (c / 2 - 1) + AgentSd * Gauss(r); break;      // AGENT: w = (-1,0,1)*WScale
                case 3: y1 = DevSd * Gauss(r); break;                               // DEVICE
                case 4: y1 = MixG * u + MixH * s + MixSd * Gauss(r); break;         // MIXED
                case 6: y1 = (u * u - 1.0) + SymSd * Gauss(r); break;               // SYMTOOL (V2E)
                default: y1 = StickH * s + StickSd * Gauss(r); break;               // STICKY DEVICE
            }
            double m = (c % 2 == 0) ? -Moff : Moff;
            double y2 = m + Beta * y1 + SdO * Gauss(r);
            x[t] = new double[] { u, y1, y2 };
        }
        return x;
    }

    // ---------- Gaussian HMM, full DxD covariance ----------
    public class Hmm { public int K; public double[] Pi; public double[,] A; public double[][] Mu; public double[][,] Cov; }

    // Cholesky-based log pdf; returns -inf-safe value
    static double LogPdf(double[] x, double[] mu, double[,] S)
    {
        var L = new double[D, D];
        for (int i = 0; i < D; i++)
            for (int j = 0; j <= i; j++)
            {
                double s = S[i, j];
                for (int k = 0; k < j; k++) s -= L[i, k] * L[j, k];
                if (i == j) L[i, i] = Math.Sqrt(Math.Max(s, 1e-10));
                else L[i, j] = s / L[j, j];
            }
        var y = new double[D]; double q = 0, logdet = 0;
        for (int i = 0; i < D; i++)
        {
            double s = x[i] - mu[i];
            for (int k = 0; k < i; k++) s -= L[i, k] * y[k];
            y[i] = s / L[i, i]; q += y[i] * y[i]; logdet += 2 * Math.Log(L[i, i]);
        }
        return -0.5 * D * Math.Log(2 * Math.PI) - 0.5 * logdet - 0.5 * q;
    }

    static double EStep(Hmm h, double[][] x, double[,] gamma, double[,] xi)
    {
        int T = x.Length, K = h.K;
        var B = new double[T, K]; var off = new double[T]; var lp = new double[K];
        for (int t = 0; t < T; t++)
        {
            double mx = double.NegativeInfinity;
            for (int j = 0; j < K; j++) { lp[j] = LogPdf(x[t], h.Mu[j], h.Cov[j]); if (lp[j] > mx) mx = lp[j]; }
            off[t] = mx;
            for (int j = 0; j < K; j++) B[t, j] = Math.Exp(lp[j] - mx);
        }
        var al = new double[T, K]; var sc = new double[T]; double ll = 0;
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
                {
                    double ai = al[t, i] / sc[t + 1];
                    for (int j = 0; j < K; j++) xi[i, j] += ai * h.A[i, j] * B[t + 1, j] * be[t + 1, j];
                }
        }
        return ll;
    }

    static double[,] WeightedCov(double[][] x, double[,] g, int j, double[] mu, out double w)
    {
        int T = x.Length; w = 0;
        var S = new double[D, D];
        for (int t = 0; t < T; t++)
        {
            double gt = g == null ? 1.0 : g[t, j]; w += gt;
            for (int a = 0; a < D; a++) for (int b = 0; b <= a; b++) S[a, b] += gt * (x[t][a] - mu[a]) * (x[t][b] - mu[b]);
        }
        for (int a = 0; a < D; a++) for (int b = 0; b <= a; b++) { S[a, b] /= Math.Max(w, 1e-12); S[b, a] = S[a, b]; }
        for (int a = 0; a < D; a++) S[a, a] += 1e-3;
        return S;
    }

    static double[] Mean(double[][] x)
    {
        var m = new double[D];
        foreach (var p in x) for (int a = 0; a < D; a++) m[a] += p[a];
        for (int a = 0; a < D; a++) m[a] /= x.Length;
        return m;
    }

    static Hmm Init(double[][] x, int K, Random r)
    {
        double w; var pc = WeightedCov(x, null, 0, Mean(x), out w);
        var h = new Hmm { K = K, Pi = new double[K], A = new double[K, K], Mu = new double[K][], Cov = new double[K][,] };
        for (int j = 0; j < K; j++)
        {
            h.Pi[j] = 1.0 / K;
            h.Mu[j] = (double[])x[r.Next(x.Length)].Clone();
            h.Cov[j] = (double[,])pc.Clone();
            for (int i = 0; i < K; i++) h.A[j, i] = (K == 1) ? 1.0 : (i == j ? 0.8 : 0.2 / (K - 1));
        }
        return h;
    }

    static Hmm FitOnce(double[][] x, int K, Random r, out double ll)
    {
        int T = x.Length; var h = Init(x, K, r);
        var g = new double[T, K]; var xi = new double[K, K];
        double prev = double.NegativeInfinity; ll = prev;
        for (int it = 0; it < 80; it++)
        {
            ll = EStep(h, x, g, xi);
            if (it > 0 && (ll - prev) / T < 1e-4) break;
            prev = ll;
            double ps = 0;
            for (int j = 0; j < K; j++) { h.Pi[j] = 1e-6 + g[0, j]; ps += h.Pi[j]; }
            for (int j = 0; j < K; j++) h.Pi[j] /= ps;
            for (int i = 0; i < K; i++)
            {
                double rs = 0; for (int j = 0; j < K; j++) rs += xi[i, j] + 1e-8;
                for (int j = 0; j < K; j++) h.A[i, j] = (xi[i, j] + 1e-8) / rs;
            }
            for (int j = 0; j < K; j++)
            {
                var mu = new double[D]; double w = 0;
                for (int t = 0; t < T; t++) { w += g[t, j]; for (int a = 0; a < D; a++) mu[a] += g[t, j] * x[t][a]; }
                if (w < 1e-3)
                {
                    double ww; h.Mu[j] = (double[])x[r.Next(T)].Clone(); h.Cov[j] = WeightedCov(x, null, 0, Mean(x), out ww); continue;
                }
                for (int a = 0; a < D; a++) mu[a] /= w;
                double w2; h.Mu[j] = mu; h.Cov[j] = WeightedCov(x, g, j, mu, out w2);
            }
        }
        ll = EStep(h, x, null, null);
        return h;
    }

    static Hmm Fit(double[][] x, int K, int restarts, Random r, out double ll)
    {
        Hmm best = null; ll = double.NegativeInfinity;
        for (int s = 0; s < restarts; s++) { double l; var h = FitOnce(x, K, r, out l); if (l > ll) { ll = l; best = h; } }
        return best;
    }

    // ---------- readout: hub test on V(e) ----------
    public class Readout { public int K; public double R2u; public int L; public bool Coverage; public string Label; }

    static Readout Read(Hmm h, double[][] x)
    {
        var g = new double[x.Length, h.K]; EStep(h, x, g, null);
        var occ = new double[h.K];
        for (int t = 0; t < x.Length; t++) for (int j = 0; j < h.K; j++) occ[j] += g[t, j];
        for (int j = 0; j < h.K; j++) occ[j] /= x.Length;
        double r2 = 0, wsum = 0; bool cov = true; var ms = new List<double>();
        for (int j = 0; j < h.K; j++)
        {
            if (occ[j] < 0.02) continue;
            var S = h.Cov[j];
            r2 += occ[j] * S[0, 1] * S[0, 1] / (S[0, 0] * S[1, 1]); wsum += occ[j];
            double slope = S[1, 2] / S[1, 1];
            if (slope < 0.4 || slope > 1.2) cov = false;
            ms.Add(h.Mu[j][1]);
        }
        r2 /= wsum; ms.Sort();
        int L = ms.Count == 0 ? 0 : 1;
        for (int i = 1; i < ms.Count; i++) if (ms[i] - ms[i - 1] >= 0.75) L++;
        string lab = "unclassified";
        if (r2 >= 0.5) lab = L == 1 ? "extension" : "mixed";
        else if (r2 < 0.2) lab = L == 1 ? "device" : "agent";
        return new Readout { K = h.K, R2u = r2, L = L, Coverage = cov, Label = lab };
    }

    public static Readout Virtualize(int src, int N, int seed)
    {
        var r = new Random(104729 * (seed + 1) + 31 * N + src + SeedSalt * 7919);
        var tr = Generate(src, N, r); var te = Generate(src, N, r);
        double best = double.NegativeInfinity; Hmm bh = null;
        for (int K = 1; K <= 12; K++)
        {
            if (K * K + 8 * K - 1 > N) break;
            double ltr; var h = Fit(tr, K, 3, r, out ltr);
            double lte = EStep(h, te, null, null);
            if (lte > best) { best = lte; bh = h; }
        }
        return Read(bh, tr);
    }

    public static string RunV2(int seeds) { return RunNs(seeds, new int[] { 50, 100, 200, 400, 800, 1600 }); }

    public static string RunV2R(int seeds) { UseV2R(); return "V2R (changed world, frozen learner and readout)\n" + RunNs(seeds, new int[] { 200, 800, 1600 }); }

    static string RunNs(int seeds, int[] Ns)
    {
        var sb = new StringBuilder();
        sb.AppendLine("V2: one learner, one readout, six sources. Cells: correct/seeds | median k* | median R2u | median L | coverage/seeds | label counts (ext,mix,agt,dev,unc)");
        var r2Self = new Dictionary<int, double[]>(); var r2Tool = new Dictionary<int, double[]>();
        for (int s = 0; s < Sources.Length; s++)
        {
            sb.AppendLine(Sources[s] + " (expected " + Expected[s] + ")");
            foreach (int N in Ns)
            {
                var res = new Readout[seeds]; int src = s, NN = N;
                Parallel.For(0, seeds, i => { res[i] = Virtualize(src, NN, i); });
                int ok = 0, cv = 0, ext = 0, mix = 0, agt = 0, dev = 0, unc = 0;
                var ks = new List<double>(); var rs = new List<double>(); var ls = new List<double>();
                var r2arr = new double[seeds];
                for (int i = 0; i < seeds; i++)
                {
                    var o = res[i];
                    if (o.Label == Expected[s]) ok++;
                    if (o.Coverage) cv++;
                    switch (o.Label) { case "extension": ext++; break; case "mixed": mix++; break; case "agent": agt++; break; case "device": dev++; break; default: unc++; break; }
                    ks.Add(o.K); rs.Add(o.R2u); ls.Add(o.L); r2arr[i] = o.R2u;
                }
                if (s == 0) r2Self[N] = r2arr; if (s == 1) r2Tool[N] = r2arr;
                sb.AppendLine(string.Format("  N={0,5} | {1,2}/{2} | k*={3,4} | R2u={4:F2} | L={5} | cov {6,2}/{2} | ({7},{8},{9},{10},{11})",
                    N, ok, seeds, Med(ks), Med(rs), Med(ls), cv, ext, mix, agt, dev, unc));
            }
        }
        sb.AppendLine("V2.3 paired R2u(SELF) > R2u(TOOL):");
        foreach (int N in Ns)
        {
            int c = 0; for (int i = 0; i < seeds; i++) if (r2Self[N][i] > r2Tool[N][i]) c++;
            sb.AppendLine(string.Format("  N={0,5}: {1}/{2}", N, c, seeds));
        }
        return sb.ToString();
    }

    static double Med(List<double> v) { v.Sort(); int n = v.Count; return n % 2 == 1 ? v[n / 2] : 0.5 * (v[n / 2 - 1] + v[n / 2]); }
}
