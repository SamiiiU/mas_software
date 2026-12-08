using MathNet.Numerics.Distributions;
using MathNet.Numerics.Statistics;
using System.Numerics;

namespace Mas.Core;

// ALL formulas of the project are in this file. Other files only call them.
// To change a queuing formula, change the code AND its Text... and Work... lines (shown in the app).
// Symbols: lambda = arrival rate, mu = service rate of one server, c = servers,
//          ca, cs = standard deviation / mean of inter-arrival and service times.
public static class Formulas
{
    // Shows a number with 6 decimals in the working
    static string N(double x) => x.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);

    // ===== 1. Common to all queuing models =====

    // Lambda = 1 / mean inter-arrival time,  Mu = 1 / mean service time
    public static double Rate(double mean) => 1 / mean;

    // Rho = Lambda / (c Mu)
    public const string TextRho = "Rho = Lambda / (c Mu)";
    public static double Rho(double lambda, double mu, int c) => lambda / (c * mu);

    // Lambda = Rho c Mu   (used for the load graph)
    public static double LambdaFromRho(double rho, double mu, int c) => rho * c * mu;

    // Wq = Lq / Lambda
    public const string TextWq = "Wq = Lq / Lambda";
    public static double Wq(double lq, double lambda) => lq / lambda;

    // W = Wq + 1 / Mu
    public const string TextW = "W = Wq + 1 / Mu";
    public static double W(double wq, double mu) => wq + 1 / mu;

    // L = Lambda W   (Little's Law)
    public const string TextL = "L = Lambda W";
    public static double L(double lambda, double w) => lambda * w;

    // Idle = 1 - Rho
    public const string TextIdle = "Idle = 1 - Rho";
    public static double Idle(double rho) => 1 - rho;

    // C = standard deviation / mean
    public static double CoefficientOfVariation(double sd, double mean) => sd / mean;

    // From a standard deviation and a rate (mean = 1 / rate):
    //   Ca = Sigma_a / E(A) = Sigma_a x Lambda,   Cs = Sigma_s / E(S) = Sigma_s x Mu
    public const string TextCa = "Ca = Sigma_a / E(A) = Sigma_a x Lambda";
    public const string TextCs = "Cs = Sigma_s / E(S) = Sigma_s x Mu";
    public static double CvFromSd(double sd, double rate) => sd * rate;

    // ===== 2. Single server =====

    // M/M/1:  Lq = Rho^2 / (1 - Rho)
    public const string TextMM1 = "Lq = Rho^2 / (1 - Rho)";
    public static string WorkMM1(double rho) => $"{N(rho)}^2 / (1 - {N(rho)})";
    public static double LqMM1(double rho) => rho * rho / (1 - rho);

    // M/M/1:  P0 = 1 - Rho   (probability the system is empty)
    public const string TextP0MM1 = "P0 = 1 - Rho";
    public static double P0MM1(double rho) => 1 - rho;

    // Sigma = standard deviation of service time = Cs / Mu;  Var(S) = Sigma^2
    public static double ServiceSd(double cs, double mu) => cs / mu;
    public static double ServiceVariance(double cs, double mu) => Math.Pow(ServiceSd(cs, mu), 2);

    // M/G/1 (Pollaczek-Khinchine):  Lq = (Lambda^2 Sigma^2 + Rho^2) / (2 (1 - Rho)),  Sigma^2 = Var(S)
    public const string TextMG1 = "Lq = (Lambda^2 Sigma^2 + Rho^2) / (2 (1 - Rho))";
    public static string WorkMG1(double lambda, double sigma, double rho) =>
        $"({N(lambda)}^2 x {N(sigma)}^2 + {N(rho)}^2) / (2 (1 - {N(rho)}))";
    public static double LqMG1(double lambda, double varS, double rho) =>
        (lambda * lambda * varS + rho * rho) / (2 * (1 - rho));

    // G/G/1 (Marchal):  Lq = Rho^2 (1 + Cs^2)(Ca^2 + Rho^2 Cs^2) / (2 (1 - Rho)(1 + Rho^2 Cs^2))
    public const string TextGG1 = "Lq = Rho^2 (1+Cs^2)(Ca^2+Rho^2 Cs^2) / (2 (1-Rho)(1+Rho^2 Cs^2))   [Marchal]";
    public static string WorkGG1(double rho, double ca, double cs) =>
        $"{N(rho)}^2 (1 + {N(cs)}^2)({N(ca)}^2 + {N(rho)}^2 x {N(cs)}^2) / (2 (1 - {N(rho)})(1 + {N(rho)}^2 x {N(cs)}^2))";
    public static double LqGG1(double rho, double ca, double cs)
    {
        double r2 = rho * rho, ca2 = ca * ca, cs2 = cs * cs;
        return r2 * (1 + cs2) * (ca2 + r2 * cs2) / (2 * (1 - rho) * (1 + r2 * cs2));
    }

    // ===== 3. Multi server =====

    // a^n / n!   (built term by term so large n does not overflow)
    public static double PowerOverFactorial(double a, int n)
    {
        double t = 1;
        for (int k = 1; k <= n; k++) t *= a / k;
        return t;
    }

    // a = Lambda / Mu   (offered load; note a = c Rho)
    public const string TextA = "a = Lambda / Mu";
    public static double A(double lambda, double mu) => lambda / mu;

    // P0 = [ sum(n = 0..c-1) a^n / n!  +  a^c / (c! (1 - Rho)) ]^-1
    public const string TextP0 = "P0 = [ sum(n = 0..c-1) a^n / n!  +  a^c / (c! (1 - Rho)) ]^-1";
    public static double P0Sum(double rho, int c)        // sum(n = 0..c-1) a^n / n!
    {
        double a = c * rho, sum = 0;
        for (int n = 0; n < c; n++) sum += PowerOverFactorial(a, n);
        return sum;
    }
    public static double P0Last(double rho, int c) => PowerOverFactorial(c * rho, c) / (1 - rho);  // a^c / (c! (1 - Rho))
    public static double P0(double rho, int c) => 1 / (P0Sum(rho, c) + P0Last(rho, c));
    public static string WorkP0(double rho, int c) => $"[ {N(P0Sum(rho, c))} + {N(P0Last(rho, c))} ]^-1";

    // M/M/c:  Lq = P0 a^c Rho / (c! (1 - Rho)^2)
    public const string TextMMc = "Lq = P0 a^c Rho / (c! (1 - Rho)^2)";
    public static string WorkMMc(double rho, int c) => $"{N(P0(rho, c))} x {N(c * rho)}^{c} x {N(rho)} / ({c}! (1 - {N(rho)})^2)";
    public static double LqMMc(double rho, int c) =>
        P0(rho, c) * PowerOverFactorial(c * rho, c) * rho / Math.Pow(1 - rho, 2);

    // M/G/c:  Wq(M/G/c) = Wq(M/M/c) (1 + Cs^2) / 2
    public const string TextMGc = "Wq(M/G/c) = Wq(M/M/c) (1 + Cs^2) / 2";
    public static string WorkMGc(double wqMMc, double cs) => $"{N(wqMMc)} x (1 + {N(cs)}^2) / 2";
    public static double WqMGc(double wqMMc, double cs) => wqMMc * (1 + cs * cs) / 2;

    // G/G/c:  Wq(G/G/c) = Wq(M/M/c) (Ca^2 + Cs^2) / 2
    public const string TextGGc = "Wq(G/G/c) = Wq(M/M/c) (Ca^2 + Cs^2) / 2";
    public static string WorkGGc(double wqMMc, double ca, double cs) => $"{N(wqMMc)} x ({N(ca)}^2 + {N(cs)}^2) / 2";
    public static double WqGGc(double wqMMc, double ca, double cs) => wqMMc * (ca * ca + cs * cs) / 2;

    // Lq = Lambda Wq   (used when Wq is found first)
    public const string TextLqFromWq = "Lq = Lambda Wq";
    public static double LqFromWq(double lambda, double wq) => lambda * wq;

    // ===== CDF table =====

    // Probability = frequency / n
    public static double Probability(int frequency, int n) => (double)frequency / n;

    // Cumulative probability (CDF) = previous cumulative + this probability
    public static double Cumulative(double previous, double probability) => previous + probability;

    // ===== 4. Chi-square goodness of fit =====

    // Uniform: class width = (b - a) / k,  expected = n / k
    public static double ClassWidth(double a, double b, int k) => (b - a) / k;
    public static double UniformExpected(int n, int k) => (double)n / k;

    // Expected = probability x n
    public static double Expected(double probability, int n) => probability * n;

    // One class:  (O - E)^2 / E
    public static double ChiContribution(double o, double e) => Math.Pow(o - e, 2) / e;

    // df = k - p - 1   (k classes, p estimated parameters)
    public static int DegreesOfFreedom(int k, int p) => k - p - 1;

    // Table value and p-value (Math.NET library)
    public static double ChiCritical(int df, double alpha) => ChiSquared.InvCDF(df, 1 - alpha);
    public static double ChiPValue(int df, double statistic) => 1 - ChiSquared.CDF(df, statistic);

    // Exponential:  F(x) = 1 - e^(-x / mean)
    public static double ExponentialCdf(double mean, double x) => 1 - Math.Exp(-x / mean);

    // Normal:  F(x) = area below x (Math.NET library)
    public static double NormalCdf(double mean, double sd, double x) => Normal.CDF(mean, sd, x);

    // Poisson:  P(k) = e^(-mean) mean^k / k!
    public static double PoissonPmf(double mean, int k) => Math.Exp(-mean) * PowerOverFactorial(mean, k);

    // ===== 5. Random numbers =====

    // LCG:  X(n+1) = (a X + c) mod m
    public static long LcgNext(long a, long x, long c, long m) => (long)((new BigInteger(a) * x + c) % m);

    // R = X / m
    public static double LcgR(long x, long m) => (double)x / m;

    // Poisson process (M): the time between events is exponential
    // Exponential time:  -mean ln(1 - R)
    public static double ExponentialTime(double mean, double r) => -mean * Math.Log(Math.Max(1 - r, 1e-12));

    // Uniform time:  a + (b - a) R
    public static double UniformTime(double a, double b, double r) => a + (b - a) * r;

    // Uniform with this mean and CV:  half width = sqrt(3) CV mean
    public static double UniformHalfWidth(double mean, double cv) => Math.Sqrt(3) * cv * mean;

    // Uniform U(a, b):  mean = (a + b) / 2,  sd = (b - a) / sqrt(12),  C = sd / mean
    public static double UniformMean(double a, double b) => (a + b) / 2;
    public static double UniformSd(double a, double b) => (b - a) / Math.Sqrt(12);

    // Normal time:  mean + sd Z,  sd = CV mean.  Z comes from R (Math.NET library).
    // A time cannot be negative, so values below 0 become 0.
    public static double NormalTime(double mean, double cv, double r)
    {
        double z = Normal.InvCDF(0, 1, Math.Clamp(r, 1e-12, 1 - 1e-12));
        return Math.Max(0, mean + cv * mean * z);
    }

    // Priority from R:  1 + floor(R x levels)   (1 = highest priority)
    public static int PriorityFromR(double r, int levels) => Math.Min(levels, 1 + (int)(r * levels));

    // ===== 6. Simulation =====

    // Wait = service start - arrival
    public static double Wait(double start, double arrival) => start - arrival;

    // Time in system = service end - arrival
    public static double InSystem(double end, double arrival) => end - arrival;

    // Server utilisation = busy time / available time
    public static double Utilisation(double busy, double available) => available > 0 ? busy / available : 0;

    // 95% confidence half width = t(0.975, n-1) s / sqrt(n)
    public static double ConfidenceHalfWidth(double[] x) =>
        StudentT.InvCDF(0, 1, x.Length - 1, 0.975) * x.StandardDeviation() / Math.Sqrt(x.Length);

    // Difference % = (simulation - formula) / formula x 100
    public static double PercentDifference(double simulation, double formula) =>
        formula == 0 ? 0 : (simulation - formula) / formula * 100;

    // Average number (Lq or L) = total customer time / observed time
    public static double TimeAverage(double total, double duration) => duration > 0 ? total / duration : 0;
}
