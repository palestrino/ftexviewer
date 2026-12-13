using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace FtexViewer.Core
{
    /// <summary>
    /// Leitor do FTEX da Nintendo (Mario Kart 8 / BFRES, Wii U).
    ///
    /// Especificação pública (wiki de modding do MK8, mk8.tockdom.com/wiki/FTEX):
    /// cabeçalho de 0xC0 bytes, big-endian, com dimensão, formato GX2, tile mode,
    /// swizzle, pitch e a tabela de offsets dos mips; os pixels ficam guardados
    /// em layout GX2 (com swizzle) e são desfeitos pelo <see cref="Gx2Swizzle"/>.
    ///
    /// Um .ftex solto normalmente é: cabeçalho de 0xC0 bytes + dados da imagem
    /// + dados dos mips. Como algumas ferramentas guardam os dados nos offsets
    /// do cabeçalho (convenção BFRES: offset relativo ao próprio campo), o leitor
    /// tenta as duas convenções e fica com a que cabe dentro do arquivo.
    ///
    /// Formatos suportados: BC1–BC5, BC7, RGBA8, R8, RG8, RGB565, RGB5A1,
    /// RGBA4, R16, RG16, RGBA16 e R10G10B10A2. BC6, formatos float, de
    /// profundidade e YUV (NV12) ainda não têm decodificador e dão erro
    /// explicando isso.
    /// </summary>
    public static class Mk8FtexReader
    {
        private const int HeaderSize = 0xC0;

        public static bool LooksLikeMk8Ftex(byte[] head)
        {
            if (head == null || head.Length < HeaderSize) return false;
            if (head[0] != (byte)'F' || head[1] != (byte)'T' ||
                head[2] != (byte)'E' || head[3] != (byte)'X') return false;
            // Tudo big-endian no Wii U: um arquivo IW2 (little-endian) lido
            // assim dá valores absurdos e é descartado aqui.
            uint dim = U32(head, 0x04);
            uint width = U32(head, 0x08);
            uint height = U32(head, 0x0C);
            uint depth = U32(head, 0x10);
            uint numMips = U32(head, 0x14);
            uint format = U32(head, 0x18);
            uint tileMode = U32(head, 0x34);
            uint dataLength = U32(head, 0x24);
            return dim <= 7 && width >= 1 && width <= 16384 &&
                   height >= 1 && height <= 16384 && depth >= 1 && depth <= 2048 &&
                   numMips >= 1 && numMips <= 13 &&
                   Gx2Swizzle.BitsPerElement(format) != 0 &&
                   tileMode <= 16 && dataLength <= 512u * 1024u * 1024u;
        }

        private sealed class FormatMap
        {
            public PixelFormatKind Kind;
            public string Name;
            // 0 = direto; 1 = R16->L8; 2 = RG16->R8G8; 3 = RGBA16->BGRA32;
            // 4 = R10G10B10A2->BGRA32; 5 = A1B5G5R5->A1R5G5B5; 6 = RGBA8->BGRA32.
            public int Convert;
        }

        private static bool TryMapFormat(uint format, out FormatMap map)
        {
            map = null;
            switch (format)
            {
                case 0x31: case 0x431:
                    map = new FormatMap { Kind = PixelFormatKind.Bc1, Name = "GX2 BC1 (T_BC1_UNORM/SRGB)" }; return true;
                case 0x32: case 0x432:
                    map = new FormatMap { Kind = PixelFormatKind.Bc2, Name = "GX2 BC2 (T_BC2_UNORM/SRGB)" }; return true;
                case 0x33: case 0x433:
                    map = new FormatMap { Kind = PixelFormatKind.Bc3, Name = "GX2 BC3 (T_BC3_UNORM/SRGB)" }; return true;
                case 0x34:
                    map = new FormatMap { Kind = PixelFormatKind.Bc4, Name = "GX2 BC4 (T_BC4_UNORM)" }; return true;
                case 0x35:
                    map = new FormatMap { Kind = PixelFormatKind.Bc5, Name = "GX2 BC5 (T_BC5_UNORM)" }; return true;
                case 0x37: case 0x437:
                    map = new FormatMap { Kind = PixelFormatKind.Bc7, Name = "GX2 BC7 (T_BC7_UNORM/SRGB)" }; return true;
                case 0x01:
                    map = new FormatMap { Kind = PixelFormatKind.Luminance8, Name = "GX2 R8 (TC_R8_UNORM)" }; return true;
                case 0x07:
                    map = new FormatMap { Kind = PixelFormatKind.R8G8, Name = "GX2 RG8 (TC_R8_G8_UNORM)" }; return true;
                case 0x08:
                    map = new FormatMap { Kind = PixelFormatKind.R5G6B5, Name = "GX2 RGB565 (TCS_R5_G6_B5_UNORM)" }; return true;
                case 0x0A:
                    map = new FormatMap { Kind = PixelFormatKind.A1R5G5B5, Name = "GX2 RGB5A1 (TC_R5_G5_B5_A1_UNORM)" }; return true;
                case 0x0B:
                    map = new FormatMap { Kind = PixelFormatKind.A4R4G4B4, Name = "GX2 RGBA4 (TC_R4_G4_B4_A4_UNORM)" }; return true;
                case 0x0C:
                    map = new FormatMap { Kind = PixelFormatKind.A1R5G5B5, Name = "GX2 ABGR1555 (TC_A1_B5_G5_R5_UNORM)", Convert = 5 }; return true;
                case 0x1A: case 0x41A:
                    map = new FormatMap { Kind = PixelFormatKind.Bgra32, Name = "GX2 RGBA8 (TCS_R8_G8_B8_A8_UNORM/SRGB)", Convert = 6 }; return true;
                case 0x05:
                    map = new FormatMap { Kind = PixelFormatKind.Luminance8, Name = "GX2 R16 (TCD_R16_UNORM)", Convert = 1 }; return true;
                case 0x0F:
                    map = new FormatMap { Kind = PixelFormatKind.R8G8, Name = "GX2 RG16 (TC_R16_G16_UNORM)", Convert = 2 }; return true;
                case 0x1F:
                    map = new FormatMap { Kind = PixelFormatKind.Bgra32, Name = "GX2 RGBA16 (TC_R16_G16_B16_A16_UNORM)", Convert = 3 }; return true;
                case 0x19:
                    map = new FormatMap { Kind = PixelFormatKind.Bgra32, Name = "GX2 RGB10A2 (TCS_R10_G10_B10_A2_UNORM)", Convert = 4 }; return true;
                default:
                    return false;
            }
        }

        private static string UnsupportedFormatMessage(uint format)
        {
            uint b = format & 0x3F;
            if (b == 0x36)
                return L.T("err.gx2Bc6", format.ToString("X"));
            if (format == 0x81)
                return L.T("err.gx2Nv12");
            if ((format & 0x800) != 0 || (format & 0x3F) == 0x06 ||
                (format & 0x3F) == 0x10 || (format & 0x3F) == 0x20 || (format & 0x3F) == 0x23)
                return L.T("err.gx2Float", format.ToString("X"));
            if ((format & 0x100) != 0 || (format & 0x200) != 0 || (format & 0x300) != 0)
                return L.T("err.gx2Uint", format.ToString("X"));
            if ((format & 0x3F) == 0x11 || (format & 0x3F) == 0x1C)
                return L.T("err.gx2Depth", format.ToString("X"));
            return L.T("err.gx2Unsupported", format.ToString("X"));
        }

        public static TextureImage Load(string path)
        {
            byte[] file = File.ReadAllBytes(path);
            if (file.Length < HeaderSize)
                throw new FtexException(L.T("err.foxTooShort", file.Length));

            uint dim = U32(file, 0x04);
            uint width = U32(file, 0x08);
            uint height = U32(file, 0x0C);
            uint depth = U32(file, 0x10);
            uint numMips = U32(file, 0x14);
            uint format = U32(file, 0x18);
            uint aaMode = U32(file, 0x1C);
            uint dataLength = U32(file, 0x24);
            uint mipDataLength = U32(file, 0x2C);
            uint tileMode = U32(file, 0x34);
            uint swizzle = U32(file, 0x38);
            uint pitchHeader = U32(file, 0x40);
            uint firstMip = U32(file, 0x78);
            uint numSlices = U32(file, 0x84);
            byte[] compSel = { file[0x88], file[0x89], file[0x8A], file[0x8B] };
            int dataOffset = I32(file, 0xB0);
            int mipOffset = I32(file, 0xB4);

            if (!LooksLikeMk8Ftex(file))
                throw new FtexException(L.T("err.mk8Header"));
            if (dim != 0 && dim != 1)
                throw new FtexException(L.T("err.mk8Dimension", dim));
            if (depth != 1)
                throw new FtexException(L.T("err.mk8Depth", depth));
            if (aaMode != 0)
                throw new FtexException(L.T("err.mk8Aa", aaMode));
            if (numSlices != 1)
                throw new FtexException(L.T("err.mk8Slices", numSlices));

            FormatMap map;
            if (!TryMapFormat(format, out map))
                throw new FtexException(UnsupportedFormatMessage(format));

            var layouts = new Gx2Swizzle.MipLayout[numMips];
            for (int i = 0; i < numMips; i++)
                layouts[i] = Gx2Swizzle.GetMipLayout(format, (int)width, (int)height, tileMode, i);

            long imageSize = dataLength > 0 ? dataLength : layouts[0].SurfaceSize;
            long imageStart = LocateImageStart(file.Length, imageSize, dataOffset);

            long mipTotal = 0;
            if (numMips > 1)
            {
                mipTotal = mipDataLength > 0 ? mipDataLength : 0;
                if (mipTotal == 0)
                    for (int i = 1; i < numMips; i++) mipTotal += layouts[i].SurfaceSize;
            }
            long mipStart = numMips > 1
                ? LocateMipStart(file.Length, imageStart, imageSize, mipTotal, mipOffset)
                : -1;

            uint[] mipOffsets = new uint[13];
            for (int i = 0; i < 13; i++) mipOffsets[i] = U32(file, 0x44 + i * 4);

            var image = new TextureImage
            {
                FilePath = path,
                SourceKind = "Mario Kart 8 / BFRES (.ftex)",
                PixelFormatName = map.Name,
                Width = (int)width,
                Height = (int)height,
                Depth = 1
            };

            var details = new StringBuilder();
            details.AppendLine(L.T("info.file", image.FileName));
            details.AppendLine(L.T("info.formatMk8", map.Name));
            details.AppendLine(L.T("info.dimensions", width, height));
            details.AppendLine(L.T("info.mk8Mips", numMips, tileMode,
                swizzle.ToString("X"), pitchHeader,
                pitchHeader != 0 && pitchHeader != layouts[0].Pitch
                    ? L.T("info.mk8PitchCalc", layouts[0].Pitch) : "",
                firstMip));
            details.AppendLine(L.T("info.mk8CompSel", CompSelName(compSel[0]),
                CompSelName(compSel[1]), CompSelName(compSel[2]),
                CompSelName(compSel[3])));
            details.AppendLine(L.T("info.mk8ImageData", imageStart, imageSize) +
                (numMips > 1 ? L.T("info.mk8MipData", mipStart, mipTotal) : ""));
            if (pitchHeader != 0 && pitchHeader != layouts[0].Pitch)
                image.Warnings.Add(L.T("warn.mk8Pitch", pitchHeader, layouts[0].Pitch));
            if (firstMip != 0)
                image.Warnings.Add(L.T("warn.mk8FirstMip", firstMip));

            for (int level = 0; level < numMips; level++)
            {
                var layout = layouts[level];
                int mw = Math.Max(1, (int)width >> level);
                int mh = Math.Max(1, (int)height >> level);
                byte[] stored = level == 0
                    ? Slice(file, imageStart, layout.SurfaceSize, "mip 0")
                    : SliceMip(file, mipStart, level, layouts, mipOffsets);

                int elemW = layout.ElemWidth, elemH = layout.ElemHeight;
                byte[] linear = Gx2Swizzle.Deswizzle(stored, elemW, elemH,
                    layout.Pitch, layout.BitsPerElement, layout.TileMode, swizzle);
                byte[] encoded = ConvertEncoded(linear, map.Convert, mw, mh);
                int expected = PixelDecoder.EncodedSize(map.Kind, mw, mh);
                if (encoded.Length != expected)
                    image.Warnings.Add(L.T("warn.mipSizeExpectedWrong", level,
                            encoded.Length, expected));
                byte[] bgra = PixelDecoder.Decode(map.Kind, encoded, mw, mh);
                ApplyCompSel(bgra, compSel);
                image.Mips.Add(new MipLevel
                {
                    Index = level, Width = mw, Height = mh,
                    Bgra = bgra, Encoded = encoded
                });
            }

            image.Details = details.ToString().TrimEnd();
            image.DdsBytes = BuildDdsExport(map.Kind, (int)width, (int)height, image.Mips);
            return image;
        }

        private static byte[] BuildDdsExport(PixelFormatKind format, int width, int height,
            List<MipLevel> mips)
        {
            try
            {
                return DdsReader.BuildDds(format, width, height, 1, mips);
            }
            catch (FtexException)
            {
                // Formato sem FourCC no DDS (ex.: RGB565, R8G8): exporta os
                // pixels decodificados como DDS BGRA sem compressão.
                var bgraMips = new List<MipLevel>();
                foreach (var m in mips)
                    bgraMips.Add(new MipLevel
                    {
                        Index = m.Index, Width = m.Width, Height = m.Height,
                        Bgra = m.Bgra, Encoded = m.Bgra
                    });
                return DdsReader.BuildDds(PixelFormatKind.Bgra32, width, height, 1, bgraMips);
            }
        }

        // Converte os bytes lineares do GX2 para o layout que o PixelDecoder espera.
        private static byte[] ConvertEncoded(byte[] linear, int convert, int width, int height)
        {
            int pixels = width * height;
            switch (convert)
            {
                case 0:
                    return linear;
                case 1: // R16 -> luminância (byte alto de cada palavra)
                    {
                        byte[] outB = new byte[pixels];
                        for (int i = 0; i < pixels; i++) outB[i] = linear[i * 2 + 1];
                        return outB;
                    }
                case 2: // RG16 -> R8G8 (bytes altos)
                    {
                        byte[] outB = new byte[pixels * 2];
                        for (int i = 0; i < pixels; i++)
                        {
                            outB[i * 2 + 0] = linear[i * 4 + 1];
                            outB[i * 2 + 1] = linear[i * 4 + 3];
                        }
                        return outB;
                    }
                case 3: // RGBA16 -> BGRA32 (bytes altos)
                    {
                        byte[] outB = new byte[pixels * 4];
                        for (int i = 0; i < pixels; i++)
                        {
                            outB[i * 4 + 0] = linear[i * 8 + 5];
                            outB[i * 4 + 1] = linear[i * 8 + 3];
                            outB[i * 4 + 2] = linear[i * 8 + 1];
                            outB[i * 4 + 3] = linear[i * 8 + 7];
                        }
                        return outB;
                    }
                case 4: // R10G10B10A2 -> BGRA32
                    {
                        byte[] outB = new byte[pixels * 4];
                        for (int i = 0; i < pixels; i++)
                        {
                            uint w = (uint)(linear[i * 4] | (linear[i * 4 + 1] << 8) |
                                            (linear[i * 4 + 2] << 16) | (linear[i * 4 + 3] << 24));
                            byte r = (byte)((w & 0x3FF) >> 2);
                            byte g = (byte)(((w >> 10) & 0x3FF) >> 2);
                            byte b = (byte)(((w >> 20) & 0x3FF) >> 2);
                            byte a = (byte)((w >> 30) * 85);
                            outB[i * 4 + 0] = b;
                            outB[i * 4 + 1] = g;
                            outB[i * 4 + 2] = r;
                            outB[i * 4 + 3] = a;
                        }
                        return outB;
                    }
                case 5: // A1B5G5R5 -> A1R5G5B5 (troca os campos de 5 bits de R e B)
                    {
                        byte[] outB = new byte[pixels * 2];
                        for (int i = 0; i < pixels; i++)
                        {
                            uint w = (uint)(linear[i * 2] | (linear[i * 2 + 1] << 8));
                            uint s = (w & 0x8000) | ((w >> 10) & 0x1F) |
                                     (w & 0x03E0) | ((w & 0x1F) << 10);
                            outB[i * 2 + 0] = (byte)(s & 0xFF);
                            outB[i * 2 + 1] = (byte)((s >> 8) & 0xFF);
                        }
                        return outB;
                    }
                case 6: // RGBA8 -> BGRA32 (troca R e B)
                    {
                        byte[] outB = new byte[pixels * 4];
                        for (int i = 0; i < pixels; i++)
                        {
                            outB[i * 4 + 0] = linear[i * 4 + 2];
                            outB[i * 4 + 1] = linear[i * 4 + 1];
                            outB[i * 4 + 2] = linear[i * 4 + 0];
                            outB[i * 4 + 3] = linear[i * 4 + 3];
                        }
                        return outB;
                    }
                default:
                    return linear;
            }
        }

        // Re-mapeia os canais decodificados pelo seletor de componentes do arquivo.
        private static void ApplyCompSel(byte[] bgra, byte[] compSel)
        {
            if (compSel[0] == 0 && compSel[1] == 1 && compSel[2] == 2 && compSel[3] == 3)
                return; // identidade: nada a fazer
            for (int i = 0; i < bgra.Length; i += 4)
            {
                byte b = bgra[i + 0], g = bgra[i + 1], r = bgra[i + 2], a = bgra[i + 3];
                bgra[i + 2] = Select(compSel[0], r, g, b, a);
                bgra[i + 1] = Select(compSel[1], r, g, b, a);
                bgra[i + 0] = Select(compSel[2], r, g, b, a);
                bgra[i + 3] = Select(compSel[3], r, g, b, a);
            }
        }

        private static byte Select(byte sel, byte r, byte g, byte b, byte a)
        {
            switch (sel)
            {
                case 0: return r;
                case 1: return g;
                case 2: return b;
                case 3: return a;
                case 4: return 0;
                case 5: return 255;
                default: return 0;
            }
        }

        private static string CompSelName(byte sel)
        {
            switch (sel)
            {
                case 0: return "R";
                case 1: return "G";
                case 2: return "B";
                case 3: return "A";
                case 4: return "0";
                case 5: return "1";
                default: return "?";
            }
        }

        private static long LocateImageStart(long fileLength, long imageSize, int dataOffset)
        {
            long[] candidates = { HeaderSize, 0xB0L + dataOffset, dataOffset };
            foreach (long start in candidates)
            {
                if (start >= HeaderSize && start + imageSize <= fileLength)
                    return start;
            }
            throw new FtexException(L.T("err.mk8ImageDataNotFound",
                fileLength, imageSize, dataOffset));
        }

        private static long LocateMipStart(long fileLength, long imageStart, long imageSize,
            long mipTotal, int mipOffset)
        {
            long[] candidates = { imageStart + imageSize, 0xB4L + mipOffset, mipOffset };
            foreach (long start in candidates)
            {
                if (start >= HeaderSize && start + mipTotal <= fileLength)
                    return start;
            }
            throw new FtexException(L.T("err.mk8MipDataNotFound",
                fileLength, mipTotal, mipOffset));
        }

        private static byte[] Slice(byte[] file, long start, long size, string what)
        {
            if (start < 0 || start + size > file.Length)
                throw new FtexException(L.T("err.mk8DataOutside", what, start,
                size, file.Length));
            byte[] buf = new byte[size];
            Buffer.BlockCopy(file, (int)start, buf, 0, (int)size);
            return buf;
        }

        private static byte[] SliceMip(byte[] file, long mipStart, int level,
            Gx2Swizzle.MipLayout[] layouts, uint[] mipOffsets)
        {
            long size = layouts[level].SurfaceSize;
            // 1) Offsets do cabeçalho (convenção do SDK GX2): o offset do mip 1
            // vem somado ao tamanho da imagem e precisa da correção.
            // Só vale se a tabela foi preenchida (mipOffsets[0] > 0): com a
            // tabela zerada, o offset 0 passaria no teste de limites e leria
            // o mip 1 no lugar do mip 2.
            if (mipOffsets[0] != 0 && level - 1 < mipOffsets.Length)
            {
                long raw = mipOffsets[level - 1];
                if (level == 1) raw -= layouts[0].SurfaceSize;
                if (raw >= 0 && (level == 1 || raw > 0) &&
                    mipStart + raw + size <= file.Length)
                    return Slice(file, mipStart + raw, size, "mip " + level);
            }
            // 2) Sequencial, com alinhamento de 256 bytes entre os mips.
            {
                long acc = 0;
                for (int i = 1; i < level; i++)
                    acc = AlignUp(acc + layouts[i].SurfaceSize, 256);
                if (mipStart + acc + size <= file.Length)
                    return Slice(file, mipStart + acc, size, "mip " + level);
            }
            // 3) Sequencial, sem alinhamento.
            {
                long acc = 0;
                for (int i = 1; i < level; i++) acc += layouts[i].SurfaceSize;
                if (mipStart + acc + size <= file.Length)
                    return Slice(file, mipStart + acc, size, "mip " + level);
            }
            throw new FtexException(L.T("err.mk8MipNotFound", level, size, mipStart));
        }

        private static long AlignUp(long v, long align)
        {
            return (v + align - 1) / align * align;
        }

        private static uint U32(byte[] b, int off)
        {
            return (uint)((b[off] << 24) | (b[off + 1] << 16) | (b[off + 2] << 8) | b[off + 3]);
        }

        private static int I32(byte[] b, int off)
        {
            return (int)U32(b, off);
        }
    }
}
