using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using System.Windows.Forms;
using FtexViewer.Core;
using Microsoft.Win32;

namespace FtexViewer
{
    /// <summary>
    /// Atualização dentro do próprio programa: consulta a release mais
    /// recente no GitHub (palestrino/ftexviewer); havendo versão nova,
    /// baixa o zip com barra de progresso, e um script temporário espera
    /// o programa fechar, instala por cima (instalador silencioso, ou
    /// troca do exe na versão portátil) e reabre o programa — no mesmo
    /// arquivo que estava aberto. Se algo falhar, oferece a página de
    /// download como caminho alternativo.
    /// </summary>
    public static class UpdateChecker
    {
        private const string LatestReleaseUrl =
            "https://api.github.com/repos/palestrino/ftexviewer/releases/latest";
        private const string ReleasesPageUrl =
            "https://github.com/palestrino/ftexviewer/releases";
        private const string DownloadUrlPrefix =
            "https://github.com/palestrino/ftexviewer/releases/download/";

        private static bool _checking;

        public static async void Check(Form owner, string currentFile)
        {
            if (_checking) return;
            _checking = true;
            try
            {
                ReleaseInfo release;
                using (var http = CreateHttpClient(15))
                {
                    string json = await http.GetStringAsync(LatestReleaseUrl)
                        .ConfigureAwait(true);
                    release = ReleaseInfo.ParseLatestReleaseJson(json);
                }
                if (release == null)
                    throw new InvalidOperationException(L.T("update.noPackage"));

                if (!release.IsNewerThan(AppInfo.Version))
                {
                    MessageBox.Show(owner,
                        L.T("update.latest", AppInfo.Version),
                        L.T("update.title"),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                DialogResult answer = MessageBox.Show(owner,
                    L.T("update.available", release.VersionText, AppInfo.Version),
                    L.T("update.title"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (answer != DialogResult.Yes) return;

                await DownloadAndInstall(owner, release, currentFile)
                    .ConfigureAwait(true);
            }
            catch (Exception ex)
            {
                Program.Log("Falha ao verificar atualizações: " + ex);
                MessageBox.Show(owner,
                    L.T("update.failed", ex.Message),
                    L.T("update.title"),
                    MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            finally
            {
                _checking = false;
            }
        }

        private static HttpClient CreateHttpClient(int timeoutSeconds)
        {
            ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
            var http = new HttpClient();
            http.Timeout = TimeSpan.FromSeconds(timeoutSeconds);
            http.DefaultRequestHeaders.UserAgent.ParseAdd(
                "FtexViewer/" + AppInfo.Version);
            return http;
        }

        private static async Task DownloadAndInstall(
            Form owner, ReleaseInfo release, string currentFile)
        {
            try
            {
                if (string.IsNullOrEmpty(release.ZipUrl) ||
                    !release.ZipUrl.StartsWith(DownloadUrlPrefix,
                        StringComparison.OrdinalIgnoreCase))
                    throw new InvalidOperationException(L.T("update.noPackage"));

                string workDir = Path.Combine(Path.GetTempPath(),
                    "FtexViewer-update-" + release.VersionText);
                if (Directory.Exists(workDir))
                    Directory.Delete(workDir, true);
                Directory.CreateDirectory(workDir);
                string zipPath = Path.Combine(workDir,
                    string.IsNullOrEmpty(release.ZipName)
                        ? "ftex-viewer.zip" : release.ZipName);

                using (var progress = new UpdateProgressForm(release.VersionText))
                {
                    progress.Show(owner);
                    try
                    {
                        await DownloadFile(release, zipPath, progress)
                            .ConfigureAwait(true);
                        progress.SetPreparing();
                        string script = PrepareUpdater(workDir, zipPath, currentFile);
                        Program.Log("Atualização " + release.VersionText +
                            " baixada; script: " + script);
                        LaunchUpdaterAndExit(script);
                    }
                    finally
                    {
                        progress.Close();
                    }
                }
            }
            catch (OperationCanceledException)
            {
                Program.Log("Download da atualização cancelado pelo usuário.");
            }
            catch (Exception ex)
            {
                Program.Log("Falha ao atualizar pelo programa: " + ex);
                DialogResult answer = MessageBox.Show(owner,
                    L.T("update.downloadFailed", ex.Message),
                    L.T("update.title"),
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (answer == DialogResult.Yes)
                    Process.Start(string.IsNullOrEmpty(release.PageUrl)
                        ? ReleasesPageUrl : release.PageUrl);
            }
        }

        private static async Task DownloadFile(
            ReleaseInfo release, string zipPath, UpdateProgressForm progress)
        {
            using (var http = CreateHttpClient(300))
            using (HttpResponseMessage response = await http.GetAsync(
                release.ZipUrl, HttpCompletionOption.ResponseHeadersRead,
                progress.Token).ConfigureAwait(true))
            {
                response.EnsureSuccessStatusCode();
                long total = response.Content.Headers.ContentLength
                    ?? release.ZipSize;
                using (Stream input = await response.Content
                    .ReadAsStreamAsync().ConfigureAwait(true))
                using (var output = new FileStream(zipPath, FileMode.Create,
                    FileAccess.Write, FileShare.None))
                {
                    var buffer = new byte[64 * 1024];
                    long done = 0;
                    int read;
                    while ((read = await input.ReadAsync(buffer, 0,
                        buffer.Length, progress.Token).ConfigureAwait(true)) > 0)
                    {
                        await output.WriteAsync(buffer, 0, read, progress.Token)
                            .ConfigureAwait(true);
                        done += read;
                        progress.SetPercent(total > 0
                            ? (int)(done * 100 / total) : -1);
                    }
                }
            }
        }

        /// <summary>
        /// Extrai o zip e monta o script que espera este processo fechar,
        /// instala a versão nova e reabre o programa. Devolve o caminho
        /// do script (.bat na pasta temporária).
        /// </summary>
        private static string PrepareUpdater(
            string workDir, string zipPath, string currentFile)
        {
            string extractDir = Path.Combine(workDir, "pacote");
            ZipFile.ExtractToDirectory(zipPath, extractDir);

            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string exePath = Path.Combine(exeDir, "FtexViewer.exe");
            int pid = Process.GetCurrentProcess().Id;
            string reopen = string.IsNullOrEmpty(currentFile)
                ? "" : " \"" + currentFile + "\"";

            string installStep;
            string setup = FindFile(extractDir, "FtexViewer-*-Setup.exe");
            string portableExe = Path.Combine(extractDir, "portatil", "FtexViewer.exe");
            if (IsInstalledCopy(exeDir) && setup != null)
            {
                // Instalado: o instalador silencioso mantém pasta,
                // associações e configurações (pede o UAC do Windows).
                installStep = "\"" + setup + "\" /S";
            }
            else if (File.Exists(portableExe))
            {
                // Portátil: troca o exe (e o .config) no lugar.
                string portableConfig = portableExe + ".config";
                installStep =
                    "copy /Y \"" + portableExe + "\" \"" + exePath + "\" >nul\r\n" +
                    (File.Exists(portableConfig)
                        ? "copy /Y \"" + portableConfig + "\" \"" + exePath +
                          ".config\" >nul\r\n"
                        : "");
            }
            else
            {
                throw new InvalidOperationException(L.T("update.noPackage"));
            }

            string script =
                "@echo off\r\n" +
                "rem Atualização do FtexViewer: espera o programa fechar,\r\n" +
                "rem instala a versão nova e reabre.\r\n" +
                "set /a tentativas=0\r\n" +
                ":espera\r\n" +
                "tasklist /FI \"PID eq " + pid + "\" 2>nul | find \"" + pid +
                    "\" >nul\r\n" +
                "if errorlevel 1 goto instala\r\n" +
                "set /a tentativas+=1\r\n" +
                "if %tentativas% GEQ 120 goto instala\r\n" +
                "timeout /t 1 /nobreak >nul\r\n" +
                "goto espera\r\n" +
                ":instala\r\n" +
                installStep + "\r\n" +
                "start \"\" \"" + exePath + "\"" + reopen + "\r\n" +
                "del \"%~f0\"\r\n";

            string scriptPath = Path.Combine(workDir, "atualizar.bat");
            // OEM/ANSI: caminhos com acento sobrevivem no cmd.exe.
            File.WriteAllText(scriptPath, script,
                System.Text.Encoding.Default);
            return scriptPath;
        }

        private static string FindFile(string dir, string pattern)
        {
            string[] found = Directory.GetFiles(dir, pattern,
                SearchOption.AllDirectories);
            return found.Length > 0 ? found[0] : null;
        }

        /// <summary>
        /// True se este exe é o instalado pelo instalador (a pasta bate
        /// com o InstallDir gravado no registro).
        /// </summary>
        private static bool IsInstalledCopy(string exeDir)
        {
            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(
                    @"SOFTWARE\FtexViewer"))
                {
                    string installDir = key == null
                        ? null : key.GetValue("InstallDir") as string;
                    if (string.IsNullOrEmpty(installDir)) return false;
                    return string.Equals(
                        Path.GetFullPath(installDir).TrimEnd('\\'),
                        Path.GetFullPath(exeDir).TrimEnd('\\'),
                        StringComparison.OrdinalIgnoreCase);
                }
            }
            catch
            {
                return false;
            }
        }

        private static void LaunchUpdaterAndExit(string scriptPath)
        {
            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/c \"" + scriptPath + "\"",
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden,
            });
            Application.Exit();
        }

        /// <summary>Janelinha de progresso do download, com cancelar.</summary>
        private sealed class UpdateProgressForm : Form
        {
            private readonly Label _label;
            private readonly ProgressBar _bar;
            private readonly CancellationTokenSource _cts =
                new CancellationTokenSource();
            private readonly string _version;

            public CancellationToken Token { get { return _cts.Token; } }

            public UpdateProgressForm(string version)
            {
                _version = version;
                Text = L.T("update.title");
                FormBorderStyle = FormBorderStyle.FixedDialog;
                MaximizeBox = false;
                MinimizeBox = false;
                ShowInTaskbar = false;
                StartPosition = FormStartPosition.CenterParent;
                ClientSize = new Size(420, 110);
                Font = new Font("Segoe UI", 9.5f);

                _label = new Label
                {
                    Left = 16, Top = 14, Width = 388, Height = 22,
                    Text = L.T("update.downloading", version, 0),
                };
                _bar = new ProgressBar
                {
                    Left = 16, Top = 42, Width = 388, Height = 22,
                    Minimum = 0, Maximum = 100, Value = 0,
                };
                var cancel = new Button
                {
                    Text = L.T("update.cancel"),
                    Left = 304, Top = 74, Width = 100, Height = 26,
                };
                cancel.Click += (s, e) => _cts.Cancel();
                Controls.Add(_label);
                Controls.Add(_bar);
                Controls.Add(cancel);
                FormClosing += (s, e) =>
                {
                    // Fechar no X cancela o download em vez de sumir.
                    if (!_cts.IsCancellationRequested) _cts.Cancel();
                };
                Theme.Apply(this, Theme.IsDark(Settings.Theme));
            }

            public void SetPercent(int percent)
            {
                if (IsDisposed) return;
                if (percent < 0)
                {
                    _bar.Style = ProgressBarStyle.Marquee;
                    return;
                }
                if (percent > 100) percent = 100;
                _bar.Style = ProgressBarStyle.Continuous;
                _bar.Value = percent;
                _label.Text = L.T("update.downloading", _version, percent);
            }

            public void SetPreparing()
            {
                if (IsDisposed) return;
                _bar.Style = ProgressBarStyle.Marquee;
                _label.Text = L.T("update.preparing");
            }

            protected override void Dispose(bool disposing)
            {
                if (disposing) _cts.Dispose();
                base.Dispose(disposing);
            }
        }
    }
}
