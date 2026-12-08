# MAS Simulator

Queuing models and discrete event simulation (DES), built for the **Modeling and
Simulation** course, Department of Computer Science, University of Karachi.
Course supervisor: Dr. Shaista Rais.

- [What it does](#what-it-does)
- [Quick start](#quick-start)
- [User guide](#user-guide)
- [Developer guide](#developer-guide)
- [Status](#status)

## What it does

```
data -> chi-square test -> six queuing models -> simulation -> comparison
```

| Screen | What you can do |
|---|---|
| **Data** | Edit the table, upload or download CSV, see Lambda, Mu, Ca, Cs, histograms and CDF tables (probability, cumulative probability, random number ranges) |
| **Chi-square** | Test Poisson (times or counts), Uniform or Normal: bins, observed, expected, result |
| **Models** | M/M/1, M/G/1, G/G/1, M/M/c, M/G/c, G/G/c with step-by-step working; you enter standard deviations and Ca = σa λ, Cs = σs μ are calculated |
| **Simulation** | With or without priority; LCG random numbers or dataset replay; customer table, event log, Gantt chart, graphs (wait, inter-arrival vs time, turnaround, queue length), animated replay |
| **Compare** | Simulation against the formula, with 95% confidence intervals |
| **About** | The course, why the software is useful, a user manual and the group members |

| Part | Technology |
|---|---|
| Calculations | C# (.NET 10), Math.NET Numerics |
| API | ASP.NET Core (C#) |
| Screens | Next.js, TypeScript, Tailwind CSS, Recharts |
| Tests | xUnit (C#) |

## Quick start

Install these first:

- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- [Node.js 22](https://nodejs.org)

```
git clone https://github.com/SamiiiU/mas_software.git
cd mas_software
```

**Desktop app (Windows, recommended):** double-click `BUILD_DESKTOP.bat` once. It builds
everything into the `desktop` folder (the first time takes a few minutes). Then double-click
**`desktop\MAS_Simulator.exe`**. It opens in its own window and closes cleanly. To give the app
to someone, copy the whole `desktop` folder; their PC needs the .NET 10 runtime (Desktop and
ASP.NET Core) and Microsoft Edge WebView2, which Windows 10/11 normally has.

**In the browser (Windows):** double-click `RUN_APP.bat`, then open **http://localhost:5199**
(refresh if it opened too early). Close the black window to stop the app.

**Any system:**

```
cd web
npm ci
npm run build
```

Copy everything inside `web/out` into `src/Mas.Web/wwwroot` (create that folder), then:

```
cd ../src/Mas.Web
dotnet run --no-launch-profile --urls http://localhost:5199
```

| Problem | Fix |
|---|---|
| `dotnet` or `npm` not found | Install the tools above, then open a new terminal |
| Port 5199 already in use | Stop the other copy of the app |
| Page shows an old version | Press Ctrl + F5 |
| "Cannot reach the C# program" | The server is not running |
| No animations | Your system asks for reduced motion |
| Desktop app shows "could not start" | Run `BUILD_DESKTOP.bat` again; install the .NET 10 runtime |

## User guide

1. **Data:** use the sample or your own. A CSV needs these columns, with arrivals in
   order. Click **Apply changes** after editing. Below the data you see Lambda, Mu, Ca, Cs,
   histograms and the **CDF tables**: probability = frequency / n, cumulative = running
   total, and the random number range of each value.

   ```
   ArrivalTime,ServiceTime_Min
   07:10,10
   07:18,6
   ```

2. **Chi-square:** choose a distribution and data, then **Run test**. If the statistic
   is below the critical value, H0 is accepted (statistically, "not rejected").
   A warning appears when expected counts are below 5.
3. **Models:** M means Poisson arrivals or exponential service; G means any
   distribution. Enter Lambda, Mu, the standard deviations of inter-arrival and service
   times (σa, σs) and `c`, the number of servers. Ca = σa x Lambda and Cs = σs x Mu are
   calculated and shown in the steps. Click **Calculate**.
4. **Simulation:** choose **Random numbers** or **Replay the dataset**, the number of
   servers, and **Queue discipline**: without priority (FCFS) or with priority. Then click
   **Run simulation**. Press **Play simulation** above the Gantt chart to watch it.
   With priority, each customer gets a priority from its own LCG numbers:
   1 + floor(R x levels), where 1 is highest. A customer in service is never interrupted.
5. **Compare:** the model is chosen from your settings, for example Poisson arrivals
   with Normal service is M/G/1. Compare uses FCFS, because the formulas have no priority.
6. **About:** course details, a short user manual and the group members.

| Symbol | Meaning |
|---|---|
| Lambda, Mu | Arrival rate; service rate of one server |
| Ca, Cs | Standard deviation / mean of inter-arrival and service times |
| Rho | Server utilisation (the formulas need Rho below 1) |
| Lq, L | Average number waiting; in the system |
| Wq, W | Average wait; total time in the system (turnaround) |

## Developer guide

### Folders

```
BUILD_DESKTOP.bat        Build the desktop app into desktop/MAS_Simulator.exe
RUN_APP.bat              Build and run in the browser
data/                    Sample dataset (Hospital_Dataset.csv) and the older Excel workbook
src/
  Mas.Core/              All calculations
    Formulas.cs            EVERY formula, with comments
    QueuingModels.cs       Six models and their steps
    Dataset.cs, CsvData.cs Data and CSV
    ChiSquare.cs           Chi-square tests
    RandomNumbers.cs       LCG
    Generator.cs           Random times, replications
    Simulation.cs          DES
    ChartData.cs           Numbers for graphs
    CdfTable.cs            CDF table: frequency, probability, cumulative, R ranges
  Mas.Web/Program.cs     API; also serves the screens
  Mas.Desktop/Program.cs Desktop window: starts Mas.Web and shows the screens (WebView2)
  Mas.Tests/             Tests
web/                     Next.js screens (display only)
  app/page.tsx             Sidebar and tab switching only
  app/globals.css          Colours, layout, animations
  tabs/                    One file per screen: DataTab, ChiSquareTab, ModelsTab,
                           SimulationTab, CompareTab, AboutTab (group members)
  components/              Shared pieces: ui (boxes, tables), charts, gantt,
                           loading screen, shared (settings, histogram)
  lib/api.ts               Calls to the C# program
gui/ + RUN_SIMULATOR.bat Small WPF formula calculator (QueuingSimulator.exe): the 6 models
                         with steps only, no simulation or graphs. Same results as the main app
```

### How to change things

| Change | Where |
|---|---|
| A formula | `Formulas.cs`. For queuing formulas, also its `Text...` and `Work...` lines, which the app shows |
| A new model | Formula in `Formulas.cs`, model in `QueuingModels.cs`, `/api/models` in `Program.cs`, then a test |
| A new random distribution | `Formulas.cs`, `Generator.cs`, `TIME_TYPES` in `components/shared.tsx` |
| Group members | `MEMBERS` in `web/tabs/AboutTab.tsx` |
| Default dataset | `data/Hospital_Dataset.csv` |
| Loading screen time | `MIN_TIME` in `web/components/loading.tsx` |

Rules: calculations stay in C#, each formula exists once, and every change gets a test.
After changing anything, run `RUN_APP.bat` or `BUILD_DESKTOP.bat` again.

### Test

```
cd src
dotnet test
cd ../web
npm run lint
npm run build
```

### API

| Method and path | Purpose |
|---|---|
| GET `/api/sample` | Sample dataset |
| POST `/api/csv`, `/api/analyse` | Read a CSV; calculate Lambda, Mu, Ca, Cs |
| POST `/api/chi` | Chi-square test |
| POST `/api/models`, `/api/curve` | Six models; wait against utilisation |
| POST `/api/simulate`, `/api/replay` | Random simulation; dataset replay |
| POST `/api/compare` | Simulation against formula |
| POST `/api/histogram` | Histogram counts |
| POST `/api/cdf` | CDF table of a list of times |

Wrong input returns status 400 with `{ "error": "message" }`. Request formats are the
records at the end of `Program.cs`.

### Methods

| Part | Method |
|---|---|
| M/M/1, M/M/c | Exact |
| M/G/1 | Pollaczek-Khinchine, exact |
| G/G/1 | Marchal approximation (course notes) |
| M/G/c | Wq(M/M/c) x (1 + Cs^2) / 2, approximation (formula sheet) |
| G/G/c | Wq(M/M/c) x (Ca^2 + Cs^2) / 2, approximation (formula sheet) |
| Random numbers | LCG: X(n+1) = (aX + c) mod m |
| Times | Poisson (exponential times), Uniform U(a, b) with a and b entered, Normal |
| DES | Event list, one queue, c servers; FCFS or non-preemptive priority (1 = highest) |

### Deployment

The app is one .NET program that also serves the screens, so it needs a host that runs
.NET or Docker. Static hosting alone is not enough.

```
dotnet publish src/Mas.Web -c Release -o publish
cd publish
dotnet Mas.Web.dll --urls http://0.0.0.0:8080
```

Build the screens into `src/Mas.Web/wwwroot` first (see Quick start). The
program must start from inside `publish`. It stores no uploaded data.

## Status

**Done:** six screens (Data, Chi-square, Models, Simulation, Compare, About), all six
models, chi-square, LCG, DES with and without priority, Gantt charts, graphs (wait,
inter-arrival vs time, turnaround, queue length), CDF tables, animations, light theme, desktop app, 31 automated tests.

**Left:** hosting, final report.

**Known limits**

- The sample has only 20 customers, so chi-square expected counts fall below 5.
- The origin of the sample data is not confirmed. Do not describe it as observed data
  until it is.
- Normal times below 0 become 0, which shifts averages when Ca or Cs is large.
- The formulas assume a steady state; seven sample customers arrive before opening time.
- The older Excel workbook uses Kingman for G/G/1, so its G/G/1 result differs from the app,
  which uses Marchal.
- Paths in the README files of the older versions may be out of date.

  
## Group Members (Seat Number Wise)
  
- Aaisha Iqbal | B23110006001

- Abdul Rehman | B23110006005

- Arhum Farooq | B23110006017

- Haleema Fatima | B23110006036

- Javeria Amir | B23110006049

- Layan Hassan | B23110006056

- Muhammad Ali | B23110006087

- Muneeb Roshan | B23110006125

- Sami Ullah | B23110006146

  
