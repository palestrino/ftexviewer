using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

namespace FtexViewer.Core
{
    /// <summary>
    /// Leitor do FTEX da Fox Engine (Metal Gear Solid V, PES 2016–2021 / eFootball).
    /// Formato documentado pelo projeto FtexTool (Atvaark, MIT):
    /// o .ftex guarda só o cabeçalho (64 bytes) + a tabela de mips (16 bytes por mip);
    /// os pixels ficam nos arquivos irmãos .ftexs ("nome.1.ftexs", "nome.2.ftexs"...),
    /// ou embutidos no próprio .ftex quando o mip aponta para o arquivo 0.
    /// Cada mip é guardado em chunks, que podem estar comprimidos em zlib.
    /// </summary>
    public static class FoxFtexReader
    {
        public static bool LooksLikeFoxFtex(byte[] head)
        {
            // "FTEX" + 4 bytes de assinatura que variam conforme a origem
            // do arquivo: 85 EB 01 40 nos clássicos da Fox Engine,
            // 5C 8F 02 40 nos pacotes de bola/badge do PES 2021. Por isso a
            // detecção é pela estrutura do cabeçalho, não pela assinatura
            // exata: tipo/largura/altura/profundidade (Int16 LE em 8..15),
            // mipmaps (byte 16) e o campo zerado em 24. Um cabeçalho MK8
            // (big-endian) lê altura 0 aqui, e um IW2 lê largura 0 —
            // nenhum dos dois passa neste teste.
            if (head == null || head.Length < 64) return false;
            if (head[0] != (byte)'F' || head[1] != (byte)'T' ||
                head[2] != (byte)'E' || head[3] != (byte)'X') return false;
            short type = BitConverter.ToInt16(head, 8);
            short width = BitConverter.ToInt16(head, 10);
            short height = BitConverter.ToInt16(head, 12);
            short depth = BitConverter.ToInt16(head, 14);
            if (type < 0 || type > 32) return false;
            if (width < 1 || width > 16384 || height < 1 || height > 16384) return false;
            if (depth < 1 || depth > 64) return false;
            if (head[16] < 1 || head[16] > 16) return false;
            if (BitConverter.ToInt32(head, 24) != 0) return false;
            return true;
        }

        private sealed class MipInfo
        {
            public int Offset;
            public int DecompressedSize;
            public int Size;
            public byte Index;
            public byte FtexsFileNumber;
            public short ChunkCount;
        }

        public static TextureImage Load(string path)
        {
            byte[] ftex = File.ReadAllBytes(path);
            if (ftex.Length < 64)
                throw new FtexException(L.T("err.foxTooShort", ftex.Length));

            using (var ms = new MemoryStream(ftex))
            using (var reader = new BinaryReader(ms, Encoding.Default))
            {
                // "FTEX" + 4 bytes de assinatura (variam conforme a origem
                // do arquivo; ver LooksLikeFoxFtex).
                byte[] magic = reader.ReadBytes(8);
                if (magic[0] != (byte)'F' || magic[1] != (byte)'T' ||
                    magic[2] != (byte)'E' || magic[3] != (byte)'X')
                    throw new FtexException(L.T("err.foxMagic"));

                short pixelFormatType = reader.ReadInt16();
                short width = reader.ReadInt16();
                short height = reader.ReadInt16();
                short depth = reader.ReadInt16();
                byte mipMapCount = reader.ReadByte();
                byte nrtFlag = reader.ReadByte();
                short unknownFlags = reader.ReadInt16();
                int one = reader.ReadInt32();
                int zero1 = reader.ReadInt32();
                int textureType = reader.ReadInt32();
                byte ftexsFileCount = reader.ReadByte();
                byte additionalFtexsFileCount = reader.ReadByte();
                reader.ReadByte();
                reader.ReadByte();
                reader.ReadInt32();
                reader.ReadInt32();
                reader.ReadInt32();
                byte[] hash = reader.ReadBytes(16);

                if (width <= 0 || height <= 0 || width > 16384 || height > 16384)
                    throw new FtexException(L.T("err.foxDimensions", width, height));
                if (mipMapCount < 1 || mipMapCount > 16)
                    throw new FtexException(L.T("err.mipCountInvalid", mipMapCount));
                if (ftex.Length < 64 + mipMapCount * 16)
                    throw new FtexException(L.T("err.mipTableCut", ftex.Length));

                PixelFormatKind format;
                string formatName;
                switch (pixelFormatType)
                {
                    case 0: format = PixelFormatKind.Bgra32; formatName = L.T("fmt.bgra8"); break;
                    case 1: format = PixelFormatKind.Luminance8; formatName = L.T("fmt.luminance8"); break;
                    case 2: format = PixelFormatKind.Bc1; formatName = "DXT1 (BC1)"; break;
                    case 3: format = PixelFormatKind.Bc2; formatName = "DXT3 (BC2)"; break;
                    case 4: format = PixelFormatKind.Bc3; formatName = "DXT5 (BC3)"; break;
                    case 11: format = PixelFormatKind.Bc7; formatName = "BC7"; break;
                    default:
                        throw new FtexException(L.T("err.foxPixelType", pixelFormatType));
                }

                var mipInfos = new List<MipInfo>();
                for (int i = 0; i < mipMapCount; i++)
                {
                    mipInfos.Add(new MipInfo
                    {
                        Offset = reader.ReadInt32(),
                        DecompressedSize = reader.ReadInt32(),
                        Size = reader.ReadInt32(),
                        Index = reader.ReadByte(),
                        FtexsFileNumber = reader.ReadByte(),
                        ChunkCount = reader.ReadInt16()
                    });
                }

                string dir = Path.GetDirectoryName(path) ?? "";
                string baseName = Path.GetFileNameWithoutExtension(path);

                // Carrega os arquivos .ftexs irmãos uma só vez (cache por número).
                var ftexsCache = new Dictionary<byte, byte[]>();
                var missing = new List<string>();

                var image = new TextureImage
                {
                    FilePath = path,
                    SourceKind = "Fox Engine (.ftex)",
                    PixelFormatName = formatName,
                    Width = width,
                    Height = height,
                    Depth = depth <= 0 ? 1 : depth
                };

                var details = new StringBuilder();
                details.AppendLine(L.T("info.file", image.FileName));
                details.AppendLine(L.T("info.formatFox", formatName));
                details.AppendLine(L.T("info.dimensions", width, height) +
                    (depth > 1 ? " x " + depth : ""));
                details.AppendLine(L.T("info.textureType", TextureTypeName(textureType),
                    textureType.ToString("X8")));
                details.AppendLine(L.T("info.foxMips", mipMapCount, ftexsFileCount,
                    unknownFlags, nrtFlag));
                details.AppendLine(L.T("info.hash",
                    BitConverter.ToString(hash).Replace("-", "").ToLowerInvariant()));
                details.AppendLine("Mips:");
                foreach (var info in mipInfos)
                {
                    string src = info.FtexsFileNumber == 0
                        ? image.FileName
                        : baseName + "." + info.FtexsFileNumber + ".ftexs";
                    details.AppendLine(L.T("info.mipLine", info.Index, src,
                        info.Offset, info.DecompressedSize, info.ChunkCount));
                }

                // Ordena por índice do mip (o DDS precisa de mip 0, 1, 2...).
                mipInfos.Sort((a, b) => a.Index.CompareTo(b.Index));

                foreach (var info in mipInfos)
                {
                    byte[] sourceBytes;
                    string sourceName;
                    if (info.FtexsFileNumber == 0)
                    {
                        sourceBytes = ftex;
                        sourceName = image.FileName;
                    }
                    else
                    {
                        sourceName = baseName + "." + info.FtexsFileNumber + ".ftexs";
                        if (!ftexsCache.TryGetValue(info.FtexsFileNumber, out sourceBytes))
                        {
                            string sibling = Path.Combine(dir, sourceName);
                            if (!File.Exists(sibling))
                            {
                                missing.Add(sourceName);
                                throw new FtexException(L.T("err.missingFtexs",
                                    sourceName, image.FileName));
                            }
                            sourceBytes = File.ReadAllBytes(sibling);
                            ftexsCache[info.FtexsFileNumber] = sourceBytes;
                        }
                    }

                    byte[] encoded = ReadMipData(sourceBytes, info, sourceName);
                    int mw = Math.Max(1, width >> info.Index);
                    int mh = Math.Max(1, height >> info.Index);
                    int expected = PixelDecoder.EncodedSize(format, mw, mh);
                    if (encoded.Length != expected)
                    {
                        image.Warnings.Add(L.T("warn.mipSizeRead", info.Index,
                            encoded.Length, expected));
                    }
                    byte[] bgra = PixelDecoder.Decode(format, encoded, mw, mh);
                    image.Mips.Add(new MipLevel
                    {
                        Index = info.Index, Width = mw, Height = mh,
                        Bgra = bgra, Encoded = encoded
                    });
                }

                image.Details = details.ToString().TrimEnd();
                image.DdsBytes = DdsReader.BuildDds(format, width, height,
                    image.Depth, image.Mips);
                if (image.Depth > 1)
                    image.Warnings.Add(L.T("warn.volumeSlice", depth));
                return image;
            }
        }

        private static byte[] ReadMipData(byte[] source, MipInfo info, string sourceName)
        {
            if (info.Offset < 0 || info.Offset > source.Length)
                throw new FtexException(L.T("err.mipOffsetOutside", info.Index,
                    sourceName, info.Offset));
            if (info.DecompressedSize < 0)
                throw new FtexException(L.T("err.mipSizeInvalid", info.Index));

            // ChunkCount 0: um único bloco cru, direto no offset.
            if (info.ChunkCount == 0)
            {
                if (info.Offset + info.DecompressedSize > source.Length)
                    throw new FtexException(L.T("err.mipCut", info.Index, sourceName,
                        info.Offset + info.DecompressedSize - source.Length));
                byte[] raw = new byte[info.DecompressedSize];
                Buffer.BlockCopy(source, info.Offset, raw, 0, info.DecompressedSize);
                return raw;
            }

            if (info.ChunkCount < 0)
                throw new FtexException(L.T("err.chunkCountNegative", info.Index));
            int indexBytes = info.ChunkCount * 8;
            if (info.Offset + indexBytes > source.Length)
                throw new FtexException(L.T("err.chunkTableCut", info.Index, sourceName));

            var outData = new MemoryStream(info.DecompressedSize);
            for (int c = 0; c < info.ChunkCount; c++)
            {
                int idxOff = info.Offset + c * 8;
                short compressedSize = (short)(source[idxOff] | (source[idxOff + 1] << 8));
                short chunkSize = (short)(source[idxOff + 2] | (source[idxOff + 3] << 8));
                uint encodedOffset = (uint)(source[idxOff + 4] | (source[idxOff + 5] << 8) |
                    (source[idxOff + 6] << 16) | (source[idxOff + 7] << 24));
                long dataOffset = encodedOffset > 0x80000000u
                    ? (long)info.Offset + (encodedOffset - 0x80000000u)
                    : (long)info.Offset + encodedOffset;

                if (compressedSize < 0 || chunkSize < 0)
                    throw new FtexException(L.T("err.chunkSizeInvalid", info.Index));
                if (dataOffset < 0 || dataOffset + compressedSize > source.Length)
                    throw new FtexException(L.T("err.chunkOutside", c, info.Index, sourceName));

                byte[] chunk = new byte[compressedSize];
                Buffer.BlockCopy(source, (int)dataOffset, chunk, 0, compressedSize);
                byte[] plain = compressedSize != chunkSize
                    ? ZlibHelper.Inflate(chunk, chunkSize)
                    : chunk;
                outData.Write(plain, 0, plain.Length);
            }
            byte[] result = outData.ToArray();
            if (result.Length != info.DecompressedSize)
                throw new FtexException(L.T("err.mipSizeMismatch", info.Index,
                    info.DecompressedSize, result.Length));
            return result;
        }

        private static string TextureTypeName(int type)
        {
            switch (type)
            {
                case 0x01000001: return "Material (srm/mtm)";
                case 0x01000003: return L.T("texType.diffuse");
                case 0x01000007: return "Cubemap (cbm)";
                case 0x01000009: return "Normal map (nrm)";
                default: return L.T("texType.unknown");
            }
        }
    }
}
