using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace QueuingSimulator
{
    // =================================================================
    //  MainWindow - the whole user interface, built in code
    //
    //  The screen has three steps:
    //     Screen 1 : choose Single Server or Multi Server
    //     Screen 2 : choose the model (M/M/1, M/G/1, G/G/1, M/M/c, M/G/c or G/G/c)
    //     Screen 3 : enter Lambda and Mu, then see the results
    // =================================================================
    public class MainWindow : Window
    {
        // ---------- colour palette ----------
        static readonly Color BgDark      = (Color)ColorConverter.ConvertFromString("#0F1729");
        static readonly Color BgCard      = (Color)ColorConverter.ConvertFromString("#1A2440");
        static readonly Color BgCardHover = (Color)ColorConverter.ConvertFromString("#223052");
        static readonly Color AccentBlue  = (Color)ColorConverter.ConvertFromString("#4F8EF7");
        static readonly Color AccentCyan  = (Color)ColorConverter.ConvertFromString("#36D1DC");
        static readonly Color AccentGreen = (Color)ColorConverter.ConvertFromString("#3DD68C");
        static readonly Color AccentAmber = (Color)ColorConverter.ConvertFromString("#FFB84D");
        static readonly Color AccentRed   = (Color)ColorConverter.ConvertFromString("#FF6B6B");
        static readonly Color TextMain    = (Color)ColorConverter.ConvertFromString("#F0F4FF");
        static readonly Color TextDim     = (Color)ColorConverter.ConvertFromString("#8A99BD");

        // ---------- state the user is building up ----------
        string serverType = "";     // "SINGLE" or "MULTI"
        string modelKey = "";       // "MM1" / "MG1" / "GG1" / "MMC"
        string modelLabel = "";

        // ---------- controls we need to reach later ----------
        Grid rootGrid;
        Border stage;               // the card that holds the current screen
        TextBlock breadcrumb;
        TextBox txtLambda, txtMu, txtServers, txtCa, txtCs;
        StackPanel resultsPanel;
        TextBlock stepsText;
        Canvas queueCanvas;
        DispatcherTimer queueTimer;
        List<Ellipse> queueDots = new List<Ellipse>();

        [STAThread]
        public static void Main()
        {
            Application app = new Application();
            app.Run(new MainWindow());
        }

        public MainWindow()
        {
            Title = "Queuing Model Simulator";
            Width = 1280;
            Height = 800;
            MinWidth = 1060;
            MinHeight = 680;
            WindowStartupLocation = WindowStartupLocation.CenterScreen;

            // if the screen is small, start maximised so nothing is cut off
            if (SystemParameters.PrimaryScreenWidth < 1340
                || SystemParameters.PrimaryScreenHeight < 860)
            {
                WindowState = WindowState.Maximized;
            }
            Background = new SolidColorBrush(BgDark);
            FontFamily = new FontFamily("Segoe UI");

            BuildShell();
            ShowScreen1();
        }

        // =============================================================
        //  The outer shell: gradient header + a stage that swaps screens
        // =============================================================
        void BuildShell()
        {
            rootGrid = new Grid();
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            rootGrid.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            Content = rootGrid;

            // ----- header -----
            Border header = new Border();
            LinearGradientBrush g = new LinearGradientBrush();
            g.StartPoint = new Point(0, 0);
            g.EndPoint = new Point(1, 1);
            g.GradientStops.Add(new GradientStop(
                (Color)ColorConverter.ConvertFromString("#1E3A8A"), 0));
            g.GradientStops.Add(new GradientStop(
                (Color)ColorConverter.ConvertFromString("#0E7490"), 1));
            header.Background = g;
            header.Padding = new Thickness(28, 20, 28, 20);
            Grid.SetRow(header, 0);

            StackPanel hs = new StackPanel();
            TextBlock t1 = new TextBlock
            {
                Text = "QUEUING MODEL SIMULATOR",
                FontSize = 25,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White
            };
            t1.Effect = new DropShadowEffect
            {
                Color = Colors.Black, BlurRadius = 10, ShadowDepth = 2, Opacity = 0.5
            };
            TextBlock t2 = new TextBlock
            {
                Text = "Single Server and Multi Server Models  |  Modeling and Simulation (MAS)",
                FontSize = 12.5,
                Foreground = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#BFDBFE")),
                Margin = new Thickness(0, 4, 0, 0)
            };
            breadcrumb = new TextBlock
            {
                Text = "",
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(AccentCyan),
                Margin = new Thickness(0, 8, 0, 0)
            };
            hs.Children.Add(t1);
            hs.Children.Add(t2);
            hs.Children.Add(breadcrumb);
            header.Child = hs;
            rootGrid.Children.Add(header);

            // ----- stage -----
            stage = new Border { Margin = new Thickness(0) };
            Grid.SetRow(stage, 1);
            rootGrid.Children.Add(stage);
        }

        // =============================================================
        //  SCREEN 1 - Single Server or Multi Server
        // =============================================================
        void ShowScreen1()
        {
            breadcrumb.Text = "Step 1 of 3   >   Choose the server type";

            StackPanel page = new StackPanel
            {
                Margin = new Thickness(40, 40, 40, 40),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top
            };

            page.Children.Add(Heading("How many servers does your system have?"));
            page.Children.Add(SubText(
                "A server is anything that serves customers one at a time - a doctor, a cashier, a counter."));

            // One card measures:  330 (Width) + 26+26 (Padding) + 2+2 (Border)
            //                     + 14+14 (Margin)  =  414 px
            WrapPanel row = new WrapPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 30, 0, 0),
                Width = 2 * 414
            };

            row.Children.Add(BigCard(
                "SINGLE SERVER", "Only ONE server",
                "Example: one doctor in an OPD room,\none cashier at a shop counter",
                "M/M/1      M/G/1      G/G/1",
                AccentBlue, 1,
                delegate { serverType = "SINGLE"; AnimateOut(ShowScreen2); }));

            row.Children.Add(BigCard(
                "MULTI SERVER", "TWO or more servers",
                "Example: three doctors sharing\none waiting line, four bank tellers",
                "M/M/c     M/G/c     G/G/c",
                AccentCyan, 2,
                delegate { serverType = "MULTI"; AnimateOut(ShowScreen2); }));

            page.Children.Add(row);
            SwapStage(page);
        }

        // =============================================================
        //  SCREEN 2 - choose the model
        // =============================================================
        void ShowScreen2()
        {
            bool single = (serverType == "SINGLE");
            breadcrumb.Text = (single ? "Single Server" : "Multi Server")
                              + "   >   Step 2 of 3   >   Choose the model";

            StackPanel page = new StackPanel
            {
                Margin = new Thickness(30, 34, 30, 30),
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Top
            };

            page.Children.Add(Heading("Which queuing model do you want to use?"));
            page.Children.Add(SubText(
                "The first letter is the ARRIVAL pattern, the second is the SERVICE pattern, "
                + "and the number is how many servers.\nM means Markovian (completely random). "
                + "G means General (any shape, uses the real variance)."));

            // A WrapPanel grows to whatever width it is given, so it must be told
            // exactly how wide one row of cards is. Otherwise the cards drift to
            // one side of the page instead of sitting in the middle.
            //
            // One card measures:  236 (Width) + 20+20 (Padding) + 2+2 (Border)
            //                     + 8+8 (Margin)  =  296 px
            int cardCount = 3;
            double rowWidth = cardCount * 296;

            WrapPanel row = new WrapPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 26, 0, 0),
                Width = rowWidth
            };

            if (single)
            {
                row.Children.Add(ModelCard("M/M/1", "Random arrivals\nRandom service",
                    "The classic textbook model.\nAssumes everything is\nperfectly random.",
                    "Lq = Rho^2 / (1 - Rho)", AccentBlue, 1,
                    delegate { modelKey = "MM1"; modelLabel = "M/M/1"; AnimateOut(ShowScreen3); }));

                row.Children.Add(ModelCard("M/G/1", "Random arrivals\nGeneral service",
                    "Uses the REAL variation of\nthe service times instead\nof assuming it.",
                    "Pollaczek-Khinchine formula", AccentGreen, 2,
                    delegate { modelKey = "MG1"; modelLabel = "M/G/1"; AnimateOut(ShowScreen3); }));

                row.Children.Add(ModelCard("G/G/1", "General arrivals\nGeneral service",
                    "Assumes nothing at all.\nUses the real variation of\nBOTH arrivals and service.",
                    "Marchal approximation", AccentAmber, 3,
                    delegate { modelKey = "GG1"; modelLabel = "G/G/1"; AnimateOut(ShowScreen3); }));
            }
            else
            {
                row.Children.Add(ModelCard("M/M/c", "Random arrivals\nRandom service\nc servers",
                    "Several servers share ONE\nwaiting line. The exact\nmulti-server model.",
                    "Erlang C formula", AccentCyan, 1,
                    delegate { modelKey = "MMC"; modelLabel = "M/M/c"; AnimateOut(ShowScreen3); }));

                row.Children.Add(ModelCard("M/G/c", "Random arrivals\nGeneral service\nc servers",
                    "Uses the REAL variation of\nthe service times, with\nseveral servers.",
                    "Wq(M/M/c) x (1+Cs^2)/2", AccentGreen, 2,
                    delegate { modelKey = "MGC"; modelLabel = "M/G/c"; AnimateOut(ShowScreen3); }));

                row.Children.Add(ModelCard("G/G/c", "General arrivals\nGeneral service\nc servers",
                    "Uses the real variation of\nBOTH arrivals and service,\nwith several servers.",
                    "Wq(M/M/c) x (Ca^2+Cs^2)/2", AccentAmber, 3,
                    delegate { modelKey = "GGC"; modelLabel = "G/G/c"; AnimateOut(ShowScreen3); }));
            }

            page.Children.Add(row);
            page.Children.Add(BackButton(delegate { AnimateOut(ShowScreen1); }));
            SwapStage(page);
        }

        // =============================================================
        //  SCREEN 3 - inputs on the left, results on the right
        // =============================================================
        void ShowScreen3()
        {
            breadcrumb.Text = (serverType == "SINGLE" ? "Single Server" : "Multi Server")
                              + "   >   " + modelLabel + "   >   Step 3 of 3   >   Enter the values";

            // Clear any text boxes left over from a previous model, otherwise
            // DoCalculate would still be reading controls that are no longer
            // on the screen (for example Cs after switching from M/G/1 to M/M/c).
            txtLambda = null;
            txtMu = null;
            txtServers = null;
            txtCa = null;
            txtCs = null;

            Grid page = new Grid { Margin = new Thickness(22, 16, 22, 16) };
            page.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(330) });
            page.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // screen 3 fills the window, so it must not sit inside another scroller
            page.HorizontalAlignment = HorizontalAlignment.Stretch;
            page.VerticalAlignment = VerticalAlignment.Stretch;

            // ---------------- LEFT : inputs ----------------
            Border leftCard = Card();
            StackPanel left = new StackPanel();

            left.Children.Add(new TextBlock
            {
                Text = "INPUT PARAMETERS",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AccentCyan),
                Margin = new Thickness(0, 0, 0, 4)
            });
            left.Children.Add(new TextBlock
            {
                Text = "Model: " + modelLabel,
                FontSize = 19,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(TextMain),
                Margin = new Thickness(0, 0, 0, 16)
            });

            txtLambda = InputRow(left, "Lambda  (arrival rate)",
                "How many customers arrive per unit of time", "0.0974");
            txtMu = InputRow(left, "Mu  (service rate)",
                "How many customers ONE server can finish per unit of time", "0.1105");

            if (modelKey == "MMC" || modelKey == "MGC" || modelKey == "GGC")
            {
                txtServers = InputRow(left, "c  (number of servers)",
                    "How many servers share the same waiting line", "2");
            }

            bool needCs = (modelKey == "MG1" || modelKey == "GG1" || modelKey == "MGC" || modelKey == "GGC");
            bool needCa = (modelKey == "GG1" || modelKey == "GGC");

            if (needCs || needCa)
            {
                left.Children.Add(new Border
                {
                    Height = 1,
                    Background = new SolidColorBrush(
                        (Color)ColorConverter.ConvertFromString("#2A3A5C")),
                    Margin = new Thickness(0, 10, 0, 12)
                });
                left.Children.Add(new TextBlock
                {
                    Text = "VARIABILITY",
                    FontSize = 11,
                    FontWeight = FontWeights.Bold,
                    Foreground = new SolidColorBrush(AccentAmber),
                    Margin = new Thickness(0, 0, 0, 2)
                });
                left.Children.Add(new TextBlock
                {
                    Text = "C = Standard Deviation / Mean.  C = 1 means as random as "
                           + "exponential, C < 1 means more regular.",
                    FontSize = 10.5,
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = new SolidColorBrush(TextDim),
                    Margin = new Thickness(0, 0, 0, 10)
                });
            }

            if (needCa)
                txtCa = InputRow(left, "Ca  (arrival variation)",
                    "Leave it at 1 if you do not have real data", "1.0");
            if (needCs)
                txtCs = InputRow(left, "Cs  (service variation)",
                    "Leave it at 1 if you do not have real data", "1.0");

            Button calc = PrimaryButton("CALCULATE");
            calc.Margin = new Thickness(0, 18, 0, 0);
            calc.Click += delegate { DoCalculate(); };
            left.Children.Add(calc);

            Button back = BackButton(delegate { StopQueueAnimation(); AnimateOut(ShowScreen2); });
            back.Margin = new Thickness(0, 10, 0, 0);
            back.HorizontalAlignment = HorizontalAlignment.Stretch;
            left.Children.Add(back);

            leftCard.Child = left;
            Grid.SetColumn(leftCard, 0);
            page.Children.Add(leftCard);

            // ---------------- RIGHT : results ----------------
            ScrollViewer sv = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Margin = new Thickness(14, 0, 0, 0)
            };
            resultsPanel = new StackPanel();
            resultsPanel.Children.Add(Placeholder());
            sv.Content = resultsPanel;
            Grid.SetColumn(sv, 1);
            page.Children.Add(sv);

            SwapStage(page, false);
        }

        // =============================================================
        //  Run the calculation and build the results panel
        // =============================================================
        void DoCalculate()
        {
            // never let an unexpected problem close the whole program
            try { DoCalculateInner(); }
            catch (Exception ex)
            {
                if (resultsPanel != null)
                    Warn("Something went wrong while calculating:\n" + ex.Message);
            }
        }

        void DoCalculateInner()
        {
            double lambda, mu, ca = 1, cs = 1;
            int servers = 1;

            if (!TryRead(txtLambda, out lambda)) { Warn("Lambda must be a number, for example 0.0974."); return; }
            if (!TryRead(txtMu, out mu)) { Warn("Mu must be a number, for example 0.1105."); return; }
            if (txtServers != null)
            {
                double sv;
                if (!TryRead(txtServers, out sv) || sv < 1 || sv != Math.Floor(sv))
                { Warn("The number of servers must be a whole number of 1 or more."); return; }
                servers = (int)sv;
            }
            if (txtCa != null && !TryRead(txtCa, out ca)) { Warn("Ca must be a number, for example 1.0."); return; }
            if (txtCs != null && !TryRead(txtCs, out cs)) { Warn("Cs must be a number, for example 1.0."); return; }

            QueuingResult r = QueuingEngine.Calculate(modelKey, lambda, mu, servers, ca, cs);

            resultsPanel.Children.Clear();
            StopQueueAnimation();

            if (r.ErrorMessage != null)
            {
                resultsPanel.Children.Add(ErrorCard(r.ErrorMessage));
                FadeIn(resultsPanel, 0);
                return;
            }

            BuildResults(r);
        }

        void BuildResults(QueuingResult r)
        {
            // ----- status strip -----
            Border status = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(40, AccentGreen.R, AccentGreen.G, AccentGreen.B)),
                BorderBrush = new SolidColorBrush(AccentGreen),
                BorderThickness = new Thickness(0, 0, 0, 2),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(18, 12, 18, 12),
                Margin = new Thickness(0, 0, 0, 12)
            };
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
            sp.Children.Add(new TextBlock
            {
                Text = "SYSTEM IS STABLE",
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AccentGreen),
                VerticalAlignment = VerticalAlignment.Center
            });
            sp.Children.Add(new TextBlock
            {
                Text = "     Rho = " + Math.Round(r.Rho, 4) + "  which is less than 1",
                FontSize = 12.5,
                Foreground = new SolidColorBrush(TextMain),
                VerticalAlignment = VerticalAlignment.Center
            });
            status.Child = sp;
            resultsPanel.Children.Add(status);
            FadeIn(status, 0);

            // ----- utilisation bar -----
            resultsPanel.Children.Add(UtilisationBar(r));

            // ----- the five metric tiles -----
            WrapPanel tiles = new WrapPanel { Margin = new Thickness(0, 4, 0, 8) };
            tiles.Children.Add(Tile("Rho", "Server Utilisation", r.Rho, 4, AccentBlue,
                                    Math.Round(r.Rho * 100, 2) + " % busy"));
            tiles.Children.Add(Tile("Lq", "Customers waiting in queue", r.Lq, 4, AccentCyan, ""));
            tiles.Children.Add(Tile("Wq", "Waiting time in queue", r.Wq, 4, AccentAmber, "time units"));
            tiles.Children.Add(Tile("W", "Total time in system", r.W, 4, AccentGreen, "time units"));
            tiles.Children.Add(Tile("L", "Customers in system", r.L, 4, AccentBlue, ""));
            tiles.Children.Add(Tile("Idle", "Server is free", r.IdleTime, 4, TextDim,
                                    Math.Round(r.IdleTime * 100, 2) + " % idle"));
            if (modelKey == "MMC" || modelKey == "MGC" || modelKey == "GGC")
            {
                tiles.Children.Add(Tile("P0", "System completely empty", r.P0, 4, AccentGreen, ""));
                tiles.Children.Add(Tile("Erlang C", "Chance an arrival waits", r.ErlangC, 4, AccentAmber,
                                        Math.Round(r.ErlangC * 100, 2) + " %"));
            }
            resultsPanel.Children.Add(tiles);
            FadeIn(tiles, 120);

            // ----- live queue animation -----
            resultsPanel.Children.Add(QueueVisual(r));

            // ----- step by step working -----
            Border stepsCard = Card();
            stepsCard.Margin = new Thickness(0, 10, 0, 10);
            StackPanel stepsSp = new StackPanel();
            stepsSp.Children.Add(new TextBlock
            {
                Text = "STEP BY STEP CALCULATION",
                FontSize = 13,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AccentCyan),
                Margin = new Thickness(0, 0, 0, 10)
            });
            stepsText = new TextBlock
            {
                Text = string.Join("\n", r.Steps),
                FontFamily = new FontFamily("Consolas"),
                FontSize = 12.5,
                Foreground = new SolidColorBrush(TextMain),
                TextWrapping = TextWrapping.Wrap,
                LineHeight = 19
            };
            stepsSp.Children.Add(stepsText);
            stepsCard.Child = stepsSp;
            resultsPanel.Children.Add(stepsCard);
            FadeIn(stepsCard, 300);
        }

        // =============================================================
        //  Utilisation bar that grows with an animation
        // =============================================================
        UIElement UtilisationBar(QueuingResult r)
        {
            Border card = Card();
            card.Margin = new Thickness(0, 0, 0, 10);
            StackPanel sp = new StackPanel();

            sp.Children.Add(new TextBlock
            {
                Text = "SERVER UTILISATION",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(TextDim),
                Margin = new Thickness(0, 0, 0, 8)
            });

            Border track = new Border
            {
                Height = 26,
                CornerRadius = new CornerRadius(13),
                Background = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#0B1222"))
            };
            Grid inner = new Grid { HorizontalAlignment = HorizontalAlignment.Stretch };

            Color barColor = r.Rho < 0.7 ? AccentGreen : (r.Rho < 0.9 ? AccentAmber : AccentRed);
            Border fill = new Border
            {
                Height = 26,
                CornerRadius = new CornerRadius(13),
                HorizontalAlignment = HorizontalAlignment.Left,
                Width = 0
            };
            LinearGradientBrush fg = new LinearGradientBrush();
            fg.StartPoint = new Point(0, 0);
            fg.EndPoint = new Point(1, 0);
            fg.GradientStops.Add(new GradientStop(AccentBlue, 0));
            fg.GradientStops.Add(new GradientStop(barColor, 1));
            fill.Background = fg;
            fill.Effect = new DropShadowEffect
            { Color = barColor, BlurRadius = 16, ShadowDepth = 0, Opacity = 0.7 };

            TextBlock pct = new TextBlock
            {
                Text = "0 %",
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };

            inner.Children.Add(fill);
            inner.Children.Add(pct);
            track.Child = inner;
            sp.Children.Add(track);

            // animate the width once the control knows its size
            track.Loaded += delegate
            {
                double full = track.ActualWidth;
                DoubleAnimation da = new DoubleAnimation(0, full * r.Rho,
                    new Duration(TimeSpan.FromMilliseconds(900)));
                da.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
                fill.BeginAnimation(FrameworkElement.WidthProperty, da);
                AnimateNumber(pct, 0, r.Rho * 100, 2, " %", 900);
            };

            card.Child = sp;
            return card;
        }

        // =============================================================
        //  A live picture of the queue: servers plus waiting customers
        // =============================================================
        UIElement QueueVisual(QueuingResult r)
        {
            Border card = Card();
            card.Margin = new Thickness(0, 0, 0, 10);
            StackPanel sp = new StackPanel();

            sp.Children.Add(new TextBlock
            {
                Text = "LIVE QUEUE PICTURE",
                FontSize = 12,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(TextDim),
                Margin = new Thickness(0, 0, 0, 2)
            });

            int waiting = (int)Math.Round(r.Lq);
            if (waiting > 14) waiting = 14;
            sp.Children.Add(new TextBlock
            {
                Text = "Showing about " + waiting + " customer(s) waiting and "
                       + r.Servers + " server(s). Lq = " + Math.Round(r.Lq, 2),
                FontSize = 11,
                Foreground = new SolidColorBrush(TextDim),
                Margin = new Thickness(0, 0, 0, 10)
            });

            queueCanvas = new Canvas { Height = 92, ClipToBounds = true };
            queueDots.Clear();

            // waiting customers, drawn right to left
            for (int i = 0; i < waiting; i++)
            {
                Ellipse dot = new Ellipse
                {
                    Width = 22,
                    Height = 22,
                    Fill = new SolidColorBrush(AccentCyan),
                    Opacity = 0
                };
                dot.Effect = new DropShadowEffect
                { Color = AccentCyan, BlurRadius = 12, ShadowDepth = 0, Opacity = 0.8 };
                Canvas.SetLeft(dot, 10 + i * 29);
                Canvas.SetTop(dot, 34);
                queueCanvas.Children.Add(dot);
                queueDots.Add(dot);

                DoubleAnimation fade = new DoubleAnimation(0, 1,
                    new Duration(TimeSpan.FromMilliseconds(320)));
                fade.BeginTime = TimeSpan.FromMilliseconds(80 * i);
                dot.BeginAnimation(UIElement.OpacityProperty, fade);
            }

            // arrow
            double arrowX = 16 + waiting * 29;
            TextBlock arrow = new TextBlock
            {
                Text = "'",
                FontSize = 26,
                Foreground = new SolidColorBrush(TextDim)
            };
            Canvas.SetLeft(arrow, arrowX);
            Canvas.SetTop(arrow, 28);
            queueCanvas.Children.Add(arrow);

            // the servers
            int shown = r.Servers > 6 ? 6 : r.Servers;
            for (int s = 0; s < shown; s++)
            {
                Border box = new Border
                {
                    Width = 52,
                    Height = 36,
                    CornerRadius = new CornerRadius(8),
                    Background = new SolidColorBrush(AccentGreen),
                    Opacity = 0
                };
                box.Effect = new DropShadowEffect
                { Color = AccentGreen, BlurRadius = 16, ShadowDepth = 0, Opacity = 0.8 };
                box.Child = new TextBlock
                {
                    Text = "S" + (s + 1),
                    FontSize = 13,
                    FontWeight = FontWeights.Bold,
                    Foreground = Brushes.Black,
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                };
                Canvas.SetLeft(box, arrowX + 40);
                Canvas.SetTop(box, 6 + s * 42);
                queueCanvas.Children.Add(box);

                DoubleAnimation fade = new DoubleAnimation(0, 1,
                    new Duration(TimeSpan.FromMilliseconds(400)));
                fade.BeginTime = TimeSpan.FromMilliseconds(80 * waiting + 120 * s);
                box.BeginAnimation(UIElement.OpacityProperty, fade);
            }
            if (r.Servers > 6)
            {
                TextBlock more = new TextBlock
                {
                    Text = "+ " + (r.Servers - 6) + " more",
                    FontSize = 11,
                    Foreground = new SolidColorBrush(TextDim)
                };
                Canvas.SetLeft(more, arrowX + 40);
                Canvas.SetTop(more, 6 + 6 * 42);
                queueCanvas.Children.Add(more);
            }

            queueCanvas.Height = Math.Max(92, 20 + shown * 42);
            sp.Children.Add(queueCanvas);
            card.Child = sp;

            StartQueueAnimation();
            return card;
        }

        // gentle breathing effect on the waiting dots
        void StartQueueAnimation()
        {
            StopQueueAnimation();
            if (queueDots.Count == 0) return;

            queueTimer = new DispatcherTimer();
            queueTimer.Interval = TimeSpan.FromMilliseconds(900);
            int step = 0;
            queueTimer.Tick += delegate
            {
                if (queueDots.Count == 0) return;
                Ellipse d = queueDots[step % queueDots.Count];
                DoubleAnimation pulse = new DoubleAnimation(1, 0.45,
                    new Duration(TimeSpan.FromMilliseconds(420)));
                pulse.AutoReverse = true;
                d.BeginAnimation(UIElement.OpacityProperty, pulse);
                step++;
            };
            queueTimer.Start();
        }

        void StopQueueAnimation()
        {
            if (queueTimer != null) { queueTimer.Stop(); queueTimer = null; }
            queueDots.Clear();
        }

        // =============================================================
        //  Reusable pieces of interface
        // =============================================================
        TextBlock Heading(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 23,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(TextMain),
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center
            };
        }

        TextBlock SubText(string text)
        {
            return new TextBlock
            {
                Text = text,
                FontSize = 13,
                Foreground = new SolidColorBrush(TextDim),
                HorizontalAlignment = HorizontalAlignment.Center,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 820,
                Margin = new Thickness(0, 10, 0, 0)
            };
        }

        Border Card()
        {
            return new Border
            {
                Background = new SolidColorBrush(BgCard),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(20, 18, 20, 18),
                BorderBrush = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#2A3A5C")),
                BorderThickness = new Thickness(1)
            };
        }

        Border BigCard(string title, string subtitle, string example, string models,
                       Color accent, int order, Action onClick)
        {
            Border b = new Border
            {
                Width = 330,
                Background = new SolidColorBrush(BgCard),
                CornerRadius = new CornerRadius(18),
                Padding = new Thickness(26, 24, 26, 24),
                Margin = new Thickness(14, 0, 14, 14),
                BorderBrush = new SolidColorBrush(accent),
                BorderThickness = new Thickness(2),
                Cursor = Cursors.Hand,
                Opacity = 0
            };
            b.Effect = new DropShadowEffect
            { Color = accent, BlurRadius = 22, ShadowDepth = 0, Opacity = 0.28 };

            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 21,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(accent)
            });
            sp.Children.Add(new TextBlock
            {
                Text = subtitle,
                FontSize = 13.5,
                Foreground = new SolidColorBrush(TextMain),
                Margin = new Thickness(0, 6, 0, 0)
            });
            sp.Children.Add(new TextBlock
            {
                Text = example,
                FontSize = 12,
                Foreground = new SolidColorBrush(TextDim),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 12, 0, 0)
            });
            sp.Children.Add(new Border
            {
                Height = 1,
                Background = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#2A3A5C")),
                Margin = new Thickness(0, 14, 0, 12)
            });
            sp.Children.Add(new TextBlock
            {
                Text = models,
                FontSize = 12.5,
                FontFamily = new FontFamily("Consolas"),
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(accent)
            });
            b.Child = sp;

            HookCard(b, accent, order, onClick);
            return b;
        }

        Border ModelCard(string title, string subtitle, string description, string formula,
                         Color accent, int order, Action onClick)
        {
            Border b = new Border
            {
                Width = 236,
                Background = new SolidColorBrush(BgCard),
                CornerRadius = new CornerRadius(16),
                Padding = new Thickness(20, 18, 20, 18),
                Margin = new Thickness(8, 0, 8, 14),
                BorderBrush = new SolidColorBrush(accent),
                BorderThickness = new Thickness(2),
                Cursor = Cursors.Hand,
                Opacity = 0
            };
            b.Effect = new DropShadowEffect
            { Color = accent, BlurRadius = 20, ShadowDepth = 0, Opacity = 0.25 };

            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 28,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(accent)
            });
            sp.Children.Add(new TextBlock
            {
                Text = subtitle,
                FontSize = 12.5,
                Foreground = new SolidColorBrush(TextMain),
                Margin = new Thickness(0, 6, 0, 0)
            });
            sp.Children.Add(new TextBlock
            {
                Text = description,
                FontSize = 11.5,
                Foreground = new SolidColorBrush(TextDim),
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 196,
                Margin = new Thickness(0, 12, 0, 0)
            });
            sp.Children.Add(new Border
            {
                Height = 1,
                Background = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#2A3A5C")),
                Margin = new Thickness(0, 12, 0, 10)
            });
            sp.Children.Add(new TextBlock
            {
                Text = formula,
                FontSize = 11.5,
                FontFamily = new FontFamily("Consolas"),
                Foreground = new SolidColorBrush(accent),
                TextWrapping = TextWrapping.Wrap,
                MaxWidth = 196
            });
            sp.MaxWidth = 210;          // keeps long text from stretching the card
            b.Child = sp;

            HookCard(b, accent, order, onClick);
            return b;
        }

        // hover lift, click, and the staggered entry animation
        void HookCard(Border b, Color accent, int order, Action onClick)
        {
            ScaleTransform st = new ScaleTransform(1, 1);
            b.RenderTransform = st;
            b.RenderTransformOrigin = new Point(0.5, 0.5);

            b.MouseEnter += delegate
            {
                Scale(st, 1.04, 160);
                b.Background = new SolidColorBrush(BgCardHover);
                ((DropShadowEffect)b.Effect).Opacity = 0.65;
            };
            b.MouseLeave += delegate
            {
                Scale(st, 1.0, 160);
                b.Background = new SolidColorBrush(BgCard);
                ((DropShadowEffect)b.Effect).Opacity = 0.28;
            };
            b.MouseLeftButtonDown += delegate { Scale(st, 0.97, 80); };
            b.MouseLeftButtonUp += delegate { Scale(st, 1.04, 80); onClick(); };

            // slide up and fade in, one after the other
            TranslateTransform tt = new TranslateTransform(0, 26);
            TransformGroup tg = new TransformGroup();
            tg.Children.Add(st);
            tg.Children.Add(tt);
            b.RenderTransform = tg;

            b.Loaded += delegate
            {
                int delay = 90 * order;
                DoubleAnimation fade = new DoubleAnimation(0, 1,
                    new Duration(TimeSpan.FromMilliseconds(380)));
                fade.BeginTime = TimeSpan.FromMilliseconds(delay);
                b.BeginAnimation(UIElement.OpacityProperty, fade);

                DoubleAnimation slide = new DoubleAnimation(26, 0,
                    new Duration(TimeSpan.FromMilliseconds(420)));
                slide.BeginTime = TimeSpan.FromMilliseconds(delay);
                slide.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
                tt.BeginAnimation(TranslateTransform.YProperty, slide);
            };
        }

        void Scale(ScaleTransform st, double to, int ms)
        {
            DoubleAnimation a = new DoubleAnimation(to, new Duration(TimeSpan.FromMilliseconds(ms)));
            a.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            st.BeginAnimation(ScaleTransform.ScaleXProperty, a);
            st.BeginAnimation(ScaleTransform.ScaleYProperty, a);
        }

        Border Tile(string symbol, string meaning, double value, int digits,
                    Color accent, string footer)
        {
            Border b = new Border
            {
                Width = 158,
                Background = new SolidColorBrush(BgCard),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 12, 14, 12),
                Margin = new Thickness(0, 0, 9, 9),
                BorderBrush = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#2A3A5C")),
                BorderThickness = new Thickness(1)
            };

            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = symbol,
                FontSize = 12.5,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(accent)
            });

            TextBlock num = new TextBlock
            {
                Text = "0",
                FontSize = 25,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(TextMain),
                Margin = new Thickness(0, 2, 0, 0)
            };
            sp.Children.Add(num);

            sp.Children.Add(new TextBlock
            {
                Text = meaning,
                FontSize = 10.5,
                Foreground = new SolidColorBrush(TextDim),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 2, 0, 0)
            });
            if (footer != "")
            {
                sp.Children.Add(new TextBlock
                {
                    Text = footer,
                    FontSize = 10.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = new SolidColorBrush(accent),
                    Margin = new Thickness(0, 4, 0, 0)
                });
            }

            b.Child = sp;
            b.Loaded += delegate { AnimateNumber(num, 0, value, digits, "", 850); };
            return b;
        }

        // counts a number upwards so the result feels alive
        void AnimateNumber(TextBlock target, double from, double to, int digits,
                           string suffix, int ms)
        {
            DispatcherTimer t = new DispatcherTimer();
            t.Interval = TimeSpan.FromMilliseconds(16);
            DateTime start = DateTime.Now;
            t.Tick += delegate
            {
                double p = (DateTime.Now - start).TotalMilliseconds / ms;
                if (p >= 1)
                {
                    target.Text = Math.Round(to, digits).ToString() + suffix;
                    t.Stop();
                    return;
                }
                double eased = 1 - Math.Pow(1 - p, 3);            // ease out
                double v = from + (to - from) * eased;
                target.Text = Math.Round(v, digits).ToString() + suffix;
            };
            t.Start();
        }

        TextBox InputRow(StackPanel parent, string label, string hint, string initial)
        {
            parent.Children.Add(new TextBlock
            {
                Text = label,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(TextMain),
                Margin = new Thickness(0, 0, 0, 3)
            });

            Border wrap = new Border
            {
                Background = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#0B1222")),
                CornerRadius = new CornerRadius(8),
                BorderBrush = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#2A3A5C")),
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 7, 10, 7)
            };
            TextBox tb = new TextBox
            {
                Text = initial,
                FontSize = 15,
                FontWeight = FontWeights.SemiBold,
                Background = Brushes.Transparent,
                Foreground = new SolidColorBrush(AccentCyan),
                BorderThickness = new Thickness(0),
                CaretBrush = new SolidColorBrush(AccentCyan)
            };
            tb.GotFocus += delegate
            {
                wrap.BorderBrush = new SolidColorBrush(AccentCyan);
                wrap.Effect = new DropShadowEffect
                { Color = AccentCyan, BlurRadius = 12, ShadowDepth = 0, Opacity = 0.5 };
            };
            tb.LostFocus += delegate
            {
                wrap.BorderBrush = new SolidColorBrush(
                    (Color)ColorConverter.ConvertFromString("#2A3A5C"));
                wrap.Effect = null;
            };
            tb.KeyDown += delegate (object s, KeyEventArgs e)
            {
                if (e.Key == Key.Enter) DoCalculate();
            };
            wrap.Child = tb;
            parent.Children.Add(wrap);

            parent.Children.Add(new TextBlock
            {
                Text = hint,
                FontSize = 10.5,
                Foreground = new SolidColorBrush(TextDim),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 3, 0, 12)
            });
            return tb;
        }

        Button PrimaryButton(string text)
        {
            Button b = new Button
            {
                Content = text,
                FontSize = 15,
                FontWeight = FontWeights.Bold,
                Foreground = Brushes.White,
                Height = 46,
                Cursor = Cursors.Hand,
                BorderThickness = new Thickness(0)
            };
            LinearGradientBrush g = new LinearGradientBrush();
            g.StartPoint = new Point(0, 0);
            g.EndPoint = new Point(1, 0);
            g.GradientStops.Add(new GradientStop(AccentBlue, 0));
            g.GradientStops.Add(new GradientStop(AccentCyan, 1));
            b.Background = g;
            b.Effect = new DropShadowEffect
            { Color = AccentBlue, BlurRadius = 18, ShadowDepth = 0, Opacity = 0.55 };

            b.Template = RoundButtonTemplate(10);
            return b;
        }

        Button BackButton(Action onClick)
        {
            Button b = new Button
            {
                Content = "BACK",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = new SolidColorBrush(TextDim),
                Background = Brushes.Transparent,
                Height = 38,
                Width = 150,
                Cursor = Cursors.Hand,
                BorderThickness = new Thickness(0),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 24, 0, 0)
            };
            b.Template = RoundButtonTemplate(9);
            b.MouseEnter += delegate { b.Foreground = new SolidColorBrush(AccentCyan); };
            b.MouseLeave += delegate { b.Foreground = new SolidColorBrush(TextDim); };
            b.Click += delegate { onClick(); };
            return b;
        }

        // a rounded button that keeps its own background brush
        ControlTemplate RoundButtonTemplate(double radius)
        {
            ControlTemplate ct = new ControlTemplate(typeof(Button));
            FrameworkElementFactory border = new FrameworkElementFactory(typeof(Border));
            border.SetValue(Border.CornerRadiusProperty, new CornerRadius(radius));
            // bind the Border background to whatever background the Button has
            border.SetBinding(Border.BackgroundProperty,
                new System.Windows.Data.Binding("Background")
                {
                    RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent
                });
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            border.AppendChild(cp);
            ct.VisualTree = border;
            return ct;
        }

        Border Placeholder()
        {
            Border b = Card();
            b.Padding = new Thickness(40);
            StackPanel sp = new StackPanel
            {
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            };
            sp.Children.Add(new TextBlock
            {
                Text = "Enter Lambda and Mu on the left,",
                FontSize = 16,
                Foreground = new SolidColorBrush(TextDim),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            sp.Children.Add(new TextBlock
            {
                Text = "then press CALCULATE.",
                FontSize = 16,
                Foreground = new SolidColorBrush(TextDim),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 4, 0, 0)
            });
            sp.Children.Add(new TextBlock
            {
                Text = "Everything else is worked out for you.",
                FontSize = 12.5,
                Foreground = new SolidColorBrush(AccentCyan),
                HorizontalAlignment = HorizontalAlignment.Center,
                Margin = new Thickness(0, 14, 0, 0)
            });
            b.Child = sp;
            return b;
        }

        Border ErrorCard(string message)
        {
            Border b = new Border
            {
                Background = new SolidColorBrush(Color.FromArgb(38, AccentRed.R, AccentRed.G, AccentRed.B)),
                BorderBrush = new SolidColorBrush(AccentRed),
                BorderThickness = new Thickness(2),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(22, 18, 22, 18)
            };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "CANNOT CALCULATE",
                FontSize = 16,
                FontWeight = FontWeights.Bold,
                Foreground = new SolidColorBrush(AccentRed)
            });
            sp.Children.Add(new TextBlock
            {
                Text = message,
                FontSize = 13,
                Foreground = new SolidColorBrush(TextMain),
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 10, 0, 0),
                LineHeight = 20
            });
            b.Child = sp;
            return b;
        }

        void Warn(string message)
        {
            resultsPanel.Children.Clear();
            StopQueueAnimation();
            Border e = ErrorCard(message);
            resultsPanel.Children.Add(e);
            FadeIn(e, 0);
        }

        // =============================================================
        //  Screen transitions
        // =============================================================
        // scroll: true for screens 1 and 2 (they are centred cards),
        //         false for screen 3 (it already has its own scroller inside)
        void SwapStage(UIElement page) { SwapStage(page, true); }

        void SwapStage(UIElement page, bool scroll)
        {
            if (scroll)
            {
                // A ScrollViewer does not centre its child, so put a stretching Grid
                // in between. The page can then centre itself inside that Grid.
                Grid centreHost = new Grid
                {
                    HorizontalAlignment = HorizontalAlignment.Stretch,
                    VerticalAlignment = VerticalAlignment.Stretch
                };
                centreHost.Children.Add(page);

                ScrollViewer host = new ScrollViewer
                {
                    VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                    HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                    Content = centreHost
                };
                stage.Child = host;
            }
            else
            {
                stage.Child = page;
            }
            page.Opacity = 0;
            TranslateTransform tt = new TranslateTransform(0, 18);
            page.RenderTransform = tt;

            DoubleAnimation fade = new DoubleAnimation(0, 1,
                new Duration(TimeSpan.FromMilliseconds(320)));
            page.BeginAnimation(UIElement.OpacityProperty, fade);

            DoubleAnimation slide = new DoubleAnimation(18, 0,
                new Duration(TimeSpan.FromMilliseconds(380)));
            slide.EasingFunction = new CubicEase { EasingMode = EasingMode.EaseOut };
            tt.BeginAnimation(TranslateTransform.YProperty, slide);
        }

        void AnimateOut(Action next)
        {
            UIElement current = stage.Child;
            if (current == null) { next(); return; }

            DoubleAnimation fade = new DoubleAnimation(1, 0,
                new Duration(TimeSpan.FromMilliseconds(180)));
            fade.Completed += delegate { next(); };
            current.BeginAnimation(UIElement.OpacityProperty, fade);
        }

        void FadeIn(UIElement e, int delayMs)
        {
            e.Opacity = 0;
            DoubleAnimation a = new DoubleAnimation(0, 1,
                new Duration(TimeSpan.FromMilliseconds(420)));
            a.BeginTime = TimeSpan.FromMilliseconds(delayMs);
            e.BeginAnimation(UIElement.OpacityProperty, a);
        }

        // reads a number no matter whether the PC uses "." or "," for decimals
        static bool TryRead(TextBox tb, out double value)
        {
            if (tb == null) { value = 0; return false; }
            string s = tb.Text.Trim().Replace(",", ".");
            return double.TryParse(s, NumberStyles.Any,
                                   CultureInfo.InvariantCulture, out value);
        }
    }
}
