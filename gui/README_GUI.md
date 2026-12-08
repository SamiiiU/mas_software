# Queuing Model Simulator - Graphical Version

A Windows desktop application that calculates four single-server and multi-server
queuing models, with a three-step guided interface and animated results.

**Subject:** Modeling and Simulation (MAS)
**Technology:** C# with WPF (Windows Presentation Foundation)
**Extra software needed:** None

---

## 1. How to run it

**Double-click `RUN_SIMULATOR.bat`** in the main project folder.

That is all. If `QueuingSimulator.exe` is missing for any reason, the script rebuilds
it automatically using the C# compiler that is already inside Windows, then starts it.

You can also double-click `QueuingSimulator.exe` directly.

---

## 2. How the program works

The app guides the user through three screens.

### Screen 1 - Choose the server type

| Choice | Meaning |
|--------|---------|
| **SINGLE SERVER** | Only one server, such as one doctor or one cashier |
| **MULTI SERVER** | Two or more servers sharing one waiting line |

### Screen 2 - Choose the model

If Single Server was chosen:

| Model | Arrivals | Service | Formula used |
|-------|----------|---------|--------------|
| **M/M/1** | Random (exponential) | Random (exponential) | `Lq = Rho^2 / (1 - Rho)` |
| **M/G/1** | Random (exponential) | General - uses real variance | Pollaczek-Khinchine |
| **G/G/1** | General - uses real variance | General - uses real variance | Marchal approximation |

If Multi Server was chosen:

| Model | Arrivals | Service | Formula used |
|-------|----------|---------|--------------|
| **M/M/c** | Random (exponential) | Random (exponential) | Erlang C |

### Screen 3 - Enter the values

The user types only **Lambda** and **Mu**. Everything else is calculated.

Two extra boxes appear only when the chosen model actually needs them:

| Box | Appears for | What it means |
|-----|-------------|---------------|
| **c** | M/M/c | How many servers share the waiting line |
| **Cs** | M/G/1 and G/G/1 | Variation of the service times |
| **Ca** | G/G/1 only | Variation of the arrival times |

Leaving Ca and Cs at **1.0** makes those models give exactly the same answer as M/M/1,
because an exponential distribution always has C = 1. That is a useful check to show
the teacher: it proves the formulas are implemented correctly.

---

## 3. What the results show

| Output | Meaning |
|--------|---------|
| **Rho** | How much of the time the server is busy |
| **Lq** | Average number of customers waiting in the queue |
| **Wq** | Average waiting time in the queue |
| **W** | Average total time in the system (waiting + service) |
| **L** | Average number of customers in the system |
| **Idle** | Fraction of time the server is free |
| **P0** | Probability the system is completely empty (M/M/c only) |
| **Erlang C** | Probability an arriving customer has to wait (M/M/c only) |

Below the numbers the app also shows:

- An animated **utilisation bar** that fills up to the value of Rho
- A **live queue picture** with the waiting customers and the servers
- The complete **step-by-step calculation**, with the formula and the working for
  every single step

If Rho comes out as 1 or more, the app does not show wrong numbers. It shows a clear
message explaining that the system is unstable and what to change.

---

## 4. The formulas

### Shared by every model
```
Rho (one server)    = Lambda / Mu
Rho (c servers)     = Lambda / (c x Mu)
Wq                  = Lq / Lambda
W                   = Wq + (1 / Mu)
L                   = Lambda x W          (Little's Law)
Idle                = 1 - Rho
```

### M/M/1
```
Lq = Rho^2 / (1 - Rho)
```

### M/G/1  (Pollaczek-Khinchine)
```
Sigma  = Cs x (1/Mu),   Sigma^2 = Var(S)
Lq     = (Lambda^2 x Sigma^2 + Rho^2) / (2 x (1 - Rho))
```

### G/G/1  (Marchal approximation)
```
Lq = Rho^2 (1 + Cs^2)(Ca^2 + Rho^2 Cs^2) / (2 (1 - Rho)(1 + Rho^2 Cs^2))
```

### M/G/c and G/G/c  (approximations)
```
Wq(M/G/c) = Wq(M/M/c) x (1 + Cs^2) / 2
Wq(G/G/c) = Wq(M/M/c) x (Ca^2 + Cs^2) / 2
```

### M/M/c  (Erlang C)
```
a   = Lambda / Mu
P0  = 1 / [ sum of a^k / k!  for k = 0..c-1   +   a^c / (c! x (1 - Rho)) ]
C   = (a^c / (c! x (1 - Rho))) x P0            <- Erlang C
Lq  = C x Rho / (1 - Rho)
```

---

## 5. Files

| File | What it is |
|------|------------|
| `gui/QueuingEngine.cs` | All the mathematics. No interface code at all. |
| `gui/MainWindow.cs` | The whole user interface and the animations. |
| `QueuingSimulator.exe` | The compiled program. |
| `RUN_SIMULATOR.bat` | Double-click this to run, rebuilds if needed. |

The two source files are kept separate on purpose, so the formulas are easy to find
and check without reading any interface code.

---

## 6. How it was tested

The engine was checked against an independent set of calculations:

- **M/G/1 with Cs = 1** gives exactly the same answer as M/M/1
- **G/G/1 with Ca = Cs = 1** gives exactly the same answer as M/M/1
- **M/M/c with c = 1** gives exactly the same answer as M/M/1
- **Erlang C** was cross-checked using two different forms of the formula
- **Little's Law** (`L = Lambda x W`) holds for all four models
- `Lq = Lambda x Wq` holds for all four models
- Unstable input (Rho >= 1) is caught and explained, never silently wrong
- Zero or negative input is rejected with a clear message
- M/M/c with 50 servers still computes without overflowing

---

## 7. Technical notes

| Property | Value |
|----------|-------|
| Framework | .NET Framework 4.0 (built into Windows 8, 10 and 11) |
| Architecture | x86, runs on both 32-bit and 64-bit Windows |
| External libraries | None |
| Compiler | `csc.exe`, which ships with Windows |

No NuGet packages, no installers and no downloads are needed. The program is built
only from parts that Windows already has.
