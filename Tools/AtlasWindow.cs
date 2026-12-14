using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

internal sealed class AtlasWindow : Form
{
    private const string Host = "atlas.mezhdustrok.test";
    private readonly WebView2 view = new WebView2();
    private FormWindowState previousState;

    [STAThread]
    private static void Main()
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        Application.Run(new AtlasWindow());
    }

    private AtlasWindow()
    {
        Text = "Между строк · Физика в пути";
        BackColor = Color.FromArgb(9, 29, 64);
        StartPosition = FormStartPosition.CenterScreen;
        var screen = Screen.FromPoint(Cursor.Position).WorkingArea;
        Width = Math.Min(1440, screen.Width);
        Height = Math.Min(940, screen.Height);
        MinimumSize = new Size(720, 540);
        view.Dock = DockStyle.Fill;
        view.DefaultBackgroundColor = BackColor;
        Controls.Add(view);
        Shown += StartBook;
    }

    private async void StartBook(object sender, EventArgs e)
    {
        var directory = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Content");
        try
        {
            if (!File.Exists(Path.Combine(directory, "Atlas", "index.html")) ||
                !File.Exists(Path.Combine(directory, "Build", "WebGL", "Build", "WebGL.wasm")))
            {
                throw new FileNotFoundException("Распакуй все файлы игры вместе с папкой Content.");
            }
            var profile = Path.Combine(Environment.GetFolderPath(
                Environment.SpecialFolder.LocalApplicationData), "MezhduStrok", "Atlas");
            var runtime = await CoreWebView2Environment.CreateAsync(null, profile);
            await view.EnsureCoreWebView2Async(runtime);
            var web = view.CoreWebView2;
            web.SetVirtualHostNameToFolderMapping(Host, directory,
                CoreWebView2HostResourceAccessKind.DenyCors);
            web.Settings.AreDefaultContextMenusEnabled = false;
            web.Settings.IsStatusBarEnabled = false;
            web.Settings.AreHostObjectsAllowed = false;
            web.Settings.IsWebMessageEnabled = false;
            web.NavigationStarting += (s, args) =>
            {
                Uri target;
                if (!Uri.TryCreate(args.Uri, UriKind.Absolute, out target) ||
                    target.Scheme != Uri.UriSchemeHttps || target.Host != Host) args.Cancel = true;
            };
            web.NewWindowRequested += (s, args) =>
            {
                args.Handled = true;
                Uri target;
                if (args.IsUserInitiated && Uri.TryCreate(args.Uri, UriKind.Absolute, out target) &&
                    target.Scheme == Uri.UriSchemeHttps)
                {
                    Process.Start(new ProcessStartInfo(target.AbsoluteUri) { UseShellExecute = true });
                }
            };
            view.KeyDown += (s, key) =>
            {
                if (key.KeyCode != Keys.F11) return;
                key.Handled = true;
                if (FormBorderStyle == FormBorderStyle.None)
                {
                    WindowState = FormWindowState.Normal;
                    FormBorderStyle = FormBorderStyle.Sizable;
                    WindowState = previousState;
                }
                else
                {
                    previousState = WindowState;
                    WindowState = FormWindowState.Normal;
                    FormBorderStyle = FormBorderStyle.None;
                    WindowState = FormWindowState.Maximized;
                }
            };
            web.Navigate("https://" + Host + "/Atlas/index.html");
            view.Focus();
        }
        catch (Exception error)
        {
            MessageBox.Show("Не удалось открыть игру. Проверь установку Microsoft Edge WebView2 или открой автономный файл MezhduStrok.html.\n\n" +
                error.Message, Text, MessageBoxButtons.OK, MessageBoxIcon.Information);
            Close();
        }
    }
}
