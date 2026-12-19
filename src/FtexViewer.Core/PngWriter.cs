using System;
using System.IO;
using System.IO.Compression;

namespace FtexViewer.Core
{
    /// <summary>
    /// Codificador PNG mínimo (RGBA 8 bits, sem entrelaçamento), em C# puro,
    /// para o modo "Converter para PNG" do menu de contexto não depender do
    /// System.Drawing. Cada linha vai com filtro "Sub" ou "None", o que der
    /// menor soma de bytes — compressão boa o bastante para texturas.
    /// </summary>
    public static class PngWriter
    {
        public static byte[] Encode(MipLevel mip)
        {
            if (mip == null) throw new ArgumentNullException("mip");
            return Encode(mip.Bgra, mip.Width, mip.Height);
        }

        /// <summary>Pixels BGRA (4 bytes/px) → arquivo PNG completo.</summary>
        public static byte[] Encode(byte[] bgra, int width, int height)
        {
            if (width <= 0 || height <= 0)
                throw new FtexException(L.T("err.dimensionsInvalid", width, height));

            // Linhas filtradas: 1 byte de filtro + RGBA da linha.
            int stride = width * 4;
            byte[] raw = new byte[(stride + 1) * height];
            byte[] sub = new byte[stride];
            for (int y = 0; y < height; y++)
            {
                int srcRow = y * stride;
                int dstRow = y * (stride + 1);

                // Monta a linha em RGBA e a versão com filtro Sub (diferença
                // para o pixel da esquerda), escolhendo a de menor "energia".
                long sumNone = 0, sumSub = 0;
                for (int x = 0; x < width; x++)
                {
                    int s = srcRow + x * 4;
                    int d = x * 4;
                    byte r = bgra[s + 2], g = bgra[s + 1], b = bgra[s], a = bgra[s + 3];
                    raw[dstRow + 1 + d] = r;
                    raw[dstRow + 1 + d + 1] = g;
                    raw[dstRow + 1 + d + 2] = b;
                    raw[dstRow + 1 + d + 3] = a;
                    sumNone += r + g + b + a;
                    if (x == 0)
                    {
                        sub[d] = r; sub[d + 1] = g; sub[d + 2] = b; sub[d + 3] = a;
                        sumSub += r + g + b + a;
                    }
                    else
                    {
                        int p = s - 4;
                        sub[d] = (byte)(r - bgra[p + 2]);
                        sub[d + 1] = (byte)(g - bgra[p + 1]);
                        sub[d + 2] = (byte)(b - bgra[p]);
                        sub[d + 3] = (byte)(a - bgra[p + 3]);
                        sumSub += sub[d] + sub[d + 1] + sub[d + 2] + sub[d + 3];
                    }
                }
                if (sumSub < sumNone)
                {
                    raw[dstRow] = 1; // filtro Sub
                    Array.Copy(sub, 0, raw, dstRow + 1, stride);
                }
                else
                {
                    raw[dstRow] = 0; // filtro None
                }
            }

            byte[] idat = ZlibCompress(raw);

            using (var ms = new MemoryStream())
            {
                ms.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }, 0, 8);
                var ihdr = new byte[13];
                WriteBe32(ihdr, 0, (uint)width);
                WriteBe32(ihdr, 4, (uint)height);
                ihdr[8] = 8;  // bits por canal
                ihdr[9] = 6;  // tipo de cor: RGBA
                // ihdr[10..12] = compressão, filtro, entrelaçamento: 0
                WriteChunk(ms, "IHDR", ihdr);
                WriteChunk(ms, "IDAT", idat);
                WriteChunk(ms, "IEND", new byte[0]);
                return ms.ToArray();
            }
        }

        /// <summary>Fluxo zlib (cabeçalho de 2 bytes + deflate + Adler32).</summary>
        private static byte[] ZlibCompress(byte[] data)
        {
            using (var ms = new MemoryStream())
            {
                ms.WriteByte(0x78);
                ms.WriteByte(0x9C);
                using (var deflate = new DeflateStream(ms, CompressionLevel.Optimal, true))
                    deflate.Write(data, 0, data.Length);
                uint adler = Adler32(data);
                ms.WriteByte((byte)(adler >> 24));
                ms.WriteByte((byte)(adler >> 16));
                ms.WriteByte((byte)(adler >> 8));
                ms.WriteByte((byte)adler);
                return ms.ToArray();
            }
        }

        private static uint Adler32(byte[] data)
        {
            const uint mod = 65521;
            uint a = 1, b = 0;
            foreach (byte v in data)
            {
                a = (a + v) % mod;
                b = (b + a) % mod;
            }
            return (b << 16) | a;
        }

        private static void WriteChunk(Stream stream, string type, byte[] data)
        {
            var header = new byte[8];
            WriteBe32(header, 0, (uint)data.Length);
            for (int i = 0; i < 4; i++) header[4 + i] = (byte)type[i];
            stream.Write(header, 0, 8);
            stream.Write(data, 0, data.Length);
            uint crc = Crc32(header, 4, 4);
            crc = Crc32(data, 0, data.Length, crc) ^ 0xFFFFFFFFu;
            var tail = new byte[4];
            WriteBe32(tail, 0, crc);
            stream.Write(tail, 0, 4);
        }

        private static readonly uint[] CrcTable = BuildCrcTable();

        private static uint[] BuildCrcTable()
        {
            var table = new uint[256];
            for (uint n = 0; n < 256; n++)
            {
                uint c = n;
                for (int k = 0; k < 8; k++)
                    c = (c & 1) != 0 ? 0xEDB88320u ^ (c >> 1) : c >> 1;
                table[n] = c;
            }
            return table;
        }

        private static uint Crc32(byte[] data, int offset, int count, uint crc = 0xFFFFFFFFu)
        {
            for (int i = offset; i < offset + count; i++)
                crc = CrcTable[(crc ^ data[i]) & 0xFF] ^ (crc >> 8);
            return crc;
        }

        private static void WriteBe32(byte[] buf, int offset, uint value)
        {
            buf[offset] = (byte)(value >> 24);
            buf[offset + 1] = (byte)(value >> 16);
            buf[offset + 2] = (byte)(value >> 8);
            buf[offset + 3] = (byte)value;
        }
    }
}
