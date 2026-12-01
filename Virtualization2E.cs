// Virtualization2E.cs - test V2E: V2's readout recomputed without a model, by k-nearest-neighbour
// information estimates (KSG, conditional form), on exactly the data V2's HMM sees.
// Predictions: virtualization2E_predictions.md (recorded 2026-11-22 04:20 UTC, before this code).
// Usage (PowerShell, from this folder):
//   Add-Type -Path @("Virtualization2.cs","Virtualization2E.cs")
//   [Virtualization2E]::Validate()                         # estimator checks on known answers (E1), SYMTOOL integral
//   [Virtualization2E]::Run(20, "virtualization2E_perseed.csv")   # main run (about 15-20 min)
using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Threading.Tasks;

public static class Virtualization2E
{
    public const int Kn = 4;          // KSG neighbours
    public const int Surr = 49;       // surrogates for the own-memory test (p <= 0.02)
    public static readonly double CHi = 0.5 * Math.Log(2.0);    // R2 = 0.5
    public static readonly double CLo = -0.5 * Math.Log(0.8);   // R2 = 0.2
    public static readonly string[] Names = { "SELF", "TOOL", "AGENT", "DEVICE", "MIXED", "STICKY", "SYMTOOL" };
    public static readonly string[] Exp = { "extension", "extension", "agent", "device", "mixed", "agent", "extension" };
    static readonly int[] Ns = { 50, 100, 200, 400, 800, 1600 };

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

    // lag-1 columns from x_t = (u, y1, y2): 0 = u_t, 1 = y1_t, 2 = y1_{t-1}, 3 = u_{t-1}; each z-scored
    public static double[][] Lag1(double[][] x)
    {
        int n = x.Length - 1; var c = new double[4][];
        for (int a = 0; a < 4; a++) c[a] = new double[n];
        for (int t = 1; t < x.Length; t++) { c[0][t - 1] = x[t][0]; c[1][t - 1] = x[t][1]; c[2][t - 1] = x[t - 1][1]; c[3][t - 1] = x[t - 1][0]; }
        for (int a = 0; a < 4; a++) ZScore(c[a]);
        return c;
    }

    // KSG conditional mutual information (Frenzel-Pompe form), max-norm, k = Kn.
    // C = I(c0 ; c1 | c2,c3)   M = I(c1 ; c2,c3 | c0)   - both from one joint 4-D neighbour pass.
    public static void CM(double[] c0, double[] c1, double[] c2, double[] c3, out double C, out double M)
    {
        int n = c0.Length; var eps = new double[n]; var best = new double[Kn];
        for (int i = 0; i < n; i++)
        {
            for (int q = 0; q < Kn; q++) best[q] = double.MaxValue;
            double a0 = c0[i], a1 = c1[i], a2 = c2[i], a3 = c3[i];
            for (int j = 0; j < n; j++)
            {
                if (j == i) continue;
                double d = Math.Abs(a0 - c0[j]), e = Math.Abs(a1 - c1[j]); if (e > d) d = e;
                e = Math.Abs(a2 - c2[j]); if (e > d) d = e;
                e = Math.Abs(a3 - c3[j]); if (e > d) d = e;
                if (d < best[Kn - 1]) { int q = Kn - 1; while (q > 0 && best[q - 1] > d) { best[q] = best[q - 1]; q--; } best[q] = d; }
            }
            eps[i] = best[Kn - 1];
        }
        double sC = 0, sM = 0;
        for (int i = 0; i < n; i++)
        {
            int n023 = 0, n123 = 0, n23 = 0, n01 = 0, n0 = 0; double ei = eps[i];
            double a0 = c0[i], a1 = c1[i], a2 = c2[i], a3 = c3[i];
            for (int j = 0; j < n; j++)
            {
                if (j == i) continue;
                double d0 = Math.Abs(a0 - c0[j]), d1 = Math.Abs(a1 - c1[j]);
                double d2 = Math.Abs(a2 - c2[j]), d3 = Math.Abs(a3 - c3[j]);
                double d23 = d2 > d3 ? d2 : d3;
                if (d23 < ei) { n23++; if (d0 < ei) n023++; if (d1 < ei) n123++; }
                if (d0 < ei) { n0++; if (d1 < ei) n01++; }
            }
            sC += psiTab[n023 + 1] + psiTab[n123 + 1] - psiTab[n23 + 1];
            sM += psiTab[n01 + 1] + psiTab[n023 + 1] - psiTab[n0 + 1];
        }
        C = psiTab[Kn] - sC / n; M = psiTab[Kn] - sM / n;
    }

    // own-memory surrogate test: permute the past block (c2,c3) jointly against (c0,c1); returns how many surrogates reach M
    public static int SurrogateRank(double[][] c, double M, Random r)
    {
        int n = c[0].Length, ge = 0; var idx = new int[n]; var s2 = new double[n]; var s3 = new double[n];
        for (int s = 0; s < Surr; s++)
        {
            for (int i = 0; i < n; i++) idx[i] = i;
            for (int i = n - 1; i > 0; i--) { int j = r.Next(i + 1); int t = idx[i]; idx[i] = idx[j]; idx[j] = t; }
            for (int i = 0; i < n; i++) { s2[i] = c[2][idx[i]]; s3[i] = c[3][idx[i]]; }
            double Cs, Ms; CM(c[0], c[1], s2, s3, out Cs, out Ms);
            if (Ms >= M) ge++;
        }
        return ge;
    }

    public static string Label(double C, bool own)
    {
        if (C >= CHi) return own ? "mixed" : "extension";
        if (C < CLo) return own ? "agent" : "device";
        return "unclassified";
    }

    static double LinR2(double[][] x)
    {
        int n = x.Length; double mu = 0, my = 0;
        foreach (var p in x) { mu += p[0]; my += p[1]; } mu /= n; my /= n;
        double suu = 0, syy = 0, suy = 0;
        foreach (var p in x) { suu += (p[0] - mu) * (p[0] - mu); syy += (p[1] - my) * (p[1] - my); suy += (p[0] - mu) * (p[1] - my); }
        return suy * suy / (suu * syy);
    }

    static double Med(List<double> v) { var w = new List<double>(v); w.Sort(); int n = w.Count; return n % 2 == 1 ? w[n / 2] : 0.5 * (w[n / 2 - 1] + w[n / 2]); }

    // ---------------- E1: estimator on known answers, and the SYMTOOL integral ----------------
    public static double SymtoolMI(double sd)
    {
        // y = u^2 - 1 + sd*e. p(y) = Int phi(w) phi_sd(y + 1 - w^2) dw;  I(u;y) = h(y) - h(sd*e)
        double dw = 0.0005, dy = 0.005, h = 0, mass = 0;
        for (double y = -1.0 - 8 * sd; y <= 40; y += dy)
        {
            double p = 0;
            for (double w = -7; w <= 7; w += dw)
            {
                double z = (y + 1 - w * w) / sd;
                if (z > 9 || z < -9) continue;
                p += Math.Exp(-0.5 * w * w) * Math.Exp(-0.5 * z * z);
            }
            p *= dw / (2 * Math.PI * sd);
            if (p > 0) { h -= p * Math.Log(p) * dy; mass += p * dy; }
        }
        double hn = 0.5 * Math.Log(2 * Math.PI * Math.E * sd * sd);
        return h - hn + 0 * mass;
    }

    public static string Validate()
    {
        var sb = new StringBuilder();
        sb.AppendLine("V2E validation (E1): KSG k=" + Kn + ", 20 repetitions per cell, median [min..max]");
        var cases = new[] { "A: C=0.830 (rho 0.9), M=0", "B: C=1.614 (rho 0.98), M=0", "C: C=0, M=0.337 (rho 0.7)", "D: null, C=M=0", "E: common cause, C=0 (unconditional MI 0.264)" };
        double[] trueC = { -0.5 * Math.Log(1 - 0.81), -0.5 * Math.Log(1 - 0.9604), 0, 0, 0 };
        double[] trueM = { 0, 0, -0.5 * Math.Log(1 - 0.49), 0, double.NaN };
        foreach (int N in new[] { 200, 800, 1600 })
        {
            for (int cs = 0; cs < 5; cs++)
            {
                var Cs = new double[20]; var Mm = new double[20]; int CS = cs, NN = N;
                Parallel.For(0, 20, rep =>
                {
                    var r = new Random(90001 + 1000 * CS + 7 * NN + rep);
                    var c = new double[4][]; for (int a = 0; a < 4; a++) c[a] = new double[NN];
                    for (int i = 0; i < NN; i++)
                    {
                        double g0 = Gauss(r), g1 = Gauss(r), g2 = Gauss(r), g3 = Gauss(r);
                        switch (CS)
                        {
                            case 0: c[0][i] = g0; c[1][i] = 0.9 * g0 + Math.Sqrt(1 - 0.81) * g1; c[2][i] = g2; c[3][i] = g3; break;
                            case 1: c[0][i] = g0; c[1][i] = 0.98 * g0 + Math.Sqrt(1 - 0.9604) * g1; c[2][i] = g2; c[3][i] = g3; break;
                            case 2: c[0][i] = g0; c[2][i] = g2; c[1][i] = 0.7 * g2 + Math.Sqrt(1 - 0.49) * g1; c[3][i] = g3; break;
                            case 3: c[0][i] = g0; c[1][i] = g1; c[2][i] = g2; c[3][i] = g3; break;
                            default: c[2][i] = g2; c[0][i] = 0.8 * g2 + 0.6 * g0; c[1][i] = 0.8 * g2 + 0.6 * g1; c[3][i] = g3; break;
                        }
                    }
                    for (int a = 0; a < 4; a++) ZScore(c[a]);
                    double C, M; CM(c[0], c[1], c[2], c[3], out C, out M); Cs[rep] = C; Mm[rep] = M;
                });
                var lc = new List<double>(Cs); var lm = new List<double>(Mm); lc.Sort(); lm.Sort();
                string okC = Math.Abs(Med(lc) - trueC[cs]) <= 0.08 ? "ok" : "MISS";
                string okM = double.IsNaN(trueM[cs]) ? "--" : (Math.Abs(Med(lm) - trueM[cs]) <= 0.08 ? "ok" : "MISS");
                sb.AppendLine(string.Format("  N={0,5} {1,-46} C {2:F3} [{3:F3}..{4:F3}] {5} | M {6:F3} [{7:F3}..{8:F3}] {9}",
                    N, cases[cs], Med(lc), lc[0], lc[19], okC, Med(lm), lm[0], lm[19], okM));
            }
        }
        // surrogate false-positive rate on the null, N = 200, 100 repetitions
        int fp = 0; object lk = new object();
        Parallel.For(0, 100, rep =>
        {
            var r = new Random(55001 + rep); int NN = 200;
            var c = new double[4][]; for (int a = 0; a < 4; a++) { c[a] = new double[NN]; for (int i = 0; i < NN; i++) c[a][i] = Gauss(r); ZScore(c[a]); }
            double C, M; CM(c[0], c[1], c[2], c[3], out C, out M);
            int ge = SurrogateRank(c, M, new Random(66001 + rep));
            if (ge == 0) lock (lk) fp++;
        });
        sb.AppendLine(string.Format("  surrogate test on the null, N=200: {0}/100 false positives (E1b: <= 5)", fp));
        sb.AppendLine(string.Format("  SYMTOOL I(u; u^2-1+0.2e) by numerical integration: {0:F4} nats (lower bound 0.974)", SymtoolMI(0.2)));
        sb.AppendLine(string.Format("  analytic C_within: SELF {0:F3}, TOOL {1:F3}, MIXED {2:F3}",
            -0.5 * Math.Log(1 - 1 / 1.04), -0.5 * Math.Log(1 - 0.8), -0.5 * Math.Log(1 - 0.64 / 0.73)));
        return sb.ToString();
    }

    // ---------------- main run ----------------
    class Cell { public double C, M, LinR2, R2u; public int Rank, L; public string LabMF, LabHMM; }

    public static string Run(int seeds, string csvPath)
    {
        var sb = new StringBuilder(); var csv = new StringBuilder();
        csv.AppendLine("source,N,seed,C,M,surrogates_ge,label_modelfree,linR2,R2u_hmm,L_hmm,label_hmm");
        sb.AppendLine("V2E: model-free readout (C, M by KSG k=4, lag 1) vs V2's HMM readout, same data. 20 seeds per cell.");
        sb.AppendLine("Columns: MF correct | median C | median M | own-states seeds | MF labels (ext,mix,agt,dev,unc) || HMM correct | median R2u | HMM labels (ext,mix,agt,dev,unc) | median linR2");
        var all = new Dictionary<string, Cell[]>();
        for (int s = 0; s < Names.Length; s++)
        {
            sb.AppendLine(Names[s] + " (expected " + Exp[s] + ")");
            foreach (int N in Ns)
            {
                var res = new Cell[seeds]; int src = s, NN = N;
                Parallel.For(0, seeds, i =>
                {
                    var r = new Random(104729 * (i + 1) + 31 * NN + src + Virtualization2.SeedSalt * 7919);
                    var tr = Virtualization2.Generate(src, NN, r);      // the same training sequence V2's Virtualize builds first
                    var c = Lag1(tr);
                    double C, M; CM(c[0], c[1], c[2], c[3], out C, out M);
                    int ge = SurrogateRank(c, M, new Random(7777 + 1000003 * src + 9973 * NN + i));
                    var ro = Virtualization2.Virtualize(src, NN, i);
                    res[i] = new Cell { C = C, M = M, Rank = ge, LinR2 = LinR2(tr), LabMF = Label(C, ge == 0), R2u = ro.R2u, L = ro.L, LabHMM = ro.Label };
                });
                all[s + ":" + N] = res;
                int okM = 0, okH = 0, own = 0; var mf = new int[5]; var hm = new int[5];
                var lc = new List<double>(); var lm = new List<double>(); var lr = new List<double>(); var ll = new List<double>();
                for (int i = 0; i < seeds; i++)
                {
                    var o = res[i];
                    if (o.LabMF == Exp[s]) okM++; if (o.LabHMM == Exp[s]) okH++; if (o.Rank == 0) own++;
                    mf[Idx(o.LabMF)]++; hm[Idx(o.LabHMM)]++;
                    lc.Add(o.C); lm.Add(o.M); lr.Add(o.R2u); ll.Add(o.LinR2);
                    csv.AppendLine(string.Format(System.Globalization.CultureInfo.InvariantCulture, "{0},{1},{2},{3:F4},{4:F4},{5},{6},{7:F4},{8:F4},{9},{10}",
                        Names[s], N, i, o.C, o.M, o.Rank, o.LabMF, o.LinR2, o.R2u, o.L, o.LabHMM));
                }
                sb.AppendLine(string.Format("  N={0,5} | MF {1,2}/{2} | C={3:F3} | M={4:F3} | own {5,2}/{2} | ({6},{7},{8},{9},{10}) || HMM {11,2}/{2} | R2u={12:F2} | ({13},{14},{15},{16},{17}) | linR2={18:F3}",
                    N, okM, seeds, Med(lc), Med(lm), own, mf[0], mf[1], mf[2], mf[3], mf[4], okH, Med(lr), hm[0], hm[1], hm[2], hm[3], hm[4], Med(ll)));
            }
        }
        if (csvPath != null) File.WriteAllText(csvPath, csv.ToString());

        // ---- automatic scoring of the registered predictions ----
        sb.AppendLine();
        sb.AppendLine("Scoring against virtualization2E_predictions.md:");
        Func<int, int, Cell[]> G = (s, N) => all[s + ":" + N];
        Func<Cell[], string, int> CountMF = (cells, lab) => { int k = 0; foreach (var o in cells) if (o.LabMF == lab) k++; return k; };
        Func<Cell[], string, int> CountH = (cells, lab) => { int k = 0; foreach (var o in cells) if (o.LabHMM == lab) k++; return k; };
        Func<Cell[], double> MedC = cells => { var l = new List<double>(); foreach (var o in cells) l.Add(o.C); return Med(l); };

        double cs = MedC(G(0, 1600)), ct = MedC(G(1, 1600)), cm = MedC(G(4, 1600));
        sb.AppendLine(string.Format("  E2a SELF median C at 1600 = {0:F3} (target 1.629 +-0.10) {1}; TOOL = {2:F3} (0.805 +-0.10) {3}",
            cs, Math.Abs(cs - 1.629) <= 0.10 ? "PASS" : "FAIL", ct, Math.Abs(ct - 0.805) <= 0.10 ? "PASS" : "FAIL"));
        sb.AppendLine(string.Format("  E2b MIXED median C at 1600 = {0:F3} (in [0.85, 1.10]) {1}", cm, cm >= 0.85 && cm <= 1.10 ? "PASS" : "FAIL"));
        foreach (int s in new[] { 0, 1 })
            foreach (int N in new[] { 800, 1600 })
            {
                int k = 0; foreach (var o in G(s, N)) { double ch = -0.5 * Math.Log(Math.Max(1e-9, 1 - o.R2u)); if (Math.Abs(o.C - ch) < 0.15) k++; }
                sb.AppendLine(string.Format("  E2c {0} N={1}: |C - (-1/2 ln(1-R2u))| < 0.15 in {2}/{3} (>= 18) {4}", Names[s], N, k, seeds, k >= 18 ? "PASS" : "FAIL"));
            }
        for (int s = 0; s < 6; s++)
            foreach (int N in new[] { 800, 1600 })
            {
                int k = CountMF(G(s, N), Exp[s]);
                sb.AppendLine(string.Format("  E3 {0} N={1}: model-free correct {2}/{3} (>= 18) {4}", Names[s], N, k, seeds, k >= 18 ? "PASS" : "FAIL"));
            }
        foreach (int N in new[] { 800, 1600 })
        {
            int k = 0; double mx = 0; foreach (var o in G(6, N)) { if (o.LinR2 < 0.05) k++; if (o.LinR2 > mx) mx = o.LinR2; }
            sb.AppendLine(string.Format("  E4a SYMTOOL N={0}: linear R2 < 0.05 in {1}/{2} (max {3:F3}) {4}", N, k, seeds, mx, k == seeds ? "PASS" : "FAIL"));
        }
        foreach (int N in new[] { 800, 1600 })
        {
            int k = CountMF(G(6, N), "extension");
            sb.AppendLine(string.Format("  E4b SYMTOOL N={0}: model-free 'extension' {1}/{2} (>= 18) {3}", N, k, seeds, k >= 18 ? "PASS" : "FAIL"));
        }
        double csym = MedC(G(6, 1600));
        sb.AppendLine(string.Format("  E4b SYMTOOL median C at 1600 = {0:F3} (>= 0.85) {1}", csym, csym >= 0.85 ? "PASS" : "FAIL"));
        foreach (int N in new[] { 800, 1600 })
        {
            int k = CountH(G(6, N), "extension");
            sb.AppendLine(string.Format("  E4c SYMTOOL N={0}: HMM 'extension' {1}/{2} (<= 10) {3}", N, k, seeds, k <= 10 ? "PASS" : "FAIL"));
        }
        int with = CountMF(G(2, 50), "agent") + CountMF(G(4, 50), "mixed") + CountMF(G(5, 50), "agent");
        int without = CountMF(G(0, 50), "extension") + CountMF(G(1, 50), "extension") + CountMF(G(3, 50), "device");
        sb.AppendLine(string.Format("  E5 N=50: correct with own states {0}/60 vs without {1}/60 (fewer) {2}", with, without, with < without ? "PASS" : "FAIL"));
        bool e6 = true; var e6s = new StringBuilder();
        foreach (int N in Ns)
        {
            int k = 0; var a = G(0, N); var b = G(1, N); for (int i = 0; i < seeds; i++) if (a[i].C > b[i].C) k++;
            if (k < seeds) e6 = false; e6s.Append(N + ":" + k + " ");
        }
        sb.AppendLine("  E6 C(SELF) > C(TOOL) paired: " + e6s.ToString() + (e6 ? "PASS" : "FAIL") + " (built in)");
        return sb.ToString();
    }

    static int Idx(string lab)
    {
        switch (lab) { case "extension": return 0; case "mixed": return 1; case "agent": return 2; case "device": return 3; default: return 4; }
    }
}
