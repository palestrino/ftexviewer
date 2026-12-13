using System;

namespace FtexViewer.Core
{
    /// <summary>
    /// Decodificador BC7 (BPTC): blocos 4x4 de 16 bytes, modos 0 a 7.
    /// Implementado a partir da especificação Khronos
    /// EXT_texture_compression_bptc (Table.M de modos e pesos de
    /// interpolação); as tabelas de partição e de âncoras foram conferidas
    /// contra um decodificador de referência, partição por partição.
    /// Saída BGRA 32bpp (ordem na memória: B, G, R, A).
    /// </summary>
    public static class Bc7Decoder
    {
        // Por modo: subsets, bits de partição, bits de rotação, bits de
        // seleção de índice, bits de cor, bits de alfa, P-bit por endpoint,
        // P-bit compartilhado, bits de índice, bits de índice secundário.
        private static readonly int[,] Modes =
        {
            { 3, 4, 0, 0, 4, 0, 1, 0, 3, 0 },
            { 2, 6, 0, 0, 6, 0, 0, 1, 3, 0 },
            { 3, 6, 0, 0, 5, 0, 0, 0, 2, 0 },
            { 2, 6, 0, 0, 7, 0, 1, 0, 2, 0 },
            { 1, 0, 2, 1, 5, 6, 0, 0, 2, 3 },
            { 1, 0, 2, 0, 7, 8, 0, 0, 2, 2 },
            { 1, 0, 0, 0, 7, 7, 1, 0, 4, 0 },
            { 2, 6, 0, 0, 5, 5, 1, 0, 2, 0 }
        };

        private static readonly int[] Weights2 = { 0, 21, 43, 64 };
        private static readonly int[] Weights3 = { 0, 9, 18, 27, 37, 46, 55, 64 };
        private static readonly int[] Weights4 =
            { 0, 4, 9, 13, 17, 21, 26, 30, 34, 38, 43, 47, 51, 55, 60, 64 };

        // Subset de cada pixel do bloco (ordem x-major: pixel = y*4 + x),
        // um caractere por pixel, uma linha por partição.
        private static readonly string[] Partition2 =
        {
            "0011001100110011", "0001000100010001", "0111011101110111", "0001001100110111",
            "0000000100010011", "0011011101111111", "0001001101111111", "0000000100110111",
            "0000000000010011", "0011011111111111", "0000000101111111", "0000000000010111",
            "0001011111111111", "0000000011111111", "0000111111111111", "0000000000001111",
            "0000100011101111", "0111000100000000", "0000000010001110", "0111001100010000",
            "0011000100000000", "0000100011001110", "0000000010001100", "0111001100110001",
            "0011000100010000", "0000100010001100", "0110011001100110", "0011011001101100",
            "0001011111101000", "0000111111110000", "0111000110001110", "0011100110011100",
            "0101010101010101", "0000111100001111", "0101101001011010", "0011001111001100",
            "0011110000111100", "0101010110101010", "0110100101101001", "0101101010100101",
            "0111001111001110", "0001001111001000", "0011001001001100", "0011101111011100",
            "0110100110010110", "0011110011000011", "0110011010011001", "0000011001100000",
            "0100111001000000", "0010011100100000", "0000001001110010", "0000010011100100",
            "0110110010010011", "0011011011001001", "0110001110011100", "0011100111000110",
            "0110110011001001", "0110001100111001", "0111111010000001", "0001100011100111",
            "0000111100110011", "0011001111110000", "0010001011101110", "0100010001110111"
        };

        private static readonly string[] Partition3 =
        {
            "0011001102212222", "0001001122112221", "0000200122112211", "0222002200110111",
            "0000000011221122", "0011001100220022", "0022002211111111", "0011001122112211",
            "0000000011112222", "0000111111112222", "0000111122222222", "0012001200120012",
            "0112011201120112", "0122012201220122", "0011011211221222", "0011200122002220",
            "0001001101121122", "0111001120012200", "0000112211221122", "0022002200221111",
            "0111011102220222", "0001000122212221", "0000001101220122", "0000110022102210",
            "0122012200110000", "0012001211222222", "0110122112210110", "0000011012211221",
            "0022110211020022", "0110011020022222", "0011012201220011", "0000200022112221",
            "0000000211221222", "0222002200120011", "0011001200220222", "0120012001200120",
            "0000111122220000", "0120120120120120", "0120201212010120", "0011220011220011",
            "0011112222000011", "0101010122222222", "0000000021212121", "0022112200221122",
            "0022001100220011", "0220122102201221", "0101222222220101", "0000212121212121",
            "0101010101012222", "0222011102220111", "0002111200021112", "0000211221122112",
            "0222011101110222", "0002111211120002", "0110011001102222", "0000000021122112",
            "0110011022222222", "0022001100110022", "0022112211220022", "0000000000002112",
            "0002000100020001", "0222122202221222", "0101222222222222", "0111201122012220"
        };

        // Pixel âncora do subset 1 (2 subsets) e dos subsets 1 e 2
        // (3 subsets): o índice desse pixel é guardado com um bit a menos
        // (o bit alto é sempre zero). O âncora do subset 0 é o pixel 0.
        private static readonly int[] Anchor2 =
        {
            15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15,
            15,  2,  8,  2,  2,  8,  8, 15,  2,  8,  2,  2,  8,  8,  2,  2,
            15, 15,  6,  8,  2,  8, 15, 15,  2,  8,  2,  2,  2, 15, 15,  6,
             6,  2,  6,  8, 15, 15,  2,  2, 15, 15, 15, 15, 15,  2,  2, 15
        };

        private static readonly int[] Anchor3a =
        {
             3,  3, 15, 15,  8,  3, 15, 15,  8,  8,  6,  6,  6,  5,  3,  3,
             3,  3,  8, 15,  3,  3,  6, 10,  5,  8,  8,  6,  8,  5, 15, 15,
             8, 15,  3,  5,  6, 10,  8, 15, 15,  3, 15,  5, 15, 15, 15, 15,
             3, 15,  5,  5,  5,  8,  5, 10,  5, 10,  8, 13, 15, 12,  3,  3
        };

        private static readonly int[] Anchor3b =
        {
            15,  8,  8,  3, 15, 15,  3,  8, 15, 15, 15, 15, 15, 15, 15,  8,
            15,  8, 15,  3, 15,  8, 15,  8,  3, 15,  6, 10, 15, 15, 10,  8,
            15,  3, 15, 10, 10,  8,  9, 10,  6, 15,  8, 15,  3,  6,  6,  8,
            15,  3, 15, 15, 15, 15, 15, 15, 15, 15, 15, 15,  3, 15, 15,  8
        };

        public static void Decode(byte[] data, int width, int height, byte[] bgra)
        {
            int blocksX = Math.Max(1, (width + 3) / 4);
            int blocksY = Math.Max(1, (height + 3) / 4);
            for (int by = 0; by < blocksY; by++)
                for (int bx = 0; bx < blocksX; bx++)
                    DecodeBlock(data, (by * blocksX + bx) * 16, bx * 4, by * 4,
                        width, height, bgra);
        }

        private struct BitReader
        {
            public ulong Lo;
            public ulong Hi;
            public int Pos;

            public int Read(int bits)
            {
                if (bits == 0) return 0;
                ulong v;
                if (Pos + bits <= 64)
                    v = Lo >> Pos;
                else if (Pos >= 64)
                    v = Hi >> (Pos - 64);
                else
                    v = (Lo >> Pos) | (Hi << (64 - Pos));
                Pos += bits;
                return (int)(v & ((1UL << bits) - 1UL));
            }
        }

        private static int Unquantize(int value, int bits)
        {
            // Replica os bits altos nos baixos até preencher 8 bits.
            if (bits >= 8) return value;
            return (value << (8 - bits)) | (value >> (2 * bits - 8));
        }

        private static bool IsAnchor(int pixel, int subsets, int partition)
        {
            if (pixel == 0) return true;
            if (subsets == 2) return pixel == Anchor2[partition];
            if (subsets == 3)
                return pixel == Anchor3a[partition] || pixel == Anchor3b[partition];
            return false;
        }

        private static int[] WeightsFor(int indexBits)
        {
            return indexBits == 2 ? Weights2 : indexBits == 3 ? Weights3 : Weights4;
        }

        private static int Interpolate(int e0, int e1, int weight)
        {
            return (e0 * (64 - weight) + e1 * weight + 32) >> 6;
        }

        private static void DecodeBlock(byte[] data, int off, int x0, int y0,
            int width, int height, byte[] bgra)
        {
            int firstByte = data[off];
            if (firstByte == 0)
            {
                // Byte baixo zero é modo reservado: bloco transparente.
                for (int y = 0; y < 4 && y0 + y < height; y++)
                    for (int x = 0; x < 4 && x0 + x < width; x++)
                    {
                        int o = ((y0 + y) * width + (x0 + x)) * 4;
                        bgra[o] = bgra[o + 1] = bgra[o + 2] = bgra[o + 3] = 0;
                    }
                return;
            }
            int mode = 0;
            while (((firstByte >> mode) & 1) == 0) mode++;

            var reader = new BitReader
            {
                Lo = BitConverter.ToUInt64(data, off),
                Hi = BitConverter.ToUInt64(data, off + 8),
                Pos = mode + 1
            };

            int subsets = Modes[mode, 0];
            int partitionBits = Modes[mode, 1];
            int rotationBits = Modes[mode, 2];
            int indexSelectBits = Modes[mode, 3];
            int colorBits = Modes[mode, 4];
            int alphaBits = Modes[mode, 5];
            bool endpointPBits = Modes[mode, 6] != 0;
            bool sharedPBits = Modes[mode, 7] != 0;
            int indexBits = Modes[mode, 8];
            int indexBits2 = Modes[mode, 9];

            int partition = reader.Read(partitionBits);
            int rotation = reader.Read(rotationBits);
            int indexSelect = reader.Read(indexSelectBits);

            // Endpoints canal a canal (R, G, B e depois A), subset a subset,
            // endpoint 0 e 1: ep[subset, endpoint, canal].
            var ep = new int[3, 2, 4];
            for (int ch = 0; ch < 3; ch++)
                for (int s = 0; s < subsets; s++)
                    for (int e = 0; e < 2; e++)
                        ep[s, e, ch] = reader.Read(colorBits);
            if (alphaBits > 0)
                for (int s = 0; s < subsets; s++)
                    for (int e = 0; e < 2; e++)
                        ep[s, e, 3] = reader.Read(alphaBits);

            var pbit = new int[3, 2];
            bool hasPBit = endpointPBits || sharedPBits;
            if (endpointPBits)
                for (int s = 0; s < subsets; s++)
                    for (int e = 0; e < 2; e++)
                        pbit[s, e] = reader.Read(1);
            else if (sharedPBits)
            {
                int shared = reader.Read(2);
                pbit[0, 0] = pbit[0, 1] = shared & 1;
                pbit[1, 0] = pbit[1, 1] = (shared >> 1) & 1;
            }

            // Desquantiza os endpoints para 8 bits por canal. O P-bit entra
            // como bit abaixo dos bits de cor/alfa.
            for (int s = 0; s < subsets; s++)
                for (int e = 0; e < 2; e++)
                    for (int ch = 0; ch < 4; ch++)
                    {
                        if (ch == 3 && alphaBits == 0)
                        {
                            ep[s, e, ch] = 255;
                            continue;
                        }
                        int bits = ch == 3 ? alphaBits : colorBits;
                        int value = ep[s, e, ch];
                        if (hasPBit)
                        {
                            value = (value << 1) | pbit[s, e];
                            bits++;
                        }
                        ep[s, e, ch] = Unquantize(value, bits);
                    }

            string pattern = subsets == 2 ? Partition2[partition]
                : subsets == 3 ? Partition3[partition] : null;
            var primary = new int[16];
            var secondary = new int[16];
            for (int i = 0; i < 16; i++)
                primary[i] = reader.Read(
                    indexBits - (IsAnchor(i, subsets, partition) ? 1 : 0));
            if (indexBits2 > 0)
                for (int i = 0; i < 16; i++)
                    secondary[i] = reader.Read(
                        indexBits2 - (IsAnchor(i, subsets, partition) ? 1 : 0));

            // Qual conjunto de índices alimenta a cor e qual alimenta o alfa.
            bool colorFromSecondary = indexSelectBits > 0 && indexSelect != 0;
            bool alphaFromSecondary = indexBits2 > 0 && !colorFromSecondary;
            int[] colorWeights = WeightsFor(colorFromSecondary ? indexBits2 : indexBits);
            int[] alphaWeights = WeightsFor(alphaFromSecondary ? indexBits2 : indexBits);

            for (int i = 0; i < 16; i++)
            {
                int x = x0 + (i % 4);
                int y = y0 + (i / 4);
                if (x >= width || y >= height) continue;
                int s = pattern == null ? 0 : pattern[i] - '0';
                int wc = colorWeights[colorFromSecondary ? secondary[i] : primary[i]];
                int wa = alphaWeights[alphaFromSecondary ? secondary[i] : primary[i]];
                int r = Interpolate(ep[s, 0, 0], ep[s, 1, 0], wc);
                int g = Interpolate(ep[s, 0, 1], ep[s, 1, 1], wc);
                int b = Interpolate(ep[s, 0, 2], ep[s, 1, 2], wc);
                int a = Interpolate(ep[s, 0, 3], ep[s, 1, 3], wa);
                if (rotation == 1) { int t = a; a = r; r = t; }
                else if (rotation == 2) { int t = a; a = g; g = t; }
                else if (rotation == 3) { int t = a; a = b; b = t; }
                int o = (y * width + x) * 4;
                bgra[o] = (byte)b;
                bgra[o + 1] = (byte)g;
                bgra[o + 2] = (byte)r;
                bgra[o + 3] = (byte)a;
            }
        }
    }
}
