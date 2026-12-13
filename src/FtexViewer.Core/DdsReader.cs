using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace FtexViewer.Core
{
    /// <summary>
    /// Leitura de DDS (DirectDraw Surface), incluindo o cabeçalho DX10,
    /// e construção de bytes DDS a partir de dados crus + formato.
    /// </summary>
    public static class DdsReader
    {
        private const uint DdsMagic = 0x20534444; // "DDS "

        public static bool LooksLikeDds(byte[] head)
        {
            return head != null && head.Length >= 4 &&
                   head[0] == (byte)'D' && head[1] == (byte)'D' &&
                   head[2] == (byte)'S' && head[3] == (byte)' ';
        }

        private static int ReadI32(byte[] b, int off) { return b[off] | (b[off + 1] << 8) | (b[off + 2] << 16) | (b[off + 3] << 24); }
        private static uint ReadU32(byte[] b, int off) { return (uint)ReadI32(b, off); }
        private static string FourCc(byte[] b, int off)
        {
            return new string(new[] { (char)b[off], (char)b[off + 1], (char)b[off + 2], (char)b[off + 3] });
        }

        /// <summary>Decodifica um arquivo DDS inteiro (cabeçalho + dados).</summary>
        public static TextureImage Load(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            return LoadFromBytes(bytes, path);
        }

        public static TextureImage LoadFromBytes(byte[] bytes, string path)
        {
            if (bytes.Length < 128)
                throw new FtexException(L.T("err.ddsTooShort", bytes.Length));
            if (!LooksLikeDds(bytes))
                throw new FtexException(L.T("err.ddsMagic"));

            int headerSize = ReadI32(bytes, 4);
            if (headerSize != 124)
                throw new FtexException(L.T("err.ddsHeaderSize", headerSize));
            uint flags = ReadU32(bytes, 8);
            int height = ReadI32(bytes, 12);
            int width = ReadI32(bytes, 16);
            int pitchOrLinear = ReadI32(bytes, 20);
            int depth = ReadI32(bytes, 24);
            int mipCount = ReadI32(bytes, 28);
            if (mipCount <= 0) mipCount = 1;
            if (width <= 0 || height <= 0 || width > 16384 || height > 16384)
                throw new FtexException(L.T("err.ddsDimensions", width, height));

            // Pixel format (offset 76, 32 bytes).
            uint pfFlags = ReadU32(bytes, 76 + 4);
            string fourCc = FourCc(bytes, 76 + 8);
            int rgbBitCount = ReadI32(bytes, 76 + 12);
            uint rMask = ReadU32(bytes, 76 + 16);
            uint gMask = ReadU32(bytes, 76 + 20);
            uint bMask = ReadU32(bytes, 76 + 24);
            uint aMask = ReadU32(bytes, 76 + 28);

            uint caps2 = ReadU32(bytes, 108);
            bool isCubemap = (caps2 & 0x200) != 0;
            bool isVolume = depth > 1;

            int dataOffset = 128;
            PixelFormatKind format;
            string formatName;
            uint dxgiFormat = 0;
            bool isDx10 = fourCc == "DX10";
            if (isDx10)
            {
                if (bytes.Length < 148)
                    throw new FtexException(L.T("err.ddsDx10Header"));
                dxgiFormat = ReadU32(bytes, 128);
                dataOffset = 148;
                if (!TryDxgiFormat(dxgiFormat, out format, out formatName))
                    throw new FtexException(L.T("err.dxgiUnsupported", dxgiFormat));
            }
            else if ((pfFlags & 0x4) != 0) // DDPF_FOURCC
            {
                switch (fourCc)
                {
                    case "DXT1": format = PixelFormatKind.Bc1; formatName = "DXT1 (BC1)"; break;
                    case "DXT2": format = PixelFormatKind.Bc2; formatName = L.T("fmt.dxt2"); break;
                    case "DXT3": format = PixelFormatKind.Bc2; formatName = "DXT3 (BC2)"; break;
                    case "DXT4": format = PixelFormatKind.Bc3; formatName = L.T("fmt.dxt4"); break;
                    case "DXT5": format = PixelFormatKind.Bc3; formatName = "DXT5 (BC3)"; break;
                    case "ATI1":
                    case "BC4U": format = PixelFormatKind.Bc4; formatName = "ATI1 (BC4)"; break;
                    case "ATI2":
                    case "BC5U": format = PixelFormatKind.Bc5; formatName = "ATI2 (BC5)"; break;
                    default: throw new FtexException(L.T("err.fourCcUnsupported", fourCc));
                }
            }
            else if ((pfFlags & 0x40) != 0) // DDPF_RGB
            {
                if (rgbBitCount == 32 && rMask == 0x00FF0000 && gMask == 0x0000FF00 && bMask == 0x000000FF && aMask == 0xFF000000)
                { format = PixelFormatKind.Bgra32; formatName = L.T("fmt.a8r8g8b8"); }
                else if (rgbBitCount == 32 && rMask == 0x00FF0000 && gMask == 0x0000FF00 && bMask == 0x000000FF)
                { format = PixelFormatKind.Bgra32; formatName = L.T("fmt.x8r8g8b8"); }
                else if (rgbBitCount == 24 && rMask == 0x00FF0000 && gMask == 0x0000FF00 && bMask == 0x000000FF)
                { format = PixelFormatKind.Rgb24; formatName = L.T("fmt.r8g8b8"); }
                else if (rgbBitCount == 16 && rMask == 0xF800 && gMask == 0x07E0 && bMask == 0x001F)
                { format = PixelFormatKind.R5G6B5; formatName = L.T("fmt.r5g6b5"); }
                else if (rgbBitCount == 16 && rMask == 0x7C00 && gMask == 0x03E0 && bMask == 0x001F && aMask == 0x8000)
                { format = PixelFormatKind.A1R5G5B5; formatName = L.T("fmt.a1r5g5b5"); }
                else if (rgbBitCount == 16 && rMask == 0x0F00 && gMask == 0x00F0 && bMask == 0x000F && aMask == 0xF000)
                { format = PixelFormatKind.A4R4G4B4; formatName = L.T("fmt.a4r4g4b4"); }
                else throw new FtexException(L.T("err.ddsRgbUnsupported", rgbBitCount,
                    rMask.ToString("X8"), gMask.ToString("X8"),
                    bMask.ToString("X8"), aMask.ToString("X8")));
            }
            else if ((pfFlags & 0x20000) != 0) // DDPF_LUMINANCE
            {
                format = PixelFormatKind.Luminance8; formatName = L.T("fmt.luminance8");
            }
            else
            {
                throw new FtexException(L.T("err.ddsPixelFormatUnknown",
                    pfFlags.ToString("X8"), fourCc));
            }

            var image = new TextureImage
            {
                FilePath = path,
                SourceKind = "DDS",
                PixelFormatName = formatName,
                Width = width,
                Height = height,
                Depth = depth <= 0 ? 1 : depth,
                DdsBytes = bytes
            };
            if (isCubemap) image.Warnings.Add(L.T("warn.cubemapFace"));
            if (isVolume) image.Warnings.Add(L.T("warn.volumeSlice", depth));

            // Desfaz o pitch (linhas podem ter preenchimento) nos formatos sem compressão.
            int bytesPerPixel = PixelDecoder.IsBlockCompressed(format) ? 0 :
                PixelDecoder.EncodedSize(format, 1, 1);
            int stride = 0;
            if (bytesPerPixel > 0 && pitchOrLinear > 0 && pitchOrLinear >= width * bytesPerPixel)
                stride = pitchOrLinear;

            int off = dataOffset;
            int w = width, h = height;
            for (int mip = 0; mip < mipCount; mip++)
            {
                int mw = Math.Max(1, w), mh = Math.Max(1, h);
                int size;
                byte[] encoded;
                if (stride > 0)
                {
                    // O pitch do cabeçalho vale só para o mip 0; cada mip tem
                    // o próprio pitch (largura do mip * bytes por pixel) e vem
                    // logo depois do anterior, sem o preenchimento do mip 0.
                    // Usar o pitch do mip 0 em todos os mips lia o mip 1 no
                    // lugar errado e dava "dados acabam no meio do mip 1".
                    int mipStride = mip == 0 ? stride : mw * bytesPerPixel;
                    size = mw * mh * bytesPerPixel;
                    encoded = new byte[size];
                    for (int y = 0; y < mh; y++)
                    {
                        if (off + y * mipStride + mw * bytesPerPixel > bytes.Length)
                            throw new FtexException(L.T("err.ddsDataEndsMip", mip));
                        Buffer.BlockCopy(bytes, off + y * mipStride, encoded, y * mw * bytesPerPixel, mw * bytesPerPixel);
                    }
                    off += mh * mipStride * (isVolume ? depth : 1);
                }
                else
                {
                    size = PixelDecoder.EncodedSize(format, mw, mh);
                    if (isVolume) size *= depth;
                    if (off + size > bytes.Length)
                        throw new FtexException(L.T("err.ddsDataEndsMipMissing", mip,
                            off + size - bytes.Length));
                    encoded = new byte[size];
                    Buffer.BlockCopy(bytes, off, encoded, 0, size);
                    off += size;
                }
                byte[] bgra = PixelDecoder.Decode(format, encoded, mw, mh);
                image.Mips.Add(new MipLevel
                {
                    Index = mip, Width = mw, Height = mh, Bgra = bgra, Encoded = encoded
                });
                w /= 2; h /= 2;
                if (mip >= 15) break;
            }

            image.Details = L.T("info.file", image.FileName) + "\r\n" +
                L.T("info.formatDds", formatName) + "\r\n" +
                L.T("info.dimensions", width, height) +
                (depth > 1 ? " x " + depth : "") + "\r\n" +
                "Mipmaps: " + image.Mips.Count +
                (isDx10 ? "\r\nDXGI: " + dxgiFormat : "") +
                (isCubemap ? "\r\n" + L.T("info.cubemapYes") : "");
            return image;
        }

        private static bool TryDxgiFormat(uint dxgi, out PixelFormatKind format, out string name)
        {
            switch (dxgi)
            {
                case 71: case 72: format = PixelFormatKind.Bc1; name = "BC1 (DXGI " + dxgi + ")"; return true;
                case 74: case 75: format = PixelFormatKind.Bc2; name = "BC2 (DXGI " + dxgi + ")"; return true;
                case 77: case 78: format = PixelFormatKind.Bc3; name = "BC3 (DXGI " + dxgi + ")"; return true;
                case 80: case 81: format = PixelFormatKind.Bc4; name = "BC4 (DXGI " + dxgi + ")"; return true;
                case 83: case 84: format = PixelFormatKind.Bc5; name = "BC5 (DXGI " + dxgi + ")"; return true;
                case 97: case 98: case 99: format = PixelFormatKind.Bc7; name = "BC7 (DXGI " + dxgi + ")"; return true;
                case 28: case 29: format = PixelFormatKind.Rgba32; name = "R8G8B8A8 (DXGI " + dxgi + ")"; return true;
                case 87: case 91: format = PixelFormatKind.Bgra32; name = "B8G8R8A8 (DXGI " + dxgi + ")"; return true;
                case 61: format = PixelFormatKind.Luminance8; name = "R8 (DXGI 61)"; return true;
                case 49: format = PixelFormatKind.R8G8; name = "R8G8 (DXGI 49)"; return true;
                default: format = PixelFormatKind.Bc1; name = null; return false;
            }
        }

        // ---- Construção de DDS ----

        private static void WriteI32(byte[] b, int off, int v)
        {
            b[off] = (byte)v; b[off + 1] = (byte)(v >> 8);
            b[off + 2] = (byte)(v >> 16); b[off + 3] = (byte)(v >> 24);
        }

        private static void WriteU32(byte[] b, int off, uint v) { WriteI32(b, off, (int)v); }

        private static void WriteFourCc(byte[] b, int off, string s)
        {
            for (int i = 0; i < 4; i++) b[off + i] = (byte)s[i];
        }

        /// <summary>
        /// Monta um arquivo DDS completo a partir dos mips crus (na ordem) e do formato.
        /// </summary>
        public static byte[] BuildDds(PixelFormatKind format, int width, int height,
            int depth, List<MipLevel> mips)
        {
            int total = 0;
            foreach (var m in mips) total += m.Encoded.Length;
            // BC7 não tem FourCC clássico: vai como DDS DX10 (cabeçalho
            // estendido de 20 bytes depois dos 128 do cabeçalho padrão).
            bool isDx10 = format == PixelFormatKind.Bc7;
            int headerSize = isDx10 ? 148 : 128;
            byte[] dds = new byte[headerSize + total];
            WriteU32(dds, 0, DdsMagic);
            WriteI32(dds, 4, 124); // tamanho do cabeçalho
            uint flags = 0x1 | 0x2 | 0x4 | 0x1000; // CAPS | HEIGHT | WIDTH | PIXELFORMAT
            if (mips.Count > 1) flags |= 0x20000; // MIPMAPCOUNT
            if (depth > 1) flags |= 0x800000; // DEPTH
            WriteU32(dds, 8, flags);
            WriteI32(dds, 12, height);
            WriteI32(dds, 16, width);
            int linear = PixelDecoder.IsBlockCompressed(format)
                ? PixelDecoder.EncodedSize(format, width, height)
                : width * PixelDecoder.EncodedSize(format, 1, 1);
            WriteI32(dds, 20, linear);
            WriteI32(dds, 24, depth > 1 ? depth : 0);
            WriteI32(dds, 28, mips.Count > 1 ? mips.Count : 0);
            // Pixel format em 76 (32 bytes).
            WriteI32(dds, 76, 32);
            switch (format)
            {
                case PixelFormatKind.Bc1:
                    WriteU32(dds, 80, 0x4); WriteFourCc(dds, 84, "DXT1"); break;
                case PixelFormatKind.Bc2:
                    WriteU32(dds, 80, 0x4); WriteFourCc(dds, 84, "DXT3"); break;
                case PixelFormatKind.Bc3:
                    WriteU32(dds, 80, 0x4); WriteFourCc(dds, 84, "DXT5"); break;
                case PixelFormatKind.Bc4:
                    WriteU32(dds, 80, 0x4); WriteFourCc(dds, 84, "ATI1"); break;
                case PixelFormatKind.Bc5:
                    WriteU32(dds, 80, 0x4); WriteFourCc(dds, 84, "ATI2"); break;
                case PixelFormatKind.Bc7:
                    WriteU32(dds, 80, 0x4); WriteFourCc(dds, 84, "DX10"); break;
                case PixelFormatKind.Bgra32:
                    WriteU32(dds, 80, 0x41); // RGB | ALPHAPIXELS
                    WriteI32(dds, 88, 32);
                    WriteU32(dds, 92, 0x00FF0000);
                    WriteU32(dds, 96, 0x0000FF00);
                    WriteU32(dds, 100, 0x000000FF);
                    WriteU32(dds, 104, 0xFF000000);
                    break;
                case PixelFormatKind.Rgb24:
                    WriteU32(dds, 80, 0x40); // RGB
                    WriteI32(dds, 88, 24);
                    WriteU32(dds, 92, 0x00FF0000);
                    WriteU32(dds, 96, 0x0000FF00);
                    WriteU32(dds, 100, 0x000000FF);
                    WriteU32(dds, 104, 0);
                    break;
                case PixelFormatKind.Luminance8:
                    WriteU32(dds, 80, 0x20000); // LUMINANCE
                    WriteI32(dds, 88, 8);
                    WriteU32(dds, 92, 0xFF);
                    break;
                default:
                    throw new FtexException(L.T("err.ddsExportUnsupported", format));
            }
            WriteU32(dds, 108, 0x1000); // DDSCAPS_TEXTURE
            if (mips.Count > 1) WriteU32(dds, 108, 0x1000 | 0x400000); // + MIPMAP
            if (isDx10)
            {
                // DDS_HEADER_DXT10: DXGI_FORMAT_BC7_UNORM, TEXTURE2D, 1 item.
                WriteU32(dds, 128, 98);
                WriteU32(dds, 132, 3);
                WriteU32(dds, 136, 0);
                WriteU32(dds, 140, 1);
                WriteU32(dds, 144, 0);
            }
            int off = headerSize;
            foreach (var m in mips)
            {
                Buffer.BlockCopy(m.Encoded, 0, dds, off, m.Encoded.Length);
                off += m.Encoded.Length;
            }
            return dds;
        }
    }
}
