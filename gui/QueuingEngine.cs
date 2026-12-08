using System;

namespace QueuingSimulator
{
    // =================================================================
    //  QueuingEngine - all the mathematics of the four queuing models
    //
    //  This file contains NO user-interface code at all. It only does
    //  the calculations, so the formulas are easy to find and check.
    // =================================================================

    /// <summary>Holds every number produced by a queuing model.</summary>
    public class QueuingResult
    {
        public string ModelName;        // e.g. "M/M/1"
        public double Lambda;           // arrival rate (customers per unit time)
        public double Mu;               // service rate of ONE server
        public int Servers;             // how many servers (c)
        public double Ca;               // coefficient of variation of arrivals
        public double Cs;               // coefficient of variation of service

        public double Rho;              // server utilisation
        public double Lq;               // average number waiting in the queue
        public double Wq;               // average waiting time in the queue
        public double W;                // average total time in the system
        public double L;                // average number in the system
        public double IdleTime;         // fraction of time the server is free
        public double P0;               // probability the system is empty (M/M/c)
        public double ErlangC;          // probability an arrival has to wait (M/M/c)

        public bool IsStable;           // true when Rho < 1
        public string ErrorMessage;     // filled in when the input is invalid

        // Step-by-step working, shown in the "Steps" panel of the app
        public string[] Steps;
    }

    public static class QueuingEngine
    {
        /// <summary>
        /// Runs the chosen model and returns every performance measure.
        /// modelKey is one of: "MM1", "MG1", "GG1", "MMC".
        /// </summary>
        public static QueuingResult Calculate(string modelKey, double lambda, double mu,
                                              int servers, double ca, double cs)
        {
            QueuingResult r = new QueuingResult();
            r.Lambda = lambda;
            r.Mu = mu;
            r.Servers = servers;
            r.Ca = ca;
            r.Cs = cs;

            // ---------- input validation ----------
            if (lambda <= 0)
            {
                r.ErrorMessage = "Lambda must be greater than 0.";
                return r;
            }
            if (mu <= 0)
            {
                r.ErrorMessage = "Mu must be greater than 0.";
                return r;
            }
            if (servers < 1)
            {
                r.ErrorMessage = "The number of servers must be at least 1.";
                return r;
            }
            if (ca < 0 || cs < 0)
            {
                r.ErrorMessage = "Ca and Cs cannot be negative.";
                return r;
            }

            switch (modelKey)
            {
                case "MM1": return CalculateMM1(r);
                case "MG1": return CalculateMG1(r);
                case "GG1": return CalculateGG1(r);
                case "MMC": return CalculateMMC(r);
                case "MGC": return CalculateGeneralC(r, false);
                case "GGC": return CalculateGeneralC(r, true);
                default:
                    r.ErrorMessage = "Unknown model: " + modelKey;
                    return r;
            }
        }

        // =============================================================
        //  M/M/1
        //  Random arrivals, random (exponential) service, one server.
        //      Lq = Rho^2 / (1 - Rho)
        // =============================================================
        private static QueuingResult CalculateMM1(QueuingResult r)
        {
            r.ModelName = "M/M/1";
            r.Servers = 1;
            r.Rho = r.Lambda / r.Mu;

            if (r.Rho >= 1)
            {
                r.IsStable = false;
                r.ErrorMessage = "The system is UNSTABLE because Rho = "
                                 + Math.Round(r.Rho, 4) + " which is 1 or more.\n"
                                 + "Customers arrive faster than the server can finish them, "
                                 + "so the queue would grow forever.\n"
                                 + "Lower Lambda, raise Mu, or add more servers.";
                return r;
            }

            r.IsStable = true;
            r.Lq = (r.Rho * r.Rho) / (1 - r.Rho);
            r.Wq = r.Lq / r.Lambda;
            r.W = r.Wq + (1 / r.Mu);
            r.L = r.Lambda * r.W;
            r.IdleTime = 1 - r.Rho;
            r.P0 = 1 - r.Rho;             // for one server P0 is simply the idle fraction

            r.Steps = new string[]
            {
                "STEP 1  -  Server Utilisation (Rho)",
                "    Formula :  Rho = Lambda / Mu",
                "    Working :  " + F(r.Lambda, 6) + " / " + F(r.Mu, 6),
                "    Result  :  Rho = " + F(r.Rho, 6) + "   (" + F(r.Rho * 100, 2) + " %)",
                "",
                "STEP 2  -  Average number waiting in the queue (Lq)",
                "    Formula :  Lq = Rho^2 / (1 - Rho)",
                "    Working :  " + F(r.Rho * r.Rho, 6) + " / " + F(1 - r.Rho, 6),
                "    Result  :  Lq = " + F(r.Lq, 4) + " customers",
                "",
                "STEP 3  -  Average waiting time in the queue (Wq)",
                "    Formula :  Wq = Lq / Lambda",
                "    Working :  " + F(r.Lq, 4) + " / " + F(r.Lambda, 6),
                "    Result  :  Wq = " + F(r.Wq, 4) + " time units",
                "",
                "STEP 4  -  Average time in the system (W)",
                "    Formula :  W = Wq + (1 / Mu)",
                "    Working :  " + F(r.Wq, 4) + " + " + F(1 / r.Mu, 4),
                "    Result  :  W = " + F(r.W, 4) + " time units",
                "",
                "STEP 5  -  Average number in the system (L)",
                "    Formula :  L = Lambda x W        (Little's Law)",
                "    Working :  " + F(r.Lambda, 6) + " x " + F(r.W, 4),
                "    Result  :  L = " + F(r.L, 4) + " customers",
                "",
                "STEP 6  -  Idle Time",
                "    Formula :  Idle = 1 - Rho",
                "    Result  :  " + F(r.IdleTime, 6) + "   (" + F(r.IdleTime * 100, 2) + " %)"
            };
            return r;
        }

        // =============================================================
        //  M/G/1  -  Pollaczek-Khinchine formula
        //  Random arrivals, GENERAL service, one server.
        //      Sigma = Cs x E[S]   where E[S] = 1 / Mu,   Sigma^2 = Var(S)
        //      Lq = (Lambda^2 x Sigma^2 + Rho^2) / (2 x (1 - Rho))
        //  When Cs = 1 this gives exactly the same answer as M/M/1.
        // =============================================================
        private static QueuingResult CalculateMG1(QueuingResult r)
        {
            r.ModelName = "M/G/1";
            r.Servers = 1;
            r.Rho = r.Lambda / r.Mu;

            if (r.Rho >= 1)
            {
                r.IsStable = false;
                r.ErrorMessage = "The system is UNSTABLE because Rho = "
                                 + Math.Round(r.Rho, 4) + " which is 1 or more.\n"
                                 + "Lower Lambda, raise Mu, or add more servers.";
                return r;
            }

            r.IsStable = true;
            double meanService = 1 / r.Mu;
            double varService = (r.Cs * meanService) * (r.Cs * meanService);

            r.Lq = ((r.Lambda * r.Lambda * varService) + (r.Rho * r.Rho)) / (2 * (1 - r.Rho));
            r.Wq = r.Lq / r.Lambda;
            r.W = r.Wq + meanService;
            r.L = r.Lambda * r.W;
            r.IdleTime = 1 - r.Rho;
            r.P0 = 1 - r.Rho;

            r.Steps = new string[]
            {
                "STEP 1  -  Server Utilisation (Rho)",
                "    Formula :  Rho = Lambda / Mu",
                "    Result  :  Rho = " + F(r.Rho, 6) + "   (" + F(r.Rho * 100, 2) + " %)",
                "",
                "STEP 2  -  Variance of the service time",
                "    Mean service time  E[S] = 1 / Mu = " + F(meanService, 4),
                "    Formula :  Sigma = Cs x E[S],   Sigma^2 = Var(S)",
                "    Working :  (" + F(r.Cs, 4) + " x " + F(meanService, 4) + ")^2",
                "    Result  :  Sigma = " + F(r.Cs * meanService, 6) + ",   Sigma^2 = " + F(varService, 6),
                "",
                "STEP 3  -  Lq   (Pollaczek-Khinchine formula)",
                "    Formula :  Lq = (Lambda^2 x Sigma^2 + Rho^2) / (2 x (1 - Rho))",
                "    Working :  ((" + F(r.Lambda * r.Lambda, 6) + " x " + F(varService, 6)
                              + ") + " + F(r.Rho * r.Rho, 6) + ") / " + F(2 * (1 - r.Rho), 6),
                "    Result  :  Lq = " + F(r.Lq, 4) + " customers",
                "",
                "STEP 4  -  Wq",
                "    Formula :  Wq = Lq / Lambda",
                "    Result  :  Wq = " + F(r.Wq, 4) + " time units",
                "",
                "STEP 5  -  W",
                "    Formula :  W = Wq + (1 / Mu)",
                "    Result  :  W = " + F(r.W, 4) + " time units",
                "",
                "STEP 6  -  L",
                "    Formula :  L = Lambda x W        (Little's Law)",
                "    Result  :  L = " + F(r.L, 4) + " customers",
                "",
                "NOTE: With Cs = 1 this model gives exactly the same answer as M/M/1,",
                "      because an exponential distribution always has Cs = 1."
            };
            return r;
        }

        // =============================================================
        //  G/G/1  -  Marchal approximation (course formula sheet)
        //  GENERAL arrivals, GENERAL service, one server.
        //      Lq = Rho^2 (1 + Cs^2)(Ca^2 + Rho^2 Cs^2) / (2 (1 - Rho)(1 + Rho^2 Cs^2))
        //  When Ca = Cs = 1 this gives exactly the same answer as M/M/1.
        // =============================================================
        private static QueuingResult CalculateGG1(QueuingResult r)
        {
            r.ModelName = "G/G/1";
            r.Servers = 1;
            r.Rho = r.Lambda / r.Mu;

            if (r.Rho >= 1)
            {
                r.IsStable = false;
                r.ErrorMessage = "The system is UNSTABLE because Rho = "
                                 + Math.Round(r.Rho, 4) + " which is 1 or more.\n"
                                 + "Lower Lambda, raise Mu, or add more servers.";
                return r;
            }

            r.IsStable = true;
            double meanService = 1 / r.Mu;
            double rho2 = r.Rho * r.Rho, ca2 = r.Ca * r.Ca, cs2 = r.Cs * r.Cs;

            // Marchal:  Lq = Rho^2 (1 + Cs^2)(Ca^2 + Rho^2 Cs^2) / (2 (1 - Rho)(1 + Rho^2 Cs^2))
            double top = rho2 * (1 + cs2) * (ca2 + rho2 * cs2);
            double bottom = 2 * (1 - r.Rho) * (1 + rho2 * cs2);
            r.Lq = top / bottom;
            r.Wq = r.Lq / r.Lambda;
            r.W = r.Wq + meanService;
            r.L = r.Lambda * r.W;
            r.IdleTime = 1 - r.Rho;
            r.P0 = 1 - r.Rho;

            r.Steps = new string[]
            {
                "STEP 1  -  Server Utilisation (Rho)",
                "    Formula :  Rho = Lambda / Mu",
                "    Result  :  Rho = " + F(r.Rho, 6) + "   (" + F(r.Rho * 100, 2) + " %)",
                "",
                "STEP 2  -  Squared variation",
                "    Ca^2 = " + F(ca2, 6) + ",   Cs^2 = " + F(cs2, 6),
                "",
                "STEP 3  -  Lq   (Marchal approximation)",
                "    Formula :  Lq = Rho^2 (1 + Cs^2)(Ca^2 + Rho^2 Cs^2) / (2 (1 - Rho)(1 + Rho^2 Cs^2))",
                "    Working :  " + F(top, 6) + " / " + F(bottom, 6),
                "    Result  :  Lq = " + F(r.Lq, 4) + " customers",
                "",
                "STEP 4  -  Wq",
                "    Formula :  Wq = Lq / Lambda",
                "    Result  :  Wq = " + F(r.Wq, 4) + " time units",
                "",
                "STEP 5  -  W",
                "    Formula :  W = Wq + (1 / Mu)",
                "    Result  :  W = " + F(r.W, 4) + " time units",
                "",
                "STEP 6  -  L",
                "    Formula :  L = Lambda x W        (Little's Law)",
                "    Result  :  L = " + F(r.L, 4) + " customers",
                "",
                "NOTE: G/G/1 has no exact formula, so this is Marchal's approximation",
                "      (course formula sheet). With Ca = Cs = 1 it matches M/M/1 exactly."
            };
            return r;
        }

        // =============================================================
        //  M/M/c  -  multi-server, exact (Erlang C)
        //      Rho = Lambda / (c x Mu)
        //      a   = Lambda / Mu
        //      P0  = 1 / [ sum(a^k / k!) for k=0..c-1  +  a^c / (c! (1-Rho)) ]
        //      C   = (a^c / (c! (1-Rho))) x P0            <- Erlang C
        //      Lq  = C x Rho / (1 - Rho)
        // =============================================================
        private static QueuingResult CalculateMMC(QueuingResult r)
        {
            int c = r.Servers;
            r.ModelName = "M/M/" + c;
            r.Rho = r.Lambda / (c * r.Mu);

            if (r.Rho >= 1)
            {
                r.IsStable = false;
                r.ErrorMessage = "The system is UNSTABLE because Rho = "
                                 + Math.Round(r.Rho, 4) + " which is 1 or more.\n"
                                 + "With " + c + " server(s) the total service rate is "
                                 + Math.Round(c * r.Mu, 6) + ", which is less than Lambda.\n"
                                 + "Add more servers, lower Lambda, or raise Mu.";
                return r;
            }

            r.IsStable = true;
            double a = r.Lambda / r.Mu;      // offered load

            // sum of a^k / k!  for k = 0 .. c-1
            double sum = 0;
            double term = 1;                 // a^0 / 0! = 1
            for (int k = 0; k < c; k++)
            {
                if (k > 0) term = term * a / k;   // builds a^k / k! without big numbers
                sum = sum + term;
            }

            // last term:  a^c / (c! (1 - Rho))
            double lastTerm = term * a / c / (1 - r.Rho);

            r.P0 = 1 / (sum + lastTerm);
            r.ErlangC = lastTerm * r.P0;
            r.Lq = r.ErlangC * r.Rho / (1 - r.Rho);
            r.Wq = r.Lq / r.Lambda;
            r.W = r.Wq + (1 / r.Mu);
            r.L = r.Lambda * r.W;
            r.IdleTime = 1 - r.Rho;

            r.Steps = new string[]
            {
                "STEP 1  -  Offered load (a)",
                "    Formula :  a = Lambda / Mu",
                "    Working :  " + F(r.Lambda, 6) + " / " + F(r.Mu, 6),
                "    Result  :  a = " + F(a, 6),
                "",
                "STEP 2  -  Server Utilisation (Rho)",
                "    Formula :  Rho = Lambda / (c x Mu)",
                "    Working :  " + F(r.Lambda, 6) + " / (" + c + " x " + F(r.Mu, 6) + ")",
                "    Result  :  Rho = " + F(r.Rho, 6) + "   (" + F(r.Rho * 100, 2) + " %)",
                "",
                "STEP 3  -  P0   (probability the system is completely empty)",
                "    Formula :  P0 = 1 / [ sum of a^k/k! for k=0..c-1  +  a^c / (c! (1-Rho)) ]",
                "    Working :  1 / (" + F(sum, 6) + " + " + F(lastTerm, 6) + ")",
                "    Result  :  P0 = " + F(r.P0, 6),
                "",
                "STEP 4  -  Erlang C   (probability an arrival has to wait)",
                "    Formula :  C = (a^c / (c! (1-Rho))) x P0",
                "    Working :  " + F(lastTerm, 6) + " x " + F(r.P0, 6),
                "    Result  :  C = " + F(r.ErlangC, 6) + "   (" + F(r.ErlangC * 100, 2) + " %)",
                "",
                "STEP 5  -  Lq",
                "    Formula :  Lq = C x Rho / (1 - Rho)",
                "    Working :  " + F(r.ErlangC, 6) + " x " + F(r.Rho, 4) + " / " + F(1 - r.Rho, 4),
                "    Result  :  Lq = " + F(r.Lq, 4) + " customers",
                "",
                "STEP 6  -  Wq",
                "    Formula :  Wq = Lq / Lambda",
                "    Result  :  Wq = " + F(r.Wq, 4) + " time units",
                "",
                "STEP 7  -  W",
                "    Formula :  W = Wq + (1 / Mu)",
                "    Result  :  W = " + F(r.W, 4) + " time units",
                "",
                "STEP 8  -  L",
                "    Formula :  L = Lambda x W        (Little's Law)",
                "    Result  :  L = " + F(r.L, 4) + " customers",
                "",
                "NOTE: With c = 1 this model reduces exactly to M/M/1."
            };
            return r;
        }

        // =============================================================
        //  M/G/c and G/G/c  -  multi-server approximations (formula sheet)
        //      Wq(M/G/c) = Wq(M/M/c) x (1 + Cs^2) / 2
        //      Wq(G/G/c) = Wq(M/M/c) x (Ca^2 + Cs^2) / 2
        //      Lq = Lambda x Wq,  W = Wq + 1/Mu,  L = Lambda x W
        //  With Cs = 1 (and Ca = 1) both give exactly the M/M/c answer.
        // =============================================================
        private static QueuingResult CalculateGeneralC(QueuingResult r, bool general)
        {
            int c = r.Servers;
            // M/M/c first: gives Rho, P0, Erlang C and Wq(M/M/c), or the unstable message
            QueuingResult m = CalculateMMC(r);
            if (!m.IsStable) return m;

            double wqMMc = m.Wq;
            double factor = general ? ((r.Ca * r.Ca) + (r.Cs * r.Cs)) / 2 : (1 + (r.Cs * r.Cs)) / 2;

            m.ModelName = (general ? "G/G/" : "M/G/") + c;
            m.Wq = wqMMc * factor;
            m.Lq = r.Lambda * m.Wq;
            m.W = m.Wq + (1 / r.Mu);
            m.L = r.Lambda * m.W;

            string formula = general ? "Wq(G/G/c) = Wq(M/M/c) x (Ca^2 + Cs^2) / 2"
                                     : "Wq(M/G/c) = Wq(M/M/c) x (1 + Cs^2) / 2";
            string working = general ? F(wqMMc, 4) + " x (" + F(r.Ca, 4) + "^2 + " + F(r.Cs, 4) + "^2) / 2"
                                     : F(wqMMc, 4) + " x (1 + " + F(r.Cs, 4) + "^2) / 2";
            m.Steps = new string[]
            {
                "STEP 1  -  Offered load (a)",
                "    Formula :  a = Lambda / Mu",
                "    Result  :  a = " + F(r.Lambda / r.Mu, 6),
                "",
                "STEP 2  -  Server Utilisation (Rho)",
                "    Formula :  Rho = Lambda / (c x Mu)",
                "    Result  :  Rho = " + F(m.Rho, 6) + "   (" + F(m.Rho * 100, 2) + " %)",
                "",
                "STEP 3  -  P0 and Wq of M/M/" + c,
                "    P0 = " + F(m.P0, 6) + ",   Wq(M/M/" + c + ") = " + F(wqMMc, 4) + " time units",
                "",
                "STEP 4  -  Wq   (" + (general ? "G/G/c" : "M/G/c") + " approximation)",
                "    Formula :  " + formula,
                "    Working :  " + working,
                "    Result  :  Wq = " + F(m.Wq, 4) + " time units",
                "",
                "STEP 5  -  Lq",
                "    Formula :  Lq = Lambda x Wq",
                "    Result  :  Lq = " + F(m.Lq, 4) + " customers",
                "",
                "STEP 6  -  W",
                "    Formula :  W = Wq + (1 / Mu)",
                "    Result  :  W = " + F(m.W, 4) + " time units",
                "",
                "STEP 7  -  L",
                "    Formula :  L = Lambda x W        (Little's Law)",
                "    Result  :  L = " + F(m.L, 4) + " customers",
                "",
                "NOTE: This is an approximation. With " + (general ? "Ca = Cs = 1" : "Cs = 1")
                    + " it gives exactly the M/M/c answer."
            };
            return m;
        }

        /// <summary>Short helper so the formula text stays readable.</summary>
        private static string F(double value, int digits)
        {
            return Math.Round(value, digits).ToString();
        }
    }
}
