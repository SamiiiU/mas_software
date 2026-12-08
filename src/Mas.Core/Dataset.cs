// Works out Lambda, Mu, Ca and Cs from arrival and service times.
using MathNet.Numerics.Statistics;

namespace Mas.Core;

public record Parameters(double Lambda, double Mu, double Ca, double Cs, double MeanInterArrival, double MeanService,
    double SdInterArrival, double SdService);

public static class Dataset
{
    // Arrivals in minutes (ascending) and service times in minutes. Uses sample variance (n - 1).
    public static Parameters Analyse(double[] arrivals, double[] service)
    {
        if (arrivals.Length != service.Length || arrivals.Length < 3)
            throw new ArgumentException("At least 3 customers with arrival and service times are needed.");
        double[] gaps = InterArrivals(arrivals);
        if (service.Any(s => !(s > 0) || !double.IsFinite(s)))
            throw new ArgumentException("Service times must be greater than 0.");
        double ma = gaps.Mean(), ms = service.Mean();
        if (!(ma > 0)) throw new ArgumentException("Arrivals cannot all be at the same time.");
        double sa = gaps.StandardDeviation(), ss = service.StandardDeviation();
        return new(Formulas.Rate(ma), Formulas.Rate(ms), Formulas.CoefficientOfVariation(sa, ma), Formulas.CoefficientOfVariation(ss, ms), ma, ms, sa, ss);
    }

    // Arrivals in each full interval, starting at the first arrival (for the Poisson test)
    public static int[] CountsPerInterval(double[] arrivals, double interval)
    {
        InterArrivals(arrivals);
        double span = arrivals[^1] - arrivals[0];
        if (!(interval > 0) || span / interval > 100000) throw new ArgumentException("The interval must be greater than 0 and not too small.");
        int n = (int)(span / interval);
        if (n < 1) throw new ArgumentException("The interval is longer than the data.");
        var counts = new int[n];
        foreach (double x in arrivals)
        {
            int i = (int)((x - arrivals[0]) / interval);
            if (i < n) counts[i]++;
        }
        return counts;
    }

    public static double[] InterArrivals(double[] arrivals)
    {
        if (arrivals.Length == 0 || arrivals.Any(x => !(Math.Abs(x) <= 1e9)))
            throw new ArgumentException("Arrival times are missing or invalid.");
        var gaps = new double[arrivals.Length - 1];
        for (int i = 1; i < arrivals.Length; i++)
        {
            gaps[i - 1] = arrivals[i] - arrivals[i - 1];
            if (gaps[i - 1] < 0) throw new ArgumentException($"Arrival {i + 1} is earlier than the one before it.");
        }
        return gaps;
    }
}
