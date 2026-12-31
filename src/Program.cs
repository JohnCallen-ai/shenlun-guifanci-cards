using System;
using System.Drawing;
using System.IO;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Web.WebView2.Core;
using Microsoft.Web.WebView2.WinForms;

namespace ShenlunCards
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            AppDomain.CurrentDomain.AssemblyResolve += ResolveEmbedded;
            try
            {
                Run();
            }
            catch (Exception ex)
            {
                MessageBox.Show("申论规范词启动失败：\n" + ex.Message + "\n\n请确认系统已安装 Microsoft Edge WebView2 Runtime。",
                    "申论规范词", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private static Assembly ResolveEmbedded(object sender, ResolveEventArgs args)
        {
            string name = new AssemblyName(args.Name).Name;
            if (name == "Microsoft.Web.WebView2.Core" || name == "Microsoft.Web.WebView2.WinForms")
            {
                using (Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream("WebView2." + name + ".dll"))
                {
                    if (st == null) return null;
                    byte[] buf = new byte[st.Length];
                    int off = 0;
                    while (off < buf.Length)
                    {
                        int n = st.Read(buf, off, buf.Length - off);
                        if (n <= 0) break;
                        off += n;
                    }
                    return Assembly.Load(buf);
                }
            }
            return null;
        }

        private static void ExtractResource(string resourceName, string destPath)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(destPath));
            using (Stream st = Assembly.GetExecutingAssembly().GetManifestResourceStream(resourceName))
            {
                if (st == null) throw new InvalidOperationException("缺少内嵌资源：" + resourceName);
                using (FileStream fs = new FileStream(destPath, FileMode.Create, FileAccess.Write, FileShare.Read))
                {
                    st.CopyTo(fs);
                }
            }
        }

        private static void Run()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "ShenlunCards");
            string nativeDir = Path.Combine(baseDir, "native");
            string webDir = Path.Combine(baseDir, "web");
            Directory.CreateDirectory(baseDir);
            Directory.CreateDirectory(nativeDir);
            Directory.CreateDirectory(webDir);

            string loader = Path.Combine(nativeDir, "WebView2Loader.dll");
            ExtractResource("WebView2Loader.dll", loader);
            CoreWebView2Environment.SetLoaderDllFolderPath(nativeDir);

            string indexPath = Path.Combine(webDir, "index.html");
            ExtractResource("app.index.html", indexPath);

            Application.Run(new MainForm(baseDir, webDir));
        }
    }

    public class MainForm : Form
    {
        private readonly WebView2 webView;
        private readonly string baseDir;
        private readonly string webDir;

        public MainForm(string baseDir, string webDir)
        {
            this.baseDir = baseDir;
            this.webDir = webDir;
            Text = "申论规范词 · 词卡图鉴";
            Width = 1180;
            Height = 860;
            MinimumSize = new Size(390, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(11, 44, 47);

            webView = new WebView2();
            ((System.ComponentModel.ISupportInitialize)webView).BeginInit();
            webView.DefaultBackgroundColor = Color.FromArgb(11, 44, 47);
            webView.Dock = DockStyle.Fill;
            Controls.Add(webView);
            ((System.ComponentModel.ISupportInitialize)webView).EndInit();

            Load += async delegate { await InitWebViewAsync(); };
        }

        private async Task InitWebViewAsync()
        {
            try
            {
                string userData = Path.Combine(baseDir, "WebView2");
                CoreWebView2Environment env = await CoreWebView2Environment.CreateAsync(null, userData, null);
                await webView.EnsureCoreWebView2Async(env);

                CoreWebView2 core = webView.CoreWebView2;
                CoreWebView2Settings s = core.Settings;
                s.AreDefaultContextMenusEnabled = false;
                s.AreDevToolsEnabled = false;
                s.IsStatusBarEnabled = false;
                s.IsZoomControlEnabled = false;
                s.IsSwipeNavigationEnabled = false;

                core.SetVirtualHostNameToFolderMapping("slcards.local", webDir, CoreWebView2HostResourceAccessKind.Allow);
                core.NavigationStarting += delegate(object sender, CoreWebView2NavigationStartingEventArgs e)
                {
                    if (!e.Uri.StartsWith("https://slcards.local/", StringComparison.OrdinalIgnoreCase))
                    {
                        e.Cancel = true;
                    }
                };
                core.NewWindowRequested += delegate(object sender, CoreWebView2NewWindowRequestedEventArgs e)
                {
                    e.Handled = true;
                };
                core.Navigate("https://slcards.local/index.html");
            }
            catch (Exception ex)
            {
                MessageBox.Show("申论规范词启动失败：\n" + ex.Message + "\n\n请确认系统已安装 Microsoft Edge WebView2 Runtime。",
                    "申论规范词", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Close();
            }
        }
    }
}
