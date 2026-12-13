using System;
using System.Diagnostics;
using System.Net;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using FtexViewer.Core;

namespace FtexViewer
{
    /// <summary>
    /// Verificação de atualizações: consulta a release mais recente no
    /// GitHub (palestrino/ftexviewer) e compara com a versão atual.
    /// Se houver versão nova, oferece abrir a página de download.
    /// </summary>
    public static class UpdateChecker
    {
        private const string LatestReleaseUrl =
            "https://api.github.com/repos/palestrino/ftexviewer/releases/latest";
        private const string ReleasesPageUrl =
            "https://github.com/palestrino/ftexviewer/releases";

        private static bool _checking;

        public static async void Check(Form owner)
        {
            if (_checking) return;
            _checking = true;
            try
            {
                string tag;
                string page;
                using (var http = new HttpClient())
                {
                    ServicePointManager.SecurityProtocol |= SecurityProtocolType.Tls12;
                    http.Timeout = TimeSpan.FromSeconds(15);
                    http.DefaultRequestHeaders.UserAgent.ParseAdd(
                        "FtexViewer/" + AppInfo.Version);
                    string json = await http.GetStringAsync(LatestReleaseUrl)
                        .ConfigureAwait(true);
                    tag = ExtractJsonString(json, "tag_name");
                    page = ExtractJsonString(json, "html_url");
                }

                Version latest = ParseVersion(tag);
                Version current = ParseVersion(AppInfo.Version);
                if (latest != null && current != null && latest > current)
                {
                    string latestText = tag.TrimStart('v', 'V');
                    DialogResult answer = MessageBox.Show(owner,
                        L.T("update.available", latestText, AppInfo.Version),
                        L.T("update.title"),
                        MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                    if (answer == DialogResult.Yes)
                        Process.Start(string.IsNullOrEmpty(page) ? ReleasesPageUrl : page);
                }
                else
                {
                    MessageBox.Show(owner,
                        L.T("update.latest", AppInfo.Version),
                        L.T("update.title"),
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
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

        private static string ExtractJsonString(string json, string field)
        {
            Match m = Regex.Match(json,
                "\"" + Regex.Escape(field) + "\"\\s*:\\s*\"([^\"]*)\"");
            return m.Success ? m.Groups[1].Value : null;
        }

        private static Version ParseVersion(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            text = text.Trim().TrimStart('v', 'V');
            // Ignora sufixos tipo "-beta" depois do número.
            int dash = text.IndexOf('-');
            if (dash >= 0) text = text.Substring(0, dash);
            Version v;
            return Version.TryParse(text, out v) ? v : null;
        }
    }
}
