using System;
using System.Drawing;
using System.IO;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace KartuKlasikPC
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
        }
    }

    class MainForm : Form
    {
        const string Host = "kartu.local";
        static readonly string Home = "https://" + Host + "/index.html";
        readonly WebView2 wv;
        bool full;
        FormWindowState prevState = FormWindowState.Maximized;

        // Jembatan yang meniru AndroidApp di APK, plus tombol F11 dan Esc untuk PC.
        const string Bridge = @"
window.__isPC=true;
addEventListener('keydown',function(e){
  if(e.key==='F11'){e.preventDefault();window.chrome.webview.postMessage('full');return;}
  if(e.key==='Escape'&&window.kkBack){window.kkBack();}
},true);
";

        public MainForm()
        {
            Text = "Kartu Klasik";
            BackColor = Color.Black;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }
            StartPosition = FormStartPosition.CenterScreen;
            Size = new Size(1100, 760);
            MinimumSize = new Size(640, 400);
            WindowState = FormWindowState.Maximized;

            wv = new WebView2 { Dock = DockStyle.Fill, DefaultBackgroundColor = Color.Black };
            Controls.Add(wv);
            Load += async (s, e) => await Init();
            Resize += (s, e) => { if (WindowState == FormWindowState.Minimized) Js("window.kkSave&&window.kkSave()"); };
            Deactivate += (s, e) => Js("window.kkSave&&window.kkSave()");
        }

        async Task Init()
        {
            string data = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "KartuKlasikPC");
            try
            {
                var opt = new CoreWebView2EnvironmentOptions("--autoplay-policy=no-user-gesture-required");
                var env = await CoreWebView2Environment.CreateAsync(null, data, opt);
                await wv.EnsureCoreWebView2Async(env);
            }
            catch (Exception ex)
            {
                MessageBox.Show(this,
                    "Komponen Microsoft Edge WebView2 Runtime belum terpasang di PC ini.\n\n" +
                    "Silakan jalankan ulang installer Kartu Klasik (installer akan memasangnya), " +
                    "atau unduh \"WebView2 Runtime\" dari situs Microsoft.\n\nDetail: " + ex.Message,
                    "Kartu Klasik", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                Close();
                return;
            }

            var c = wv.CoreWebView2;
            string assets = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "assets");
            c.SetVirtualHostNameToFolderMapping(Host, assets, CoreWebView2HostResourceAccessKind.Allow);
            c.Settings.AreDevToolsEnabled = false;
            c.Settings.IsStatusBarEnabled = false;
            c.Settings.AreDefaultContextMenusEnabled = false;
            c.Settings.IsZoomControlEnabled = false;
            c.Settings.AreBrowserAcceleratorKeysEnabled = false;
            c.Settings.IsPinchZoomEnabled = false;
            await c.AddScriptToExecuteOnDocumentCreatedAsync(Bridge);
            c.WebMessageReceived += (s, e) =>
            {
                string m = null;
                try { m = e.TryGetWebMessageAsString(); } catch { }
                if (m == "exit" || m == "close") Close();
                else if (m == "full") ToggleFull();
            };
            c.NewWindowRequested += (s, e) =>
            {
                e.Handled = true;
                try { System.Diagnostics.Process.Start(e.Uri); } catch { }
            };
            c.Navigate(Home);
        }

        void ToggleFull()
        {
            if (!full)
            {
                prevState = WindowState;
                FormBorderStyle = FormBorderStyle.None;
                WindowState = FormWindowState.Normal;
                WindowState = FormWindowState.Maximized;
                full = true;
            }
            else
            {
                FormBorderStyle = FormBorderStyle.Sizable;
                WindowState = prevState == FormWindowState.Minimized ? FormWindowState.Maximized : prevState;
                full = false;
            }
        }

        void Js(string s)
        {
            try { wv.CoreWebView2?.ExecuteScriptAsync(s); } catch { }
        }
    }
}
