// CDF table (cumulative probability table) of the data, with the random number range of each row.
// Each distinct value is one row. If there are more than 20 distinct values, they are grouped
// into 10 equal-width bins so the table stays readable.
namespace Mas.Core;

// R from RFrom (included) to RTo (not included) gives this value
public record CdfRow(string Value, int Frequency, double Probability, double Cumulative, double RFrom, double RTo);

public static class CdfTable
{
    const int MaxRows = 20, Bins = 10;

    public static CdfRow[] Build(double[] data)
    {
        if (data.Length == 0 || data.Any(x => !(Math.Abs(x) <= 1e9)))
            throw new ArgumentException("The CDF table needs valid data.");

        // 1. Count how often each value (or bin) appears
        var groups = new List<(string Label, int Count)>();
        var distinct = data.Distinct().OrderBy(x => x).ToArray();
        if (distinct.Length <= MaxRows)
        {
            foreach (double v in distinct) groups.Add(($"{v:0.##}", data.Count(x => x == v)));
        }
        else
        {
            double min = distinct[0], width = Formulas.ClassWidth(min, distinct[^1], Bins);
            for (int i = 0; i < Bins; i++)
            {
                double from = min + i * width, to = min + (i + 1) * width;
                bool last = i == Bins - 1;
                groups.Add(($"{from:0.##} - {to:0.##}", data.Count(x => x >= from && (x < to || last))));
            }
        }

        // 2. Probability, cumulative probability (CDF) and random number range
        var rows = new CdfRow[groups.Count];
        double cumulative = 0;
        for (int i = 0; i < groups.Count; i++)
        {
            double p = Formulas.Probability(groups[i].Count, data.Length);
            double from = cumulative;
            cumulative = i == groups.Count - 1 ? 1 : Formulas.Cumulative(cumulative, p);   // last row ends exactly at 1
            rows[i] = new(groups[i].Label, groups[i].Count, p, cumulative, from, cumulative);
        }
        return rows;
    }
}
