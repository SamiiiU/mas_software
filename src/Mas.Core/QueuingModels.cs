// The six queuing models (M/M/1, M/G/1, G/G/1, M/M/c, M/G/c, G/G/c), each with step-by-step working.
// The steps follow the course formula sheet. Every formula comes from Formulas.cs.
namespace Mas.Core;

// Results of a queuing model. Names match the course notes.
public record QueuingResult(string Model, int Servers, double Lambda, double Mu, double Rho,
    double Lq, double Wq, double W, double L, double Idle, bool IsApproximation, string[] Steps);

// The six queuing models. Ca and Cs = standard deviation / mean.
public static class QueuingModels
{
    // ---------- Single server: find Lq, then Wq = Lq / Lambda ----------

    // M/M/1
    public static QueuingResult MM1(double lambda, double mu)
    {
        double rho = Check(lambda, mu, 1);
        double lq = Formulas.LqMM1(rho);
        var steps = new List<string> { RhoStep(lambda, mu, 1, rho), $"{Formulas.TextP0MM1} = 1 - {F(rho)} = {F(Formulas.P0MM1(rho))}" };
        return FromLq("M/M/1", lambda, mu, 1, rho, lq, false, steps, Formulas.TextMM1, Formulas.WorkMM1(rho));
    }

    // M/G/1 (Pollaczek-Khinchine)
    public static QueuingResult MG1(double lambda, double mu, double cs)
    {
        double rho = Check(lambda, mu, 1, 1, cs);
        double sigma = Formulas.ServiceSd(cs, mu), varS = Formulas.ServiceVariance(cs, mu);
        double lq = Formulas.LqMG1(lambda, varS, rho);
        var steps = new List<string> { RhoStep(lambda, mu, 1, rho), $"Sigma = Cs / Mu = {F(cs)} / {F(mu)} = {F(sigma)},  Sigma^2 = Var(S) = {F(varS)}" };
        return FromLq("M/G/1", lambda, mu, 1, rho, lq, false, steps, Formulas.TextMG1, Formulas.WorkMG1(lambda, sigma, rho));
    }

    // G/G/1 (Marchal approximation)
    public static QueuingResult GG1(double lambda, double mu, double ca, double cs)
    {
        double rho = Check(lambda, mu, 1, ca, cs);
        double lq = Formulas.LqGG1(rho, ca, cs);
        var steps = new List<string> { RhoStep(lambda, mu, 1, rho), $"Ca^2 = {F(ca * ca)}, Cs^2 = {F(cs * cs)}" };
        return FromLq("G/G/1", lambda, mu, 1, rho, lq, true, steps, Formulas.TextGG1, Formulas.WorkGG1(rho, ca, cs));
    }

    // ---------- Multi server ----------

    // M/M/c (exact): a, Rho, P0, then Lq
    public static QueuingResult MMc(double lambda, double mu, int c)
    {
        double rho = Check(lambda, mu, c);
        double lq = Formulas.LqMMc(rho, c);
        return FromLq($"M/M/{c}", lambda, mu, c, rho, lq, false, MultiStart(lambda, mu, c, rho), Formulas.TextMMc, Formulas.WorkMMc(rho, c));
    }

    // M/G/c (approximation): Wq(M/G/c) = Wq(M/M/c) (1 + Cs^2) / 2
    public static QueuingResult MGc(double lambda, double mu, int c, double cs)
    {
        double rho = Check(lambda, mu, c, 1, cs);
        double wqMMc = Formulas.Wq(Formulas.LqMMc(rho, c), lambda);
        double wq = Formulas.WqMGc(wqMMc, cs);
        return FromWq($"M/G/{c}", lambda, mu, c, rho, wq, wqMMc, Formulas.TextMGc, Formulas.WorkMGc(wqMMc, cs));
    }

    // G/G/c (approximation): Wq(G/G/c) = Wq(M/M/c) (Ca^2 + Cs^2) / 2
    public static QueuingResult GGc(double lambda, double mu, int c, double ca, double cs)
    {
        double rho = Check(lambda, mu, c, ca, cs);
        double wqMMc = Formulas.Wq(Formulas.LqMMc(rho, c), lambda);
        double wq = Formulas.WqGGc(wqMMc, ca, cs);
        return FromWq($"G/G/{c}", lambda, mu, c, rho, wq, wqMMc, Formulas.TextGGc, Formulas.WorkGGc(wqMMc, ca, cs));
    }

    // ---------- Shared steps ----------

    static string F(double x) => x.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);

    static string RhoStep(double lambda, double mu, int c, double rho) =>
        $"{Formulas.TextRho} = {F(lambda)} / ({c} x {F(mu)}) = {F(rho)}";

    // a, Rho and P0, as on the sheet
    static List<string> MultiStart(double lambda, double mu, int c, double rho) => new()
    {
        $"{Formulas.TextA} = {F(lambda)} / {F(mu)} = {F(Formulas.A(lambda, mu))}",
        RhoStep(lambda, mu, c, rho),
        Formulas.TextP0,
        $"P0 = {Formulas.WorkP0(rho, c)} = {F(Formulas.P0(rho, c))}",
    };

    // Lq is found first (M/M/1, M/G/1, G/G/1, M/M/c)
    static QueuingResult FromLq(string name, double lambda, double mu, int c, double rho, double lq, bool approx,
        List<string> steps, string formula, string work)
    {
        double wq = Formulas.Wq(lq, lambda);
        steps.Add(formula);
        steps.Add($"Lq = {work} = {F(lq)}");
        steps.Add($"{Formulas.TextWq} = {F(lq)} / {F(lambda)} = {F(wq)}");
        return End(name, lambda, mu, c, rho, lq, wq, approx, steps);
    }

    // Wq is found first (M/G/c, G/G/c), then Lq = Lambda Wq
    static QueuingResult FromWq(string name, double lambda, double mu, int c, double rho, double wq, double wqMMc,
        string formula, string work)
    {
        double lqMMc = Formulas.LqMMc(rho, c), lq = Formulas.LqFromWq(lambda, wq);
        var steps = MultiStart(lambda, mu, c, rho);
        steps.Add($"Lq(M/M/{c}) = {Formulas.WorkMMc(rho, c)} = {F(lqMMc)}");
        steps.Add($"Wq(M/M/{c}) = Lq / Lambda = {F(lqMMc)} / {F(lambda)} = {F(wqMMc)}");
        steps.Add(formula);
        steps.Add($"Wq = {work} = {F(wq)}");
        steps.Add($"{Formulas.TextLqFromWq} = {F(lambda)} x {F(wq)} = {F(lq)}");
        return End(name, lambda, mu, c, rho, lq, wq, true, steps);
    }

    // W, L and idle time: the same for every model
    static QueuingResult End(string name, double lambda, double mu, int c, double rho, double lq, double wq, bool approx, List<string> steps)
    {
        double w = Formulas.W(wq, mu), l = Formulas.L(lambda, w), idle = Formulas.Idle(rho);
        steps.Add($"{Formulas.TextW} = {F(wq)} + 1 / {F(mu)} = {F(w)}");
        steps.Add($"{Formulas.TextL} = {F(lambda)} x {F(w)} = {F(l)}");
        steps.Add($"{Formulas.TextIdle} = 1 - {F(rho)} = {F(idle)}");
        return new(name, c, lambda, mu, rho, lq, wq, w, l, idle, approx, steps.ToArray());
    }

    static double Check(double lambda, double mu, int c, double ca = 1, double cs = 1)
    {
        if (!(lambda >= 1e-6 && lambda <= 1e6) || !(mu >= 1e-6 && mu <= 1e6))
            throw new ArgumentException("Lambda and Mu must be between 0.000001 and 1,000,000.");
        if (c < 1 || c > 500) throw new ArgumentException("Servers must be between 1 and 500.");
        if (!(ca >= 0 && ca <= 100) || !(cs >= 0 && cs <= 100))
            throw new ArgumentException("Ca and Cs must be between 0 and 100.");
        double rho = Formulas.Rho(lambda, mu, c);
        if (rho >= 1) throw new ArgumentException($"System is unstable: Rho = {rho:0.####} (must be below 1).");
        return rho;
    }
}
