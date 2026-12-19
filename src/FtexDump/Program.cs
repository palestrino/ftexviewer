using System;
using System.IO;
using FtexViewer.Core;

namespace FtexDump
{
    /// <summary>
    /// Ferramenta de linha de comando (bônus): converte .ftex/.ftc/.ftu/.dds em .bmp
    /// e/ou extrai o .dds. Uso:
    ///   FtexDump entrada.ftex [saida.bmp] [--dds saida.dds] [--mip N]
    /// Sem saída, grava "entrada.png.bmp" ao lado do arquivo.
    /// </summary>
    static class Program
    {
        static int Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;
            if (args.Length == 0 || args[0] == "-h" || args[0] == "--help" || args[0] == "/?")
            {
                Console.WriteLine("FtexDump 1.6.0 — converte .ftex/.ftc/.ftu/.dds em .bmp/.png e extrai .dds");
                Console.WriteLine("Uso: FtexDump entrada.ftex [saida.bmp] [--dds saida.dds] [--png saida.png] [--mip N]");
                return args.Length == 0 ? 2 : 0;
            }

            if (args[0] == "--check-update")
            {
                using (var http = new System.Net.Http.HttpClient())
                {
                    http.DefaultRequestHeaders.UserAgent.ParseAdd("FtexViewer/1.6.0");
                    string json = http.GetStringAsync(
                        "https://api.github.com/repos/palestrino/ftexviewer/releases/latest")
                        .GetAwaiter().GetResult();
                    ReleaseInfo r = ReleaseInfo.ParseLatestReleaseJson(json);
                    if (r == null) { Console.WriteLine("Sem release."); return 1; }
                    Console.WriteLine("Tag:    " + r.Tag);
                    Console.WriteLine("Versão: " + r.VersionText);
                    Console.WriteLine("Página: " + r.PageUrl);
                    Console.WriteLine("Zip:    " + r.ZipName + " (" + r.ZipSize + " bytes)");
                    Console.WriteLine("URL:    " + r.ZipUrl);
                    Console.WriteLine("Mais nova que 1.5.0: " + r.IsNewerThan("1.5.0"));
                    Console.WriteLine("Mais nova que 9.9.9: " + r.IsNewerThan("9.9.9"));
                    return 0;
                }
            }

            string input = args[0];
            string bmpOut = null;
            string ddsOut = null;
            string pngOut = null;
            int mip = 0;
            for (int i = 1; i < args.Length; i++)
            {
                if (args[i] == "--dds" && i + 1 < args.Length) ddsOut = args[++i];
                else if (args[i] == "--png" && i + 1 < args.Length) pngOut = args[++i];
                else if (args[i] == "--mip" && i + 1 < args.Length) mip = int.Parse(args[++i]);
                else if (bmpOut == null) bmpOut = args[i];
                else { Console.WriteLine("Argumento desconhecido: " + args[i]); return 2; }
            }
            if (bmpOut == null)
                bmpOut = Path.ChangeExtension(input, ".bmp");

            try
            {
                TextureImage image = TextureLoader.Load(input);
                Console.WriteLine("Arquivo: " + image.FileName);
                Console.WriteLine("Origem:  " + image.SourceKind);
                Console.WriteLine("Formato: " + image.PixelFormatName);
                Console.WriteLine("Tamanho: " + image.Width + " x " + image.Height +
                    (image.Depth > 1 ? " x " + image.Depth : ""));
                Console.WriteLine("Mipmaps: " + image.Mips.Count);
                foreach (string warn in image.Warnings)
                    Console.WriteLine("Aviso:   " + warn);
                Console.WriteLine(image.Details);

                if (mip < 0 || mip >= image.Mips.Count)
                {
                    Console.WriteLine("Mip " + mip + " não existe (0.." + (image.Mips.Count - 1) + ").");
                    return 2;
                }
                MipLevel level = image.Mips[mip];
                BmpWriter.Write(bmpOut, level.Bgra, level.Width, level.Height);
                Console.WriteLine("BMP: " + bmpOut + " (" + level.Width + "x" + level.Height + ")");

                if (ddsOut != null)
                {
                    File.WriteAllBytes(ddsOut, image.DdsBytes);
                    Console.WriteLine("DDS: " + ddsOut + " (" + image.DdsBytes.Length + " bytes)");
                }
                if (pngOut != null)
                {
                    byte[] png = PngWriter.Encode(level);
                    File.WriteAllBytes(pngOut, png);
                    Console.WriteLine("PNG: " + pngOut + " (" + png.Length + " bytes)");
                }
                return 0;
            }
            catch (FtexException ex)
            {
                Console.WriteLine("ERRO: " + ex.Message);
                return 1;
            }
            catch (Exception ex)
            {
                Console.WriteLine("ERRO inesperado: " + ex.GetType().Name + ": " + ex.Message);
                return 1;
            }
        }
    }
}
