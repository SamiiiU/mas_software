namespace Mas.Core;

public record Bin(string Class, int Count);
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
