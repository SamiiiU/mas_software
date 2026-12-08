using Mas.Core;

namespace Mas.Tests;

public class CoreTests
{
    static readonly double[] Arr = { 430, 438, 441, 452, 455, 470, 478, 480, 486, 501, 504, 512, 527, 531, 546, 563, 566, 589, 597, 625 };
    static readonly double[] Svc = { 10, 6, 13, 5, 9, 7, 12, 6, 10, 8, 14, 5, 9, 11, 7, 13, 6, 10, 8, 12 };

    // ----- Worked examples from the course notes -----
    [Fact]
    public void Notes1_MM1()
    {
        var r = QueuingModels.MM1(.1, .125);
        Assert.Equal(3.2, r.Lq, 6); Assert.Equal(32, r.Wq, 6); Assert.Equal(40, r.W, 6);
    }

    [Fact]
    public void Notes2_MG1()
    {
        var r = QueuingModels.MG1(.1, .125, Math.Sqrt(1.0 / 3) / 8);
        Assert.Equal(1.608, r.Lq, 3); Assert.Equal(2.408, r.L, 3);
    }

    [Fact]
    public void Notes3_GG1()
    {
        var r = QueuingModels.GG1(.1, .125, Math.Sqrt(.2), Math.Sqrt(25.0 / 64));
        Assert.Equal(.8010, r.Lq, 4); Assert.Equal(16.01, r.W, 2);
    }

    [Fact]
    public void Notes4_MG2()
    {
        // The notes round Cs^2 to 0.03 and P0 to 0.1453 (exact P0 is 1/7)
        Assert.Equal(1.929, QueuingModels.MMc(.1, 1.0 / 15, 2).Lq, 3);
        Assert.Equal(1.0 / 7, Formulas.P0(.75, 2), 10);
        Assert.InRange(QueuingModels.MGc(.1, 1.0 / 15, 2, Math.Sqrt(.03)).Wq, 9.92, 9.94);
    }

    // ----- Models -----
    [Fact]
    public void ModelsReduceToEachOther()
    {
        double m = QueuingModels.MM1(.08, .1).Lq;
        Assert.Equal(m, QueuingModels.MMc(.08, .1, 1).Lq, 9);
        Assert.Equal(m, QueuingModels.MG1(.08, .1, 1).Lq, 9);
        Assert.Equal(m, QueuingModels.GG1(.08, .1, 1, 1).Lq, 9);
        Assert.Equal(QueuingModels.MG1(.08, .1, .4).Lq, QueuingModels.MGc(.08, .1, 1, .4).Lq, 9);
        Assert.Equal(QueuingModels.MG1(.08, .1, .4).Lq, QueuingModels.GG1(.08, .1, 1, .4).Lq, 9);
        Assert.Equal(QueuingModels.MMc(.15, .1, 3).Lq, QueuingModels.GGc(.15, .1, 3, 1, 1).Lq, 9);
    }

    // Formula sheet: multi-server values worked by hand from the sheet (lambda 0.5, mu 0.2, c 3)
    [Fact]
    public void FormulaSheet_MultiServer()
    {
        // a = 2.5, Rho = 5/6, P0 = 1 / (1 + 2.5 + 3.125 + 15.625) = 4/89
        Assert.Equal(4.0 / 89, Formulas.P0(5.0 / 6, 3), 12);
        var mmc = QueuingModels.MMc(.5, .2, 3);
        Assert.Equal(3.511236, mmc.Lq, 6); Assert.Equal(mmc.Lq + 2.5, mmc.L, 9);   // L = Lq + a
        Assert.Equal(mmc.Wq * (1 + .16) / 2, QueuingModels.MGc(.5, .2, 3, .4).Wq, 12);
        Assert.Equal(mmc.Wq * (.64 + .16) / 2, QueuingModels.GGc(.5, .2, 3, .8, .4).Wq, 12);
        var ggc = QueuingModels.GGc(.5, .2, 3, .8, .4);
        Assert.Equal(.5 * ggc.Wq, ggc.Lq, 12);
        Assert.Contains(ggc.Steps, s => s.StartsWith("Wq(G/G/c) = Wq(M/M/c) (Ca^2 + Cs^2) / 2"));
        Assert.Contains(QueuingModels.MGc(.5, .2, 3, .4).Steps, s => s.StartsWith("Wq(M/G/c) = Wq(M/M/c) (1 + Cs^2) / 2"));
        Assert.Contains(mmc.Steps, s => s.StartsWith("a = Lambda / Mu = 0.5 / 0.2 = 2.5"));
        Assert.Contains(QueuingModels.MM1(.1, .125).Steps, s => s == "P0 = 1 - Rho = 1 - 0.8 = 0.2");
    }

    // Ca and Cs from standard deviations: C = sd / mean = sd x rate
    [Fact]
    public void CvFromStandardDeviation()
    {
        Assert.Equal(1, Formulas.CvFromSd(10, .1), 12);                 // exponential: sd = mean
        var p = Dataset.Analyse(Arr, Svc);
        Assert.Equal(p.Ca, Formulas.CvFromSd(p.SdInterArrival, p.Lambda), 12);
        Assert.Equal(p.Cs, Formulas.CvFromSd(p.SdService, p.Mu), 12);
    }

    // Uniform times use a and b directly
    [Fact]
    public void Uniform_UsesAandB()
    {
        var u = new TimeSetting("uniform", 0, 0, 5, 14);
        Assert.Equal(9.5, Generator.MeanOf(u), 12);
        Assert.Equal((9 / Math.Sqrt(12)) / 9.5, Generator.CvOf(u), 12);
        var d = Generator.Generate(2000, u, u, new Lcg(1), new Lcg(2));
        Assert.All(d, x => Assert.InRange(x.Service, 5, 14));
        Assert.InRange(d.Average(x => x.Service), 9.3, 9.7);
        Assert.Throws<ArgumentException>(() => Generator.MeanOf(new TimeSetting("uniform", 0, 0, 8, 3)));
    }

    [Fact]
    public void LittlesLaw()
    {
        var r = QueuingModels.GGc(.15, .1, 2, .7, .3);
        Assert.Equal(r.Lq + r.Lambda / r.Mu, r.L, 9);
    }

    [Fact]
    public void BadInputRejected()
    {
        Assert.Throws<ArgumentException>(() => QueuingModels.MM1(.1, .1));
        Assert.Throws<ArgumentException>(() => QueuingModels.MM1(double.NaN, .1));
        Assert.Throws<ArgumentException>(() => QueuingModels.MMc(.1, .2, 0));
        Assert.Throws<ArgumentException>(() => QueuingModels.GG1(.1, .2, -1, 1));
    }

    [Fact]
    public void SampleDataset_MatchesOldApp()
    {
        var p = Dataset.Analyse(Arr, Svc);
        Assert.Equal(.7152, p.Ca, 4); Assert.Equal(.3115, p.Cs, 4);
        Assert.Equal(67.5118, QueuingModels.MM1(p.Lambda, p.Mu).Wq, 4);
        Assert.Equal(37.0303, QueuingModels.MG1(p.Lambda, p.Mu, p.Cs).Wq, 4);
    }

    // ----- Chi-square -----
    [Fact]
    public void Exponential_MatchesExcel()
    {
        var r = ChiSquare.Exponential(Dataset.InterArrivals(Arr), new double[] { 4, 9, 15 });
        Assert.Equal(new[] { 6, 5, 5, 3 }, r.Rows.Select(x => x.Observed));
        Assert.Equal(1.0951, r.Statistic, 3); Assert.Equal(2, r.Df); Assert.Equal(5.9915, r.Critical, 4);
        Assert.Equal(.5784, r.PValue, 3); Assert.True(r.AcceptH0); Assert.True(r.LowExpected);
    }

    [Fact]
    public void Uniform_HandWorked()
    {
        var r = ChiSquare.Uniform(new double[] { 0, 1, 2, 3, 4, 5, 6, 10 }, 0, 10, 2);   // O = 5, 3  E = 4, 4
        Assert.Equal(.5, r.Statistic, 9); Assert.Equal(1, r.Df); Assert.Equal(3.8415, r.Critical, 4);
    }

    [Fact]
    public void Normal_TotalsDfAndBadInput()
    {
        var r = ChiSquare.Normal(Svc, 5);
        Assert.Equal(20, r.Rows.Sum(x => x.Expected), 9); Assert.Equal(20, r.Rows.Sum(x => x.Observed));
        Assert.Equal(2, r.Df); Assert.Equal(5.9915, r.Critical, 4);
        Assert.Throws<ArgumentException>(() => ChiSquare.Normal(Svc, 3));
        Assert.Throws<ArgumentException>(() => ChiSquare.Normal(new double[] { 5, 5, 5, 5 }, 5));
    }

    [Fact]
    public void Poisson_TotalsAndDf()
    {
        var r = ChiSquare.Poisson(new[] { 0, 1, 1, 2, 2, 3, 1, 0, 4, 2 }, 3);
        Assert.Equal(10, r.Rows.Sum(x => x.Expected), 9); Assert.Equal(10, r.Rows.Sum(x => x.Observed)); Assert.Equal(2, r.Df);
        Assert.Throws<ArgumentException>(() => ChiSquare.Poisson(new[] { 1, 2 }, 1));
    }

    // ----- Random numbers -----
    [Fact]
    public void Lcg_HandWorked()
    {
        var g = new Lcg(27, 17, 43, 100);
        Assert.Equal(new long[] { 2, 77, 52, 27 }, Enumerable.Range(0, 4).Select(_ => g.Next().X));
        Assert.Throws<ArgumentException>(() => new Lcg(0));
    }

    [Fact]
    public void Normal_HasRequestedMeanAndCv()
    {
        Assert.Equal(9, Formulas.NormalTime(9, .2, .5), 9);
        Assert.Equal(9 + 1.8 * 1.959964, Formulas.NormalTime(9, .2, .975), 4);
        Assert.Equal(0, Formulas.NormalTime(9, 1, .01));
        var g = new Lcg(12345);
        var x = Enumerable.Range(0, 200000).Select(_ => Formulas.NormalTime(9, .2, g.Next().R)).ToArray();
        double mean = x.Average(), sd = Math.Sqrt(x.Average(v => (v - mean) * (v - mean)));
        Assert.InRange(mean, 8.98, 9.02); Assert.InRange(sd / mean, .198, .202);
    }

    // ----- Simulation -----
    [Fact]
    public void Des_ReplaysSampleDataset()
    {
        var r = Simulation.Run(Arr, Svc, 1, 480);
        double[] start = { 480, 490, 496, 509, 514, 523, 530, 542, 548, 558, 566, 580, 585, 594, 605, 612, 625, 631, 641, 649 };
        Assert.Equal(start, r.Customers.Select(x => x.Start));
        Assert.Equal(661, r.Customers[^1].End); Assert.Equal(54.35, r.Wq, 6); Assert.Equal(1, r.Rho, 9);
    }

    [Fact]
    public void Des_TwoServers_HandWorked()
    {
        var r = Simulation.Run(new double[] { 0, 1, 2, 5 }, new double[] { 5, 3, 4, 1 }, 2);
        Assert.Equal(new double[] { 0, 1, 4, 5 }, r.Customers.Select(x => x.Start));
        Assert.Equal(new[] { 1, 2, 2, 1 }, r.Customers.Select(x => x.Server));
    }

    [Fact]
    public void Priority_HandWorked()
    {
        // one server; customer 3 arrives last but has priority 1, so it goes before customer 2
        var r = Simulation.Run(new double[] { 0, 1, 2 }, new double[] { 5, 1, 1 }, 1, null, new[] { 3, 3, 1 });
        Assert.Equal(new double[] { 0, 6, 5 }, r.Customers.Select(x => x.Start));
        Assert.Equal(new[] { 1, 3 }, r.Priorities.Select(p => p.Priority));
        Assert.Equal(4, r.Priorities.Single(p => p.Priority == 1).Wq + 1, 9);  // customer 3 waited 3
    }

    [Fact]
    public void Priority_EqualOrOff_IsFcfs()
    {
        var fcfs = Simulation.Run(Arr, Svc, 2, 480);
        var same = Simulation.Run(Arr, Svc, 2, 480, Enumerable.Repeat(2, Arr.Length).ToArray());
        Assert.Equal(fcfs.Customers.Select(x => x.Start), same.Customers.Select(x => x.Start));
        Assert.Empty(fcfs.Priorities);
        Assert.Throws<ArgumentException>(() => Simulation.Run(Arr, Svc, 1, null, new int[3]));
    }

    [Fact]
    public void Priority_FromR()
    {
        Assert.Equal(1, Formulas.PriorityFromR(0, 3)); Assert.Equal(2, Formulas.PriorityFromR(.5, 3));
        Assert.Equal(3, Formulas.PriorityFromR(.9999, 3));
        var p = Generator.Priorities(4500, new(3, new(12345)));
        foreach (int level in new[] { 1, 2, 3 }) Assert.InRange(p.Count(x => x.Priority == level), 1400, 1600);
        Assert.Throws<ArgumentException>(() => Generator.Priorities(10, new(1, new(1))));
    }

    [Fact]
    public void Priority_HighWaitsLess_LongRun()
    {
        const int n = 5000; double t = 0;
        Lcg ga = new(12345), gs = new(987654321);
        double[] a = new double[n], s = new double[n];
        for (int i = 0; i < n; i++) { a[i] = t += Formulas.ExponentialTime(10, ga.Next().R); s[i] = Formulas.ExponentialTime(8, gs.Next().R); }
        var p = Generator.Priorities(n, new(3, new(555)));
        var r = Simulation.Run(a, s, 1, null, p.Select(x => x.Priority).ToArray());
        Assert.True(r.Priorities[0].Wq < r.Priorities[1].Wq && r.Priorities[1].Wq < r.Priorities[2].Wq);
        Assert.Equal(Simulation.Run(a, s, 1).Customers.Sum(x => x.Service), r.Customers.Sum(x => x.Service), 6);
    }

    [Theory, InlineData(1), InlineData(3)]
    public void Des_LongRun_AgreesWithFormula(int c)
    {
        const int n = 200000;
        double mu = .1, lambda = .7 * c * mu, t = 0;
        Lcg ga = new(12345), gs = new(987654321);
        double[] a = new double[n], s = new double[n];
        for (int i = 0; i < n; i++)
        {
            a[i] = t += Formulas.ExponentialTime(1 / lambda, ga.Next().R);
            s[i] = Formulas.ExponentialTime(1 / mu, gs.Next().R);
        }
        var sim = Simulation.Run(a, s, c);
        double theory = QueuingModels.MMc(lambda, mu, c).Wq;
        Assert.InRange(sim.Wq, theory * .95, theory * 1.05);
        foreach (var server in sim.Customers.GroupBy(x => x.Server))
        {
            double previousEnd = 0;
            foreach (var row in server.OrderBy(x => x.Start)) { Assert.True(row.Start >= previousEnd); previousEnd = row.End; }
        }
    }

    // ----- Data and comparison -----
    [Fact]
    public void Csv_ReadsTimes_AndReportsBadLine()
    {
        var r = CsvData.Parse("ArrivalTime,ServiceTime_Min\n07:10,10\n07:18,6\n");
        Assert.Equal(new double[] { 430, 438 }, r.Arrivals); Assert.Equal(new double[] { 10, 6 }, r.Service);
        Assert.Contains("Line 3", Assert.Throws<ArgumentException>(() => CsvData.Parse("ArrivalTime,ServiceTime_Min\n07:10,10\n25:00,6")).Message);
        Assert.Throws<ArgumentException>(() => CsvData.Parse("ArrivalTime,ServiceTime_Min\n08:10,10\n07:18,6"));
    }

    [Fact]
    public void ChartNumbers()
    {
        Assert.Equal(new[] { 2, 1, 2 }, ChartData.Histogram(new double[] { 0, 1, 3, 6, 9 }, 3).Select(x => x.Count));
        Assert.Equal(5, ChartData.Histogram(new double[] { 2, 2, 2, 2, 2 }, 4).Single().Count);
        var p = ChartData.WaitCurve(.125, 1, 1, 1).Single(x => Math.Abs(x.Rho - .8) < 1e-9);
        Assert.Equal(32, p.M, 6); Assert.Equal(32, p.Gg, 6);
    }

    [Fact]
    public void CdfTable_SampleService()
    {
        var rows = CdfTable.Build(Svc);                       // service times 5..14, 20 values
        Assert.Equal(new[] { "5", "6", "7", "8", "9", "10", "11", "12", "13", "14" }, rows.Select(r => r.Value));
        Assert.Equal(20, rows.Sum(r => r.Frequency));
        Assert.Equal(1, rows.Sum(r => r.Probability), 12);
        Assert.Equal(.10, rows[0].Probability, 12); Assert.Equal(.10, rows[0].Cumulative, 12);   // 5 appears twice
        Assert.Equal(0, rows[0].RFrom); Assert.Equal(1, rows[^1].Cumulative);
        for (int i = 1; i < rows.Length; i++) Assert.Equal(rows[i - 1].RTo, rows[i].RFrom);       // ranges join up
        Assert.Equal(10, CdfTable.Build(Enumerable.Range(1, 50).Select(x => (double)x).ToArray()).Length);  // >20 values: 10 bins
        Assert.Throws<ArgumentException>(() => CdfTable.Build([]));
    }

    [Fact]
    public void Counts_UseFullIntervalsOnly() =>
        Assert.Equal(new[] { 2, 1 }, Dataset.CountsPerInterval(new double[] { 0, 5, 12, 25 }, 10));

    [Fact]
    public void Compare_MatchesFormulaForMG1()
    {
        var f = QueuingModels.MG1(.06, .1, .3);
        var rows = Generator.Compare(f, 20, 5000, new("poisson", 1 / .06, 1), new("normal", 10, .3), new(12345), new(987654321));
        Assert.InRange(rows.Single(x => x.Measure == "Wq").DifferencePercent, -6, 6);
    }

    [Fact]
    public void Formulas_ConfidenceHalfWidth() =>
        Assert.Equal(4.303 * 1 / Math.Sqrt(3), Formulas.ConfidenceHalfWidth(new double[] { 1, 2, 3 }), 3);
}