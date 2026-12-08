// The desktop app (MAS_Simulator.exe).
// It starts the C# program (Mas.Web.exe) in the background and shows its screens
// in a normal window, using WebView2 (the Edge engine built into Windows).
// All calculations still happen in Mas.Core, exactly as in the browser version.
using System.Diagnostics;
using System.Net;
using System.Net.Sockets;
using Microsoft.Web.WebView2.WinForms;

namespace Mas.Desktop;

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainWindow());
    }
}

class MainWindow : Form
{
    readonly WebView2 view = new() { Dock = DockStyle.Fill };
    readonly Label status = new() { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 14), Text = "Starting MAS Simulator..." };
    Process? server;

    public MainWindow()
    {
        Text = "MAS Simulator";
        Width = 1366;
        Height = 860;
        StartPosition = FormStartPosition.CenterScreen;
        WindowState = FormWindowState.Maximized;
        BackColor = Color.White;
        Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        Controls.Add(view);
        Controls.Add(status);
        status.BringToFront();
        Load += async (_, _) => await StartAsync();
        FormClosed += (_, _) => StopServer();
    }

    async Task StartAsync()
    {
        try
        {
            // 1. Start the C# program on a free port on this computer only
            int port = FreePort();
            string folder = AppContext.BaseDirectory;
            string web = Path.Combine(folder, "Mas.Web.exe");
            if (!File.Exists(web)) throw new FileNotFoundException("Mas.Web.exe was not found next to MAS_Simulator.exe. Run BUILD_DESKTOP.bat again.");
            server = Process.Start(new ProcessStartInfo(web, $"--urls http://127.0.0.1:{port}")
            {
                WorkingDirectory = folder,   // so it finds the screens in wwwroot
                CreateNoWindow = true,
                UseShellExecute = false,
            });

            // 2. Wait until it answers (up to 30 seconds)
            string url = $"http://127.0.0.1:{port}/";
            using var http = new HttpClient();
            for (int i = 0; ; i++)
            {
                try { if ((await http.GetAsync(url + "api/sample")).IsSuccessStatusCode) break; }
                catch (HttpRequestException) { }
                if (i > 120 || server == null || server.HasExited) throw new Exception("The calculation program did not start.");
                await Task.Delay(250);
            }

            // 3. Show the screens in this window
            string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "MAS_Simulator");
            var env = await Microsoft.Web.WebView2.Core.CoreWebView2Environment.CreateAsync(null, data);
            await view.EnsureCoreWebView2Async(env);
            view.CoreWebView2.Settings.AreDevToolsEnabled = false;
            view.CoreWebView2.Navigate(url);
            status.Visible = false;
        }
        catch (Exception ex)
        {
            StopServer();
            status.Text = "MAS Simulator could not start.\n\n" + ex.Message
                + "\n\nIt needs the .NET 10 runtime and Microsoft Edge WebView2 (both normally on Windows 10/11).";
        }
    }

    static int FreePort()
    {
        var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        int port = ((IPEndPoint)listener.LocalEndpoint).Port;
        listener.Stop();
        return port;
    }

    // The background program closes with the window
    void StopServer()
    {
        try { if (server is { HasExited: false }) server.Kill(true); } catch { }
    }
}
