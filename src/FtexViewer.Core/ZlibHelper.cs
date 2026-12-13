using System;
using System.IO;
using System.IO.Compression;

namespace FtexViewer.Core
{
    /// <summary>
    /// Infla dados zlib (cabeçalho de 2 bytes + deflate cru + Adler32).
    /// Os chunks dos arquivos .ftexs da Fox Engine são guardados assim
    /// (o FtexTool usa SharpZipLib, que grava/lê zlib).
    /// Implementado só com DeflateStream, então funciona no .NET Framework 4.8
    /// (que não tem ZLibStream) e no .NET 8.
    /// </summary>
    public static class ZlibHelper
    {
        public static byte[] Inflate(byte[] data, int expectedSize)
        {
            if (data == null || data.Length == 0)
                throw new FtexException(L.T("err.zlibEmpty"));

            // zlib: CMF/FLG — o nibble baixo do 1º byte é 8 (deflate)
            // e (CMF<<8 | FLG) % 31 == 0. Se bater, tira 2 bytes do início
            // e 4 bytes do fim (Adler32) e infla o meio.
            int start = 0;
            int length = data.Length;
            if (data.Length >= 2 && (data[0] & 0x0F) == 8 &&
                (((data[0] << 8) | data[1]) % 31 == 0))
            {
                start = 2;
                length = data.Length - 6; // -2 cabeçalho, -4 Adler32
                if (length < 0)
                    throw new FtexException(L.T("err.zlibShort"));
            }

            try
            {
                using (var input = new MemoryStream(data, start, length))
                using (var deflate = new DeflateStream(input, CompressionMode.Decompress))
                using (var output = new MemoryStream(expectedSize > 0 ? expectedSize : 4096))
                {
                    deflate.CopyTo(output);
                    byte[] result = output.ToArray();
                    if (expectedSize > 0 && result.Length != expectedSize)
                        throw new FtexException(L.T("err.zlibSize", result.Length,
                        expectedSize));
                    return result;
                }
            }
            catch (FtexException)
            {
                throw;
            }
            catch (Exception ex)
            {
                throw new FtexException(L.T("err.zlibFail", ex.Message), ex);
            }
        }
    }
}
