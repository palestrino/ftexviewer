using System;
using System.IO;

namespace FtexViewer.Core
{
    /// <summary>
    /// Detecta o tipo de arquivo pela assinatura e despacha para o leitor certo.
    ///
    /// .ftex (Fox Engine) começa com "FTEX" + assinatura variável e campos
    /// little-endian plausíveis (detecção estrutural em FoxFtexReader);
    /// .ftex (Mario Kart 8 / BFRES) começa com "FTEX" + campos big-endian;
    /// .ftc/.ftu (IW2) começam com "FTEX" + versão (little-endian); DDS começa com "DDS ".
    /// O MK8 é testado antes do IW2 porque o IW2 aceita qualquer "FTEX" e o
    /// cabeçalho MK8 lido como IW2 (little-endian) dá valores absurdos.
    /// </summary>
    public static class TextureLoader
    {
        public static readonly string[] SupportedExtensions =
            { ".ftex", ".ftc", ".ftu", ".dds" };

        public static TextureImage Load(string path)
        {
            if (string.IsNullOrEmpty(path))
                throw new FtexException(L.T("err.noFile"));
            if (!File.Exists(path))
                throw new FtexException(L.T("err.fileNotFound", path));

            string ext = Path.GetExtension(path).ToLowerInvariant();
            if (ext == ".ftexs")
                throw new FtexException(L.T("err.ftexsAlone"));

            // Lê até 0xC0 bytes: o suficiente para o cabeçalho do MK8/BFRES.
            byte[] head = new byte[0xC0];
            int headLen;
            using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                headLen = fs.Read(head, 0, head.Length);
                if (headLen < 8)
                    throw new FtexException(L.T("err.tooSmallTexture", headLen));
            }

            if (DdsReader.LooksLikeDds(head))
                return DdsReader.Load(path);
            if (FoxFtexReader.LooksLikeFoxFtex(head))
                return FoxFtexReader.Load(path);
            if (Mk8FtexReader.LooksLikeMk8Ftex(head))
                return Mk8FtexReader.Load(path);
            if (IwFtexReader.LooksLikeIwFtex(head))
            {
                try
                {
                    return IwFtexReader.Load(path);
                }
                catch (FtexException ex)
                {
                    // Um MK8 com formato raro pode ter escapado da validação
                    // acima; avisa em vez de mostrar só o erro do IW2.
                    if (LooksLikeMk8FtexWeak(head))
                        throw new FtexException(L.T("err.mk8HeaderInvalid", ex.Message));
                    throw;
                }
            }

            throw new FtexException(L.T("err.unknownFormat",
                BitConverter.ToString(head, 0, 4)));
        }

        private static bool LooksLikeMk8FtexWeak(byte[] head)
        {
            // Só para a mensagem de erro: "FTEX" + dimensão 0–3 (big-endian)
            // + largura/altura plausíveis (big-endian).
            if (head == null || head.Length < 16) return false;
            uint dim = (uint)((head[4] << 24) | (head[5] << 16) | (head[6] << 8) | head[7]);
            uint width = (uint)((head[8] << 24) | (head[9] << 16) | (head[10] << 8) | head[11]);
            uint height = (uint)((head[12] << 24) | (head[13] << 16) | (head[14] << 8) | head[15]);
            return dim <= 3 && width >= 1 && width <= 16384 &&
                   height >= 1 && height <= 16384;
        }
    }
}
