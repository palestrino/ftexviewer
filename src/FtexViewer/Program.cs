using System;
using System.Collections.Generic;
using System.IO;
using System.Windows.Forms;
using FtexViewer.Core;

namespace FtexViewer
{
    static class Program
    {
        // Log em arquivo: ao lado do exe quando dá para escrever lá (uso
        // portátil); se a pasta não permite escrita (ex.: instalado em
        // C:\Program Files e o usuário não é admin), cai para a pasta
        // temporária do usuário. O programa é gráfico e não escreve nada
        // no terminal, então é o log que mostra por que ele não abriu.
        public static string LogPath;

        private static string PickLogPath()
        {
            string exeDir = AppDomain.CurrentDomain.BaseDirectory;
            string inExeDir = Path.Combine(exeDir, "FtexViewer-log.txt");
            try
            {
                // Testa se dá para escrever ao lado do exe.
                using (var fs = new FileStream(inExeDir, FileMode.Append,
                    FileAccess.Write, FileShare.Read)) { }
                return inExeDir;
            }
            catch
            {
                return Path.Combine(Path.GetTempPath(), "FtexViewer-log.txt");
            }
        }

        public static void Log(string msg)
        {
            try
            {
                File.AppendAllText(LogPath,
                    DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " " + msg + Environment.NewLine);
            }
            catch
            {
                // Se nem o log puder ser escrito (pasta sem permissão etc.),
                // não derruba o programa por causa disso.
            }
        }

        private static bool IsConvertDdsFlag(string arg)
        {
            string s = arg.Trim().ToLowerInvariant();
            return s == "/convertdds" || s == "-convertdds" ||
                   s == "--convert-dds" || s == "/convert-dds";
        }

        private static bool IsConvertPngFlag(string arg)
        {
            string s = arg.Trim().ToLowerInvariant();
            return s == "/convertpng" || s == "-convertpng" ||
                   s == "--convert-png" || s == "/convert-png";
        }

        private static bool IsConvertFlag(string arg)
        {
            return IsConvertDdsFlag(arg) || IsConvertPngFlag(arg);
        }

        private static bool IsConvertMode(string[] args)
        {
            foreach (string a in args)
                if (IsConvertFlag(a)) return true;
            return false;
        }

        /// <summary>
        /// Converte cada arquivo informado para .dds (ou .png, com
        /// /convertpng) na mesma pasta, com o mesmo nome (sobrescreve o que
        /// já exista). Não abre a janela: mostra só uma mensagem no fim
        /// dizendo onde foi salvo (ou o erro). Devolve false se algo falhou.
        /// </summary>
        private static bool ConvertFiles(string[] args)
        {
            bool toPng = false;
            var inputs = new List<string>();
            foreach (string a in args)
            {
                if (IsConvertPngFlag(a)) toPng = true;
                else if (!IsConvertFlag(a)) inputs.Add(a);
            }
            string ext = toPng ? ".png" : ".dds";
            string kind = toPng ? "PNG" : "DDS";

            if (inputs.Count == 0)
            {
                MessageBox.Show(L.T(toPng ? "convert.noInputPng" : "convert.noInput"),
                    "FtexViewer", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return false;
            }

            var outputs = new List<string>();
            var errors = new List<string>();
            foreach (string input in inputs)
            {
                try
                {
                    Log("Convertendo para " + kind + ": " + input);
                    TextureImage image = TextureLoader.Load(input);
                    string outPath = Path.ChangeExtension(input, ext);
                    byte[] bytes = toPng ? PngWriter.Encode(image.Mip0) : image.DdsBytes;
                    File.WriteAllBytes(outPath, bytes);
                    outputs.Add(outPath);
                    Log(kind + " salvo: " + outPath + " (" + bytes.Length +
                        " bytes, " + image.SourceKind + ", " + image.PixelFormatName + ")");
                }
                catch (Exception ex)
                {
                    errors.Add(Path.GetFileName(input) + ": " + ex.Message);
                    Log("Falha ao converter " + input + ": " + ex);
                }
            }

            if (errors.Count > 0)
            {
                MessageBox.Show(L.T("convert.failed",
                        string.Join("\n", errors.ToArray()), LogPath),
                    "FtexViewer", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }

            string msg = outputs.Count == 1
                ? L.T(toPng ? "convert.savedOnePng" : "convert.savedOne", outputs[0])
                : L.T(toPng ? "convert.savedManyPng" : "convert.savedMany",
                      outputs.Count, string.Join("\n", outputs.ToArray()));
            MessageBox.Show(msg, "FtexViewer",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            return true;
        }

        [STAThread]
        static void Main(string[] args)
        {
            LogPath = PickLogPath();
            Settings.Load();
            L.Current = Settings.Language;
            try { if (File.Exists(LogPath)) File.Delete(LogPath); } catch { }
            Log("=== FtexViewer " + AppInfo.Version + " iniciando ===");
            Log("Pasta do exe: " + AppDomain.CurrentDomain.BaseDirectory);
            Log("Versao do .NET: " + Environment.Version);
            Log("Windows: " + Environment.OSVersion);
            Log("64 bits: " + Environment.Is64BitProcess);

            AppDomain.CurrentDomain.UnhandledException += (s, e) =>
            {
                Log("ERRO NAO TRATADO: " + e.ExceptionObject);
                MessageBox.Show(L.T("program.error", e.ExceptionObject),
                    "FtexViewer", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.ThreadException += (s, e) =>
            {
                Log("ERRO DE INTERFACE: " + e.Exception);
                MessageBox.Show(L.T("program.errorDetails", e.Exception.Message, LogPath),
                    "FtexViewer", MessageBoxButtons.OK, MessageBoxIcon.Error);
            };
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);

            // Modo de conversão por linha de comando (menu de contexto do Windows):
            //   FtexViewer.exe /convertdds textura.ftex [outra.ftex ...]
            //   FtexViewer.exe /convertpng textura.dds [outra.dds ...]
            // Converte cada arquivo na mesma pasta e sai sem abrir a janela.
            if (IsConvertMode(args))
            {
                Environment.Exit(ConvertFiles(args) ? 0 : 1);
                return;
            }

            try
            {
                Application.EnableVisualStyles();
                Application.SetCompatibleTextRenderingDefault(false);
                string initialFile = args.Length > 0 ? args[0] : null;
                if (initialFile != null) Log("Arquivo inicial: " + initialFile);
                Log("Abrindo janela...");
                Application.Run(new MainForm(initialFile));
                Log("Janela fechada normalmente.");
            }
            catch (Exception ex)
            {
                Log("ERRO NA INICIALIZACAO: " + ex);
                MessageBox.Show(L.T("program.cannotOpen", ex.Message, LogPath),
                    "FtexViewer", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }
    }
}
