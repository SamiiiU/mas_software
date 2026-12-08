namespace Mas.Core;

public record Bin(string Class, int Count);
// One row of the cost table: the cost with x servers
public record CostRow(int Servers, double Rho, double Ls, double ServerCost, double WaitingCost, double Etc, bool Cheapest);
public record CurvePoint(double Rho, double M, double Mg, double Gg);

// Numbers behind the graphs. Formulas come from Formulas.cs and QueuingModels.cs.
public static class ChartData
{
    // Equal-width classes [from, to); the last is closed
    public static Bin[] Histogram(double[] data, int classes)
    {
        if (data.Length == 0 || classes < 1 || classes > 100 || data.Any(x => !double.IsFinite(x)))
            throw new ArgumentException("A histogram needs valid data and 1 to 100 classes.");
        double min = data.Min(), width = Formulas.ClassWidth(min, data.Max(), classes);
        if (width == 0) return new[] { new Bin($"{min:0.##}", data.Length) };
        var counts = new int[classes];
        foreach (double x in data) counts[Math.Min((int)((x - min) / width), classes - 1)]++;
        return counts.Select((n, i) => new Bin($"{min + i * width:0.#} - {min + (i + 1) * width:0.#}", n)).ToArray();
    }

    // ETC = C1 x + C2 Ls for every stable number of servers (the smallest stable c and the next 9).
    // model is "MMc", "MGc" or "GGc". The cheapest row is marked.
    public static CostRow[] CostTable(double lambda, double mu, double ca, double cs, string model, double c1, double c2)
    {
        if (!(c1 >= 0 && c1 <= 1e9) || !(c2 >= 0 && c2 <= 1e9)) throw new ArgumentException("C1 and C2 must be between 0 and 1,000,000,000.");
        if (!(lambda >= 1e-6 && lambda <= 1e6) || !(mu >= 1e-6 && mu <= 1e6)) throw new ArgumentException("Lambda and Mu must be between 0.000001 and 1,000,000.");
        int first = (int)Math.Floor(lambda / mu) + 1;          // fewer servers would be unstable (Rho >= 1)
        if (first > 490) throw new ArgumentException("Too many servers would be needed for this load.");
        var rows = new List<CostRow>();
        for (int x = first; x < first + 10; x++)
        {
            QueuingResult r = model switch
            {
                "MMc" => QueuingModels.MMc(lambda, mu, x),
                "MGc" => QueuingModels.MGc(lambda, mu, x, cs),
                "GGc" => QueuingModels.GGc(lambda, mu, x, ca, cs),
                _ => throw new ArgumentException("Unknown model."),
            };
            rows.Add(new(x, r.Rho, r.L, Formulas.ServerCost(c1, x), Formulas.WaitingCost(c2, r.L), Formulas.Etc(c1, x, c2, r.L), false));
        }
        int best = rows.IndexOf(rows.MinBy(r => r.Etc)!);
        rows[best] = rows[best] with { Cheapest = true };
        return rows.ToArray();
    }

    // Wq as the load grows, with Mu, Ca, Cs and c fixed
    public static CurvePoint[] WaitCurve(double mu, double ca, double cs, int c)
    {
        var points = new List<CurvePoint>();
        for (int i = 2; i <= 19; i++)
        {
            double rho = i * 0.05, lambda = Formulas.LambdaFromRho(rho, mu, c);
            points.Add(c == 1
                ? new(rho, QueuingModels.MM1(lambda, mu).Wq, QueuingModels.MG1(lambda, mu, cs).Wq, QueuingModels.GG1(lambda, mu, ca, cs).Wq)
                : new(rho, QueuingModels.MMc(lambda, mu, c).Wq, QueuingModels.MGc(lambda, mu, c, cs).Wq, QueuingModels.GGc(lambda, mu, c, ca, cs).Wq));
        }
        return points.ToArray();
    }
}
