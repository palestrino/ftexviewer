using System;
using System.Text.RegularExpressions;

namespace FtexViewer.Core
{
    /// <summary>Dados da release mais recente no GitHub (para atualização).</summary>
    public sealed class ReleaseInfo
    {
        public string Tag;          // ex.: "v1.6.0"
        public string VersionText;  // ex.: "1.6.0"
        public string PageUrl;      // página da release
        public string ZipName;      // ex.: "ftex-viewer-1.6.0-windows.zip"
        public string ZipUrl;       // download direto do zip
        public long ZipSize;        // bytes (0 se desconhecido)

        /// <summary>
        /// Lê a resposta JSON de /repos/.../releases/latest sem biblioteca
        /// de JSON: campos simples por regex e o asset .zip pelo bloco
        /// "assets". Devolve null se não achar a tag.
        /// </summary>
        public static ReleaseInfo ParseLatestReleaseJson(string json)
        {
            if (string.IsNullOrEmpty(json)) return null;
            string tag = ExtractString(json, "tag_name");
            if (string.IsNullOrEmpty(tag)) return null;

            var info = new ReleaseInfo
            {
                Tag = tag,
                VersionText = tag.Trim().TrimStart('v', 'V'),
                PageUrl = ExtractString(json, "html_url"),
            };

            // Cada asset é um objeto com "name", "size" e
            // "browser_download_url" (nessa ordem na resposta da API).
            foreach (Match m in Regex.Matches(json,
                "\"name\"\\s*:\\s*\"([^\"]+\\.zip)\"[\\s\\S]*?" +
                "\"size\"\\s*:\\s*(\\d+)[\\s\\S]*?" +
                "\"browser_download_url\"\\s*:\\s*\"([^\"]+)\""))
            {
                info.ZipName = m.Groups[1].Value;
                long size;
                info.ZipSize = long.TryParse(m.Groups[2].Value, out size) ? size : 0;
                info.ZipUrl = m.Groups[3].Value;
                break; // o primeiro .zip é o pacote do programa
            }
            return info;
        }

        private static string ExtractString(string json, string field)
        {
            Match m = Regex.Match(json,
                "\"" + Regex.Escape(field) + "\"\\s*:\\s*\"([^\"]*)\"");
            return m.Success ? m.Groups[1].Value : null;
        }

        /// <summary>"v1.6.0" / "1.6.0-beta" → Version; null se não der.</summary>
        public static Version ParseVersion(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            text = text.Trim().TrimStart('v', 'V');
            int dash = text.IndexOf('-');
            if (dash >= 0) text = text.Substring(0, dash);
            Version v;
            return Version.TryParse(text, out v) ? v : null;
        }

        public bool IsNewerThan(string currentVersion)
        {
            Version latest = ParseVersion(VersionText);
            Version current = ParseVersion(currentVersion);
            return latest != null && current != null && latest > current;
        }
    }
}
