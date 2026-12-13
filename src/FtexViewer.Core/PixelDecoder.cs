using System;

namespace FtexViewer.Core
{
    /// <summary>
    /// Decodificadores de formatos de textura por blocos (BC1–BC5, BC7 / DXT1/3/5)
    /// e sem compressão, todos em C# puro, sem dependências externas.
    /// Saída sempre BGRA 32bpp (ordem na memória: B, G, R, A).
    /// </summary>
    public static class PixelDecoder
    {
        public static int BytesPerBlock(PixelFormatKind format)
        {
            switch (format)
            {
                case PixelFormatKind.Bc1:
                case PixelFormatKind.Bc4:
                    return 8;
                case PixelFormatKind.Bc2:
                case PixelFormatKind.Bc3:
                case PixelFormatKind.Bc5:
                case PixelFormatKind.Bc7:
                    return 16;
                default:
                    return 0;
            }
        }

        public static bool IsBlockCompressed(PixelFormatKind format)
        {
            return format == PixelFormatKind.Bc1 || format == PixelFormatKind.Bc2 ||
                   format == PixelFormatKind.Bc3 || format == PixelFormatKind.Bc4 ||
                   format == PixelFormatKind.Bc5 || format == PixelFormatKind.Bc7;
        }

        /// <summary>Tamanho esperado dos dados codificados de um mip.</summary>
        public static int EncodedSize(PixelFormatKind format, int width, int height)
        {
            if (IsBlockCompressed(format))
            {
                int blocksX = Math.Max(1, (width + 3) / 4);
                int blocksY = Math.Max(1, (height + 3) / 4);
                return blocksX * blocksY * BytesPerBlock(format);
            }
            int bpp;
            switch (format)
            {
                case PixelFormatKind.Bgra32:
                case PixelFormatKind.Rgba32:
                    bpp = 4; break;
                case PixelFormatKind.Rgb24:
                    bpp = 3; break;
                case PixelFormatKind.R8G8:
                case PixelFormatKind.R5G6B5:
                case PixelFormatKind.A1R5G5B5:
                case PixelFormatKind.A4R4G4B4:
                    bpp = 2; break;
                default:
                    bpp = 1; break;
            }
            return width * height * bpp;
        }

        public static byte[] Decode(PixelFormatKind format, byte[] data, int width, int height)
        {
            if (width <= 0 || height <= 0)
                throw new FtexException(L.T("err.dimensionsInvalid", width, height));
            int needed = EncodedSize(format, width, height);
            if (data == null || data.Length < needed)
                throw new FtexException(L.T("err.dataTooShort", width, height,
                    data == null ? 0 : data.Length, needed));

            byte[] bgra = new byte[width * height * 4];
            switch (format)
            {
                case PixelFormatKind.Bgra32:
                    Buffer.BlockCopy(data, 0, bgra, 0, width * height * 4);
                    return bgra;
                case PixelFormatKind.Rgba32:
                    for (int i = 0; i < width * height; i++)
                    {
                        bgra[i * 4 + 0] = data[i * 4 + 2];
                        bgra[i * 4 + 1] = data[i * 4 + 1];
                        bgra[i * 4 + 2] = data[i * 4 + 0];
                        bgra[i * 4 + 3] = data[i * 4 + 3];
                    }
                    return bgra;
                case PixelFormatKind.Rgb24:
                    for (int i = 0; i < width * height; i++)
                    {
                        bgra[i * 4 + 0] = data[i * 3 + 2];
                        bgra[i * 4 + 1] = data[i * 3 + 1];
                        bgra[i * 4 + 2] = data[i * 3 + 0];
                        bgra[i * 4 + 3] = 255;
                    }
                    return bgra;
                case PixelFormatKind.Luminance8:
                    for (int i = 0; i < width * height; i++)
                    {
                        byte v = data[i];
                        bgra[i * 4 + 0] = v;
                        bgra[i * 4 + 1] = v;
                        bgra[i * 4 + 2] = v;
                        bgra[i * 4 + 3] = 255;
                    }
                    return bgra;
                case PixelFormatKind.R8G8:
                    for (int i = 0; i < width * height; i++)
                    {
                        bgra[i * 4 + 0] = 0;
                        bgra[i * 4 + 1] = data[i * 2 + 1];
                        bgra[i * 4 + 2] = data[i * 2 + 0];
                        bgra[i * 4 + 3] = 255;
                    }
                    return bgra;
                case PixelFormatKind.R5G6B5:
                    for (int i = 0; i < width * height; i++)
                    {
                        int v = data[i * 2] | (data[i * 2 + 1] << 8);
                        bgra[i * 4 + 0] = Expand5(v & 31);
                        bgra[i * 4 + 1] = Expand6((v >> 5) & 63);
                        bgra[i * 4 + 2] = Expand5((v >> 11) & 31);
                        bgra[i * 4 + 3] = 255;
                    }
                    return bgra;
                case PixelFormatKind.A1R5G5B5:
                    for (int i = 0; i < width * height; i++)
                    {
                        int v = data[i * 2] | (data[i * 2 + 1] << 8);
                        bgra[i * 4 + 0] = Expand5(v & 31);
                        bgra[i * 4 + 1] = Expand5((v >> 5) & 31);
                        bgra[i * 4 + 2] = Expand5((v >> 10) & 31);
                        bgra[i * 4 + 3] = (v & 0x8000) != 0 ? (byte)255 : (byte)0;
                    }
                    return bgra;
                case PixelFormatKind.A4R4G4B4:
                    for (int i = 0; i < width * height; i++)
                    {
                        int v = data[i * 2] | (data[i * 2 + 1] << 8);
                        bgra[i * 4 + 0] = Expand4(v & 15);
                        bgra[i * 4 + 1] = Expand4((v >> 4) & 15);
                        bgra[i * 4 + 2] = Expand4((v >> 8) & 15);
                        bgra[i * 4 + 3] = Expand4((v >> 12) & 15);
                    }
                    return bgra;
                case PixelFormatKind.Bc1:
                    DecodeBc1(data, width, height, bgra);
                    return bgra;
                case PixelFormatKind.Bc2:
                    DecodeBc2(data, width, height, bgra);
                    return bgra;
                case PixelFormatKind.Bc3:
                    DecodeBc3(data, width, height, bgra);
                    return bgra;
                case PixelFormatKind.Bc4:
                    DecodeBc4(data, width, height, bgra);
                    return bgra;
                case PixelFormatKind.Bc5:
                    DecodeBc5(data, width, height, bgra);
                    return bgra;
                case PixelFormatKind.Bc7:
                    Bc7Decoder.Decode(data, width, height, bgra);
                    return bgra;
                default:
                    throw new FtexException(L.T("err.noDecoder", format));
            }
        }

        // ---- expansão 565 -> 888 ----
        // Arredondamento exato de v*255/div (floor(x + 0,5)), o mesmo do
        // decodificador de referência: conferido pixel a pixel em blocos
        // BC1/BC2/BC3 aleatórios. A interpolação de cor usa as fórmulas
        // inteiras equivalentes sobre os canais crus de 5/6 bits.

        private static byte Expand5(int v) { return (byte)((510 * v + 31) / 62); }
        private static byte Expand6(int v) { return (byte)((510 * v + 63) / 126); }
        private static byte Expand4(int v) { return (byte)(v * 17); }

        private struct Rgb { public byte R, G, B; }

        // Paleta de 4 cores de um bloco BC1/BC2/BC3. forceFourColors é
        // true no BC2/BC3 (a cor é sempre 4 cores); no BC1, c0 <= c1
        // significa 3 cores + transparente.
        private static void Palette565(ushort c0, ushort c1, bool forceFourColors,
            Rgb[] palette, byte[] alpha)
        {
            int[] a = { (c0 >> 11) & 31, (c0 >> 5) & 63, c0 & 31 };
            int[] b = { (c1 >> 11) & 31, (c1 >> 5) & 63, c1 & 31 };
            int[] div = { 31, 63, 31 };
            byte[][] p = new byte[4][];
            for (int i = 0; i < 4; i++) p[i] = new byte[3];
            for (int ch = 0; ch < 3; ch++)
            {
                int d = div[ch];
                p[0][ch] = (byte)((510 * a[ch] + d) / (2 * d));
                p[1][ch] = (byte)((510 * b[ch] + d) / (2 * d));
                if (c0 > c1 || forceFourColors)
                {
                    p[2][ch] = (byte)((170 * (2 * a[ch] + b[ch]) + d) / (2 * d));
                    p[3][ch] = (byte)((170 * (a[ch] + 2 * b[ch]) + d) / (2 * d));
                }
                else
                {
                    p[2][ch] = (byte)((255 * (a[ch] + b[ch]) + d) / (2 * d));
                    p[3][ch] = 0;
                }
            }
            for (int i = 0; i < 4; i++)
            {
                palette[i].R = p[i][0];
                palette[i].G = p[i][1];
                palette[i].B = p[i][2];
                alpha[i] = 255;
            }
            if (c0 <= c1 && !forceFourColors) alpha[3] = 0;
        }

        private static void PutPixel(byte[] bgra, int width, int x, int y, byte r, byte g, byte b, byte a)
        {
            int o = (y * width + x) * 4;
            bgra[o + 0] = b;
            bgra[o + 1] = g;
            bgra[o + 2] = r;
            bgra[o + 3] = a;
        }

        // ---- BC1 / DXT1 ----

        private static void DecodeBc1Block(byte[] data, int off, int bx, int by,
            int width, int height, byte[] bgra, bool forceFourColors)
        {
            ushort c0 = (ushort)(data[off] | (data[off + 1] << 8));
            ushort c1 = (ushort)(data[off + 2] | (data[off + 3] << 8));
            Rgb[] palette = new Rgb[4];
            byte[] alpha = new byte[4];
            Palette565(c0, c1, forceFourColors, palette, alpha);
            for (int y = 0; y < 4; y++)
            {
                byte row = data[off + 4 + y];
                for (int x = 0; x < 4; x++)
                {
                    int px = bx + x, py = by + y;
                    if (px >= width || py >= height) continue;
                    int idx = (row >> (x * 2)) & 3;
                    PutPixel(bgra, width, px, py,
                        palette[idx].R, palette[idx].G, palette[idx].B, alpha[idx]);
                }
            }
        }

        private static void DecodeBc1(byte[] data, int width, int height, byte[] bgra)
        {
            int blocksX = (width + 3) / 4, blocksY = (height + 3) / 4;
            int off = 0;
            for (int by = 0; by < blocksY; by++)
                for (int bx = 0; bx < blocksX; bx++, off += 8)
                    DecodeBc1Block(data, off, bx * 4, by * 4, width, height, bgra, false);
        }

        // ---- BC2 / DXT3 ----

        private static void DecodeBc2(byte[] data, int width, int height, byte[] bgra)
        {
            int blocksX = (width + 3) / 4, blocksY = (height + 3) / 4;
            int off = 0;
            for (int by = 0; by < blocksY; by++)
            {
                for (int bx = 0; bx < blocksX; bx++, off += 16)
                {
                    // 8 bytes de alfa explícito (4 bits/px) + bloco BC1 com 4 cores.
                    byte[] alpha = new byte[16];
                    for (int i = 0; i < 8; i++)
                    {
                        alpha[i * 2 + 0] = Expand4(data[off + i] & 15);
                        alpha[i * 2 + 1] = Expand4((data[off + i] >> 4) & 15);
                    }
                    // Decodifica a cor e depois corrige o alfa pixel a pixel.
                    int baseOff = off + 8;
                    ushort c0 = (ushort)(data[baseOff] | (data[baseOff + 1] << 8));
                    ushort c1 = (ushort)(data[baseOff + 2] | (data[baseOff + 3] << 8));
                    Rgb[] palette = new Rgb[4];
                    byte[] palAlpha = new byte[4];
                    Palette565(c0, c1, true, palette, palAlpha);
                    for (int y = 0; y < 4; y++)
                    {
                        byte row = data[baseOff + 4 + y];
                        for (int x = 0; x < 4; x++)
                        {
                            int px = bx * 4 + x, py = by * 4 + y;
                            if (px >= width || py >= height) continue;
                            int idx = (row >> (x * 2)) & 3;
                            PutPixel(bgra, width, px, py,
                                palette[idx].R, palette[idx].G, palette[idx].B,
                                alpha[y * 4 + x]);
                        }
                    }
                }
            }
        }

        // ---- BC3 / DXT5 ----

        private static byte[] DecodeAlphaBlock(byte[] data, int off)
        {
            byte a0 = data[off], a1 = data[off + 1];
            byte[] table = new byte[8];
            table[0] = a0;
            table[1] = a1;
            if (a0 > a1)
            {
                for (int i = 2; i < 8; i++)
                    table[i] = (byte)(((8 - i) * a0 + (i - 1) * a1) / 7);
            }
            else
            {
                for (int i = 2; i < 6; i++)
                    table[i] = (byte)(((6 - i) * a0 + (i - 1) * a1) / 5);
                table[6] = 0;
                table[7] = 255;
            }
            // 48 bits de índices (3 bits/px), little-endian.
            ulong bits = 0;
            for (int i = 0; i < 6; i++)
                bits |= (ulong)data[off + 2 + i] << (i * 8);
            byte[] alpha = new byte[16];
            for (int i = 0; i < 16; i++)
                alpha[i] = table[(bits >> (i * 3)) & 7];
            return alpha;
        }

        private static void DecodeBc3(byte[] data, int width, int height, byte[] bgra)
        {
            int blocksX = (width + 3) / 4, blocksY = (height + 3) / 4;
            int off = 0;
            for (int by = 0; by < blocksY; by++)
            {
                for (int bx = 0; bx < blocksX; bx++, off += 16)
                {
                    byte[] alpha = DecodeAlphaBlock(data, off);
                    // Bloco de cor sempre com 4 cores no BC3 (c0 <= c1 não
                    // significa transparente como no BC1).
                    byte[] tmp = new byte[4 * 4 * 4];
                    DecodeBc1Block(data, off + 8, 0, 0, 4, 4, tmp, true);
                    for (int y = 0; y < 4; y++)
                        for (int x = 0; x < 4; x++)
                        {
                            int px = bx * 4 + x, py = by * 4 + y;
                            if (px >= width || py >= height) continue;
                            int t = (y * 4 + x) * 4;
                            PutPixel(bgra, width, px, py,
                                tmp[t + 2], tmp[t + 1], tmp[t + 0], alpha[y * 4 + x]);
                        }
                }
            }
        }

        // ---- BC4 (1 canal) e BC5 (2 canais) ----

        private static void DecodeBc4(byte[] data, int width, int height, byte[] bgra)
        {
            int blocksX = (width + 3) / 4, blocksY = (height + 3) / 4;
            int off = 0;
            for (int by = 0; by < blocksY; by++)
            {
                for (int bx = 0; bx < blocksX; bx++, off += 8)
                {
                    byte[] v = DecodeAlphaBlock(data, off);
                    for (int y = 0; y < 4; y++)
                        for (int x = 0; x < 4; x++)
                        {
                            int px = bx * 4 + x, py = by * 4 + y;
                            if (px >= width || py >= height) continue;
                            byte c = v[y * 4 + x];
                            PutPixel(bgra, width, px, py, c, c, c, 255);
                        }
                }
            }
        }

        private static void DecodeBc5(byte[] data, int width, int height, byte[] bgra)
        {
            int blocksX = (width + 3) / 4, blocksY = (height + 3) / 4;
            int off = 0;
            for (int by = 0; by < blocksY; by++)
            {
                for (int bx = 0; bx < blocksX; bx++, off += 16)
                {
                    byte[] r = DecodeAlphaBlock(data, off);
                    byte[] g = DecodeAlphaBlock(data, off + 8);
                    for (int y = 0; y < 4; y++)
                        for (int x = 0; x < 4; x++)
                        {
                            int px = bx * 4 + x, py = by * 4 + y;
                            if (px >= width || py >= height) continue;
                            int i = y * 4 + x;
                            // Normal map: reconstrói Z = sqrt(1 - x² - y²).
                            double nx = r[i] / 255.0 * 2.0 - 1.0;
                            double ny = g[i] / 255.0 * 2.0 - 1.0;
                            double nz2 = 1.0 - nx * nx - ny * ny;
                            byte b = (byte)Math.Round((Math.Sqrt(Math.Max(0, nz2)) * 0.5 + 0.5) * 255.0);
                            PutPixel(bgra, width, px, py, r[i], g[i], b, 255);
                        }
                }
            }
        }
    }
}
