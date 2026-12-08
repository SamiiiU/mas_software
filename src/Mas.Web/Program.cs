// The C# web program. It does two jobs:
//   1. serves the screens (files in wwwroot)
//   2. answers /api/... requests by calling the calculations in Mas.Core
using Mas.Core;

// ===== Setup =====
var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(o => o.Limits.MaxRequestBodySize = 2_000_000);
// Invalid JSON values reach the error message below instead of an empty reply
builder.Services.Configure<RouteHandlerOptions>(o => o.ThrowOnBadRequest = true);
// Allows the development client (npm run dev, port 3000) to call this program
builder.Services.AddCors(o => o.AddDefaultPolicy(p => p.WithOrigins("http://localhost:3000").AllowAnyHeader().AllowAnyMethod()));
var app = builder.Build();

// ===== Error handling: wrong input becomes a clear message instead of a crash
app.Use(async (context, next) =>
{
    try { await next(); }
    catch (Exception ex) when (ex is ArgumentException or BadHttpRequestException or NullReferenceException)
    {
        context.Response.StatusCode = 400;
        string message = ex is ArgumentException and not ArgumentNullException ? ex.Message : "Some values are missing or are not valid numbers.";
        await context.Response.WriteAsJsonAsync(new { error = message });
    }
});
// ===== Screens =====
app.UseCors();
app.UseDefaultFiles();
// Always check for a newer page, so an update is never hidden by the browser cache
app.UseStaticFiles(new StaticFileOptions { OnPrepareResponse = f => f.Context.Response.Headers.CacheControl = "no-cache" });

// ===== Data =====
app.MapGet("/api/sample", () => CsvData.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Hospital_Dataset.csv"))));
app.MapPost("/api/csv", (TextInput q) => CsvData.Parse(q.Text ?? ""));
app.MapPost("/api/analyse", (DataInput q) => Dataset.Analyse(q.Arrivals, q.Service));

// CDF table of any list of times
app.MapPost("/api/cdf", (HistInput q) => CdfTable.Build(q.Data ?? []));

// ===== Queuing models =====
// Each model answers on its own, so one unstable model does not hide the others
// The screen sends standard deviations; Ca and Cs are worked out here and shown as the first steps
app.MapPost("/api/models", (ModelInput q) =>
{
    var (ca, cs, caStep, csStep) = Variation(q);
    return new[]
    {
        Try("M/M/1", () => QueuingModels.MM1(q.Lambda, q.Mu)),
        Try("M/G/1", () => QueuingModels.MG1(q.Lambda, q.Mu, cs), csStep),
        Try("G/G/1", () => QueuingModels.GG1(q.Lambda, q.Mu, ca, cs), caStep, csStep),
        Try("M/M/c", () => QueuingModels.MMc(q.Lambda, q.Mu, q.C)),
        Try("M/G/c", () => QueuingModels.MGc(q.Lambda, q.Mu, q.C, cs), csStep),
        Try("G/G/c", () => QueuingModels.GGc(q.Lambda, q.Mu, q.C, ca, cs), caStep, csStep),
    };
});

// ===== Graphs =====
app.MapPost("/api/histogram", (HistInput q) => ChartData.Histogram(q.Data, q.Classes));
app.MapPost("/api/curve", (ModelInput q) => { var (ca, cs, _, _) = Variation(q); return ChartData.WaitCurve(q.Mu, ca, cs, q.C); });

// ===== Chi-square =====
app.MapPost("/api/chi", (ChiInput q) => q.Kind switch
{
    "uniform" => ChiSquare.Uniform(q.Data, q.A, q.B, q.Classes, q.Alpha),
    "exponential" => ChiSquare.Exponential(q.Data, q.Upper ?? [], q.Alpha),
    "normal" => ChiSquare.Normal(q.Data, q.Classes, q.Alpha),
    "poisson" => ChiSquare.Poisson(Dataset.CountsPerInterval(q.Data, q.Interval), q.Classes - 1, q.Alpha),
    _ => throw new ArgumentException("Unknown distribution."),
});

// ===== Simulation =====
// Replay: the dataset's own arrival and service times
app.MapPost("/api/replay", (ReplayInput q) =>
    q.Arrivals.Length <= Generator.MaxCustomers
        ? Simulation.Run(q.Arrivals, q.Service, q.C, q.Opening, PriorityList(q.Arrivals.Length, q.Priority))
        : throw new ArgumentException("Too many customers."));

// Simulate: times from LCG random numbers
app.MapPost("/api/simulate", (SimInput q) =>
{
    var draws = Generator.Generate(q.N, q.Arrival, q.Service, New(q.ArrivalLcg), New(q.ServiceLcg));
    var priorities = q.Priority == null ? null : Generator.Priorities(q.N, q.Priority);
    var result = Simulation.Run(draws.Select(d => d.Arrival).ToArray(), draws.Select(d => d.Service).ToArray(), q.C, null, priorities?.Select(p => p.Priority).ToArray());
    bool repeats = Generator.Repeats(draws);
    int zeroTimes = Generator.ZeroTimes(draws, q.Arrival.Kind, q.Service.Kind);
    return new { draws, result, repeats, zeroTimes, priorities };
});

// Compare: several simulation runs against the matching formula
app.MapPost("/api/compare", (SimInput q) =>
{
    double lambda = Formulas.Rate(Generator.MeanOf(q.Arrival)), mu = Formulas.Rate(Generator.MeanOf(q.Service));
    bool ma = q.Arrival.Kind == "poisson", ms = q.Service.Kind == "poisson";
    double ca = Generator.CvOf(q.Arrival), cs = Generator.CvOf(q.Service);
    // pick the model that matches the chosen time types
    QueuingResult f = (ma, ms, q.C) switch
    {
        (true, true, 1) => QueuingModels.MM1(lambda, mu),
        (true, false, 1) => QueuingModels.MG1(lambda, mu, cs),
        (false, _, 1) => QueuingModels.GG1(lambda, mu, ca, cs),
        (true, true, _) => QueuingModels.MMc(lambda, mu, q.C),
        (true, false, _) => QueuingModels.MGc(lambda, mu, q.C, cs),
        _ => QueuingModels.GGc(lambda, mu, q.C, ca, cs),
    };
    return new { model = f.Model, rows = Generator.Compare(f, q.Runs, q.N, q.Arrival, q.Service, q.ArrivalLcg, q.ServiceLcg) };
});

app.Run();

// ===== Helpers and request formats =====

// Priorities for the replay, or null when priority is off
static int[]? PriorityList(int n, PrioritySetting? p) => p == null ? null : Generator.Priorities(n, p).Select(x => x.Priority).ToArray();

// Builds an LCG from the settings sent by the screens
static Lcg New(LcgSetting s) => new(s.Seed, s.A, s.C, s.M);

// Ca and Cs from the standard deviations, with the working
static (double Ca, double Cs, string CaStep, string CsStep) Variation(ModelInput q)
{
    if (!(q.SdA >= 0 && q.SdA <= 1e6) || !(q.SdS >= 0 && q.SdS <= 1e6))
        throw new ArgumentException("Standard deviations must be between 0 and 1,000,000.");
    double ca = Formulas.CvFromSd(q.SdA, q.Lambda), cs = Formulas.CvFromSd(q.SdS, q.Mu);
    string f(double x) => x.ToString("0.######", System.Globalization.CultureInfo.InvariantCulture);
    return (ca, cs, $"{Formulas.TextCa} = {f(q.SdA)} x {f(q.Lambda)} = {f(ca)}", $"{Formulas.TextCs} = {f(q.SdS)} x {f(q.Mu)} = {f(cs)}");
}

// Runs one model; an error becomes a message instead of stopping the others.
// "first" are extra steps shown before the model's own steps (Ca and Cs).
static ModelAnswer Try(string name, Func<QueuingResult> run, params string[] first)
{
    try { var r = run(); return new(name, r with { Steps = first.Concat(r.Steps).ToArray() }, null); }
    catch (ArgumentException ex) { return new(name, null, ex.Message); }
}

record ModelAnswer(string Name, QueuingResult? Result, string? Error);
record TextInput(string? Text);
record HistInput(double[] Data, int Classes);
record DataInput(double[] Arrivals, double[] Service);
record ModelInput(double Lambda, double Mu, double SdA, double SdS, int C);
record ChiInput(string Kind, double[] Data, double A, double B, int Classes, double[]? Upper, double Interval, double Alpha);
record ReplayInput(double[] Arrivals, double[] Service, int C, double? Opening, PrioritySetting? Priority);
record SimInput(int N, int C, int Runs, TimeSetting Arrival, TimeSetting Service, LcgSetting ArrivalLcg, LcgSetting ServiceLcg, PrioritySetting? Priority);
