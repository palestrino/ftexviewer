using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace FtexViewer.Core
{
    /// <summary>
    /// Leitor do FTEX do jogo Independence War 2: Edge Of Chaos
    /// (arquivos .ftc comprimidos em DXT1 e .ftu sem compressão, RGB 24 bits).
    /// Especificação pública (Pillow / FtexImagePlugin, CC0, 16 out 2001):
    /// cabeçalho de 24 bytes, diretório de formatos e, para cada formato,
    /// mipmap_count blocos de (u32 tamanho + bytes).
    /// </summary>
    public static class IwFtexReader
    {
        public static bool LooksLikeIwFtex(byte[] head)
        {
            return head != null && head.Length >= 4 &&
                   head[0] == (byte)'F' && head[1] == (byte)'T' &&
                   head[2] == (byte)'E' && head[3] == (byte)'X';
        }

        public static TextureImage Load(string path)
        {
            byte[] bytes = File.ReadAllBytes(path);
            if (bytes.Length < 24)
                throw new FtexException(L.T("err.iwTooShort", bytes.Length));

            using (var ms = new MemoryStream(bytes))
            using (var reader = new BinaryReader(ms, Encoding.Default))
            {
                reader.ReadBytes(4); // magic "FTEX"
                uint version = reader.ReadUInt32();
                uint width = reader.ReadUInt32();
                uint height = reader.ReadUInt32();
                uint mipMapCount = reader.ReadUInt32();
                uint formatCount = reader.ReadUInt32();

                if (width < 1 || height < 1 || width > 16384 || height > 16384)
                    throw new FtexException(L.T("err.iwDimensions", width, height));
                if (mipMapCount < 1 || mipMapCount > 32)
                    throw new FtexException(L.T("err.mipCountInvalid", mipMapCount));
                if (formatCount < 1 || formatCount > 8)
                    throw new FtexException(L.T("err.iwFormatCount", formatCount));

                // Diretório de formatos: (formato, offset) por formato.
                var formats = new List<Tuple<int, int>>();
                for (int i = 0; i < formatCount; i++)
                {
                    int fmt = reader.ReadInt32();
                    int where = reader.ReadInt32();
                    formats.Add(Tuple.Create(fmt, where));
                }

                // Prefere DXT1 (0); senão RGB sem compressão (1).
                Tuple<int, int> chosen = null;
                foreach (var f in formats)
                    if (f.Item1 == 0) { chosen = f; break; }
                if (chosen == null)
                    foreach (var f in formats)
                        if (f.Item1 == 1) { chosen = f; break; }
                if (chosen == null)
                    throw new FtexException(L.T("err.iwNoFormat"));

                PixelFormatKind format;
                string formatName;
                if (chosen.Item1 == 0) { format = PixelFormatKind.Bc1; formatName = "DXT1 (BC1)"; }
                else { format = PixelFormatKind.Rgb24; formatName = L.T("fmt.rgb24"); }

                if (chosen.Item2 < 0 || chosen.Item2 >= bytes.Length)
                    throw new FtexException(L.T("err.iwOffsetOutside", chosen.Item2));

                var image = new TextureImage
                {
                    FilePath = path,
                    SourceKind = "FTEX IW2 (.ftc/.ftu)",
                    PixelFormatName = formatName,
                    Width = (int)width,
                    Height = (int)height,
                    Depth = 1
                };
                if (formatCount > 1)
                    image.Warnings.Add(L.T("warn.iwFormats", formatCount,
                        chosen.Item1, formatName));

                int pos = chosen.Item2;
                int w = (int)width, h = (int)height;
                for (int mip = 0; mip < mipMapCount; mip++)
                {
                    int mw = Math.Max(1, w), mh = Math.Max(1, h);
                    if (pos + 4 > bytes.Length)
                        throw new FtexException(L.T("err.iwDataEnds", mip));
                    int size = BitConverter.ToInt32(bytes, pos);
                    pos += 4;
                    if (size < 0 || pos + size > bytes.Length)
                        throw new FtexException(L.T("err.iwMipCut", mip, size));
                    int expected = PixelDecoder.EncodedSize(format, mw, mh);
                    if (size != expected)
                        image.Warnings.Add(L.T("warn.mipSizeExpected", mip, size, expected));
                    byte[] encoded = new byte[size];
                    Buffer.BlockCopy(bytes, pos, encoded, 0, size);
                    pos += size;
                    byte[] bgra = PixelDecoder.Decode(format, encoded, mw, mh);
                    image.Mips.Add(new MipLevel
                    {
                        Index = mip, Width = mw, Height = mh, Bgra = bgra, Encoded = encoded
                    });
                    w /= 2; h /= 2;
                }

                image.Details = L.T("info.file", image.FileName) + "\r\n" +
                    L.T("info.formatIw", formatName, version) + "\r\n" +
                    L.T("info.dimensions", width, height) + "\r\n" +
                    L.T("info.iwMips", image.Mips.Count, formatCount);
                image.DdsBytes = DdsReader.BuildDds(format, (int)width, (int)height, 1, image.Mips);
                return image;
            }
        }
    }
}
