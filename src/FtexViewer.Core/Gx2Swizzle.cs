using System;

namespace FtexViewer.Core
{
    /// <summary>
    /// Deswizzle de superfícies GX2 (Wii U — Mario Kart 8, Splatoon, Zelda BOTW...).
    ///
    /// No GX2 a textura não fica guardada linha por linha: os pixels/blocos são
    /// organizados em micro-tiles 8x8 e, no modo macro-tiled, em macro-tiles
    /// (32x16, 16x32 ou 8x64 elementos) com os bytes embaralhados entre os pipes
    /// e bancos de memória do GPU. O endereço de cada elemento segue o algoritmo
    /// de endereçamento da AMD AddrLib (documentação pública do GPUOpen, a mesma
    /// matemática usada pelo driver GX2 do Wii U). Implementação própria em C#,
    /// sem dependências, escrita a partir da descrição pública do algoritmo.
    ///
    /// Só texturas 2D, sem MSAA e com 1 fatia (o caso de praticamente todo .ftex
    /// de jogo): a altura alinhada da superfície não entra no endereço quando a
    /// profundidade é 1, então o deswizzle só precisa da largura, do pitch, do
    /// tile mode do mip e do swizzle.
    /// </summary>
    public static class Gx2Swizzle
    {
        /// <summary>Geometria de um nível de mip já resolvida para o deswizzle.</summary>
        public sealed class MipLayout
        {
            /// <summary>Pitch da superfície em elementos (blocos p/ BCn, pixels p/ o resto).</summary>
            public uint Pitch;
            /// <summary>Tile mode efetivo deste mip (pode ser menor que o do cabeçalho).</summary>
            public uint TileMode;
            /// <summary>Tamanho guardado deste mip, em bytes.</summary>
            public uint SurfaceSize;
            /// <summary>Largura lógica em elementos (blocos p/ BCn).</summary>
            public int ElemWidth;
            /// <summary>Altura lógica em elementos (blocos p/ BCn).</summary>
            public int ElemHeight;
            /// <summary>Bits por elemento (bloco p/ BCn, pixel p/ o resto).</summary>
            public uint BitsPerElement;
        }

        // Ordem de troca de bancos no macro-tiled (tabela da AddrLib).
        private static readonly byte[] BankSwapOrder = { 0, 1, 3, 2, 6, 7, 5, 4, 0, 0 };

        /// <summary>Bits por elemento (bloco ou pixel) de um formato GX2. 0 = desconhecido.</summary>
        public static uint BitsPerElement(uint format)
        {
            switch (format & 0x3F)
            {
                case 0x01: // TC_R8_UNORM
                case 0x02: // T_R4_G4_UNORM
                    return 8;
                case 0x05: // TCD_R16_UNORM
                case 0x07: // TC_R8_G8_UNORM
                case 0x08: // TCS_R5_G6_B5_UNORM
                case 0x09: // (16 bits)
                case 0x0A: // TC_R5_G5_B5_A1_UNORM
                case 0x0B: // TC_R4_G4_B4_A4_UNORM
                case 0x0C: // TC_A1_B5_G5_R5_UNORM
                case 0x27: // (YUV 16 bits)
                case 0x28: // (16 bits)
                    return 16;
                case 0x2C: // (24 bits, empacotado)
                    return 24;
                case 0x0F: // TC_R16_G16_UNORM
                case 0x11: // D_D24_S8_UNORM
                case 0x16: // TC_R11_G11_B10_FLOAT
                case 0x19: // TCS_R10_G10_B10_A2_UNORM
                case 0x1A: // TCS_R8_G8_B8_A8_UNORM
                case 0x1B: // TCS_A2_B10_G10_R10_UNORM
                case 0x29: // (32 bits)
                case 0x2A: // (32 bits)
                case 0x2B: // (32 bits)
                    return 32;
                case 0x2D: // (48 bits)
                case 0x2E: // (48 bits)
                    return 48;
                case 0x1D: // TC_R32_G32_UINT
                case 0x1E: // TC_R32_G32_FLOAT
                case 0x1F: // TC_R16_G16_B16_A16_UNORM
                case 0x20: // TC_R16_G16_B16_A16_FLOAT
                case 0x31: // T_BC1
                case 0x34: // T_BC4
                    return 64;
                case 0x2F: // (96 bits)
                    return 96;
                case 0x22: // TC_R32_G32_B32_A32_UINT
                case 0x23: // TC_R32_G32_B32_A32_FLOAT
                case 0x32: // T_BC2
                case 0x33: // T_BC3
                case 0x35: // T_BC5
                case 0x36: // T_BC6
                case 0x37: // T_BC7
                    return 128;
                default:
                    return 0;
            }
        }

        public static bool IsBlockCompressed(uint format)
        {
            uint b = format & 0x3F;
            return b >= 0x31 && b <= 0x37;
        }

        /// <summary>
        /// Resolve o pitch, o tile mode efetivo e o tamanho guardado de um mip.
        /// Equivale ao getSurfaceInfo do GX2 para textura 2D, AA 1x, 1 fatia.
        /// </summary>
        public static MipLayout GetMipLayout(uint format, int width, int height, uint tileMode, int level)
        {
            if (tileMode > 16)
                throw new FtexException(L.T("err.gx2TileMode", tileMode));
            uint bpp = BitsPerElement(format);
            if (bpp == 0)
                throw new FtexException(L.T("err.gx2FormatBpe", format.ToString("X")));
            bool bc = IsBlockCompressed(format);
            int expand = bc ? 4 : 1;

            // LINEAR_SPECIAL (16): caminho próprio do GX2 — sem nextPow2,
            // só alinha as dimensões ao tamanho do bloco.
            if (tileMode == 16)
            {
                uint wPx = AlignUp((uint)Math.Max(1, width >> level), (uint)expand);
                uint hPx = AlignUp((uint)Math.Max(1, height >> level), (uint)expand);
                uint wEl = Math.Max(1, wPx / (uint)expand);
                uint hEl = Math.Max(1, hPx / (uint)expand);
                return new MipLayout
                {
                    Pitch = wEl, TileMode = 16,
                    SurfaceSize = (uint)((long)wEl * hEl * bpp / 8),
                    ElemWidth = (int)wEl, ElemHeight = (int)hEl,
                    BitsPerElement = bpp
                };
            }

            // Dimensões do mip em pixels; para BCn o mip é arredondado
            // (alinhado a 4 no nível 0, próxima potência de 2 nos demais).
            uint wPix = (uint)Math.Max(1, width >> level);
            uint hPix = (uint)Math.Max(1, height >> level);
            if (bc)
            {
                if (level == 0) { wPix = AlignUp(wPix, 4); hPix = AlignUp(hPix, 4); }
                else { wPix = NextPow2(wPix); hPix = NextPow2(hPix); }
            }
            uint wEl2 = Math.Max(1, wPix / (uint)expand);
            uint hEl2 = Math.Max(1, hPix / (uint)expand);

            uint tm = ComputeMipTileMode(tileMode, bpp, level, wEl2, hEl2);
            uint pitch, surfSize, effTm = tm;

            if (tm == 0 || tm == 1)
            {
                // Linear / linear alinhado.
                uint ew = wEl2, eh = hEl2;
                if (level > 0) { ew = NextPow2(ew); eh = NextPow2(eh); }
                uint pitchAlign = tm == 0
                    ? (bpp != 1 ? 1u : 8u)
                    : Math.Max(0x40u, 2048u / bpp);
                pitch = AlignUp(ew, pitchAlign);
                uint hgt = AlignUp(eh, 1);
                surfSize = (uint)((long)hgt * pitch * bpp / 8);
            }
            else if (tm == 2 || tm == 3)
            {
                // Micro-tiled (1D).
                uint ew = wEl2, eh = hEl2;
                if (level > 0) { ew = NextPow2(ew); eh = NextPow2(eh); }
                uint thickness = tm == 3 ? 4u : 1u;
                if (tm == 3) { effTm = 2; thickness = 1; } // 1 fatia < 4: vira THIN1
                uint pitchAlign = Math.Max(8u, 256u / bpp / thickness);
                pitch = AlignUp(ew, pitchAlign);
                uint hgt = AlignUp(eh, 8);
                surfSize = (uint)((long)hgt * pitch * bpp / 8);
            }
            else
            {
                // Macro-tiled (2D/3D).
                uint ew = wEl2, eh = hEl2;
                if (level > 0) { ew = NextPow2(ew); eh = NextPow2(eh); }
                if (tm == 7) effTm = 4; // 1 fatia < 4: THICK vira THIN1
                bool useMacro;
                if (effTm == tileMode || level == 0 ||
                    !IsThickMacroTiled(tileMode) || IsThickMacroTiled(effTm))
                {
                    useMacro = true;
                }
                else
                {
                    // Base grossa, modo fino, mip > 0: se o mip ficou pequeno
                    // demais para o macro-tile, cai para micro-tiled.
                    uint pAlignBase, hAlignBase;
                    MacroAlignments(tileMode, bpp, out pAlignBase, out hAlignBase);
                    uint factor = Math.Max(1u, 32u / bpp);
                    useMacro = !(ew < pAlignBase * factor || eh < hAlignBase);
                }
                if (!useMacro)
                {
                    uint pitchAlign = Math.Max(8u, 256u / bpp);
                    pitch = AlignUp(ew, pitchAlign);
                    uint hgt = AlignUp(eh, 8);
                    surfSize = (uint)((long)hgt * pitch * bpp / 8);
                    effTm = 2;
                }
                else
                {
                    uint pAlign, hAlign;
                    MacroAlignments(effTm, bpp, out pAlign, out hAlign);
                    uint bankW = BankSwappedWidth(effTm, bpp, 1, wEl2);
                    if (bankW > pAlign) pAlign = bankW;
                    pitch = AlignUp(ew, pAlign);
                    uint hgt = AlignUp(eh, hAlign);
                    surfSize = (uint)((long)hgt * pitch * bpp / 8);
                }
            }

            return new MipLayout
            {
                Pitch = pitch, TileMode = effTm, SurfaceSize = surfSize,
                ElemWidth = (int)wEl2, ElemHeight = (int)hEl2,
                BitsPerElement = bpp
            };
        }

        /// <summary>
        /// Deswizzle de um mip: dados guardados (com pitch da superfície) para
        /// dados lineares (linhas de elemWidth elementos). tileMode é o efetivo
        /// do mip, como devolvido por GetMipLayout.
        /// </summary>
        public static byte[] Deswizzle(byte[] data, int elemWidth, int elemHeight,
            uint pitch, uint bitsPerElement, uint tileMode, uint swizzle)
        {
            uint bytesPerElement = bitsPerElement / 8;
            if (bytesPerElement == 0)
                throw new FtexException(L.T("err.gx2BpeInvalid", bitsPerElement));
            if (data == null)
                throw new FtexException(L.T("err.gx2NoData"));

            uint addrMode = tileMode == 16 ? 0 : tileMode; // LINEAR_SPECIAL é linear
            uint pipeSwizzle = (swizzle >> 8) & 1;
            uint bankSwizzle = (swizzle >> 9) & 3;

            byte[] result = new byte[(long)elemWidth * elemHeight * bytesPerElement];
            for (int y = 0; y < elemHeight; y++)
            {
                for (int x = 0; x < elemWidth; x++)
                {
                    ulong pos;
                    if (addrMode == 0 || addrMode == 1)
                        pos = ((ulong)y * pitch + (uint)x) * bytesPerElement;
                    else if (addrMode == 2 || addrMode == 3)
                        pos = MicroTiledAddr(x, y, bitsPerElement, pitch, addrMode);
                    else
                        pos = MacroTiledAddr(x, y, bitsPerElement, pitch, addrMode,
                            pipeSwizzle, bankSwizzle);
                    long linear = ((long)y * elemWidth + x) * bytesPerElement;
                    if (pos + bytesPerElement <= (ulong)data.Length)
                        Buffer.BlockCopy(data, (int)pos, result, (int)linear, (int)bytesPerElement);
                }
            }
            return result;
        }

        // ---- tile mode do mip (rebaixado conforme o mip encolhe) ----

        private static uint ComputeMipTileMode(uint baseTileMode, uint bpp, int level,
            uint width, uint height)
        {
            if (level == 0) return baseTileMode;
            if (bpp == 24 || bpp == 48 || bpp == 96) bpp /= 3;

            uint widtha = NextPow2(width);
            uint heighta = NextPow2(height);
            uint mode = ConvertToNonBankSwappedMode(baseTileMode);
            uint thickness = SurfaceThickness(mode);
            uint microTileBytes = (bpp * (thickness << 6) + 7) >> 3;
            uint widthAlignFactor = 1;
            if (microTileBytes < 256)
                widthAlignFactor = Math.Max(1, 256 / microTileBytes);

            uint macroTileWidth = 32, macroTileHeight = 16;
            if (mode == 4 || mode == 12)
            {
                if (widtha < widthAlignFactor * macroTileWidth || heighta < macroTileHeight)
                    mode = 2;
            }
            else if (mode == 5)
            {
                macroTileWidth = 16; macroTileHeight = 32;
                if (widtha < widthAlignFactor * macroTileWidth || heighta < macroTileHeight)
                    mode = 2;
            }
            else if (mode == 6)
            {
                macroTileWidth = 8; macroTileHeight = 64;
                if (widtha < widthAlignFactor * macroTileWidth || heighta < macroTileHeight)
                    mode = 2;
            }
            else if (mode == 7 || mode == 13)
            {
                if (widtha < widthAlignFactor * macroTileWidth || heighta < macroTileHeight)
                    mode = 3;
            }
            // 1 fatia < 4: modos grossos caem para os finos correspondentes.
            if (mode == 3) mode = 2;
            else if (mode == 7) mode = 4;
            else if (mode == 13) mode = 12;
            return mode;
        }

        private static void MacroAlignments(uint tileMode, uint bpp,
            out uint pitchAlign, out uint heightAlign)
        {
            uint aspect = MacroTileAspectRatio(tileMode);
            uint thickness = SurfaceThickness(tileMode);
            uint b = bpp;
            if (b == 24 || b == 48 || b == 96) b /= 3;
            else if (b == 3) b = 1;
            uint macroTileWidth = 32 / aspect;
            uint macroTileHeight = aspect * 16;
            pitchAlign = Math.Max(macroTileWidth,
                macroTileWidth * (256 / b / (8 * thickness)));
            heightAlign = macroTileHeight;
        }

        // ---- endereços ----

        private static ulong MicroTiledAddr(int x, int y, uint bppBits, uint pitch, uint tileMode)
        {
            uint thickness = tileMode == 3 ? 4u : 1u;
            uint microTileBytes = (64 * thickness * bppBits + 7) / 8;
            uint microTilesPerRow = pitch >> 3;
            uint idxX = (uint)x >> 3, idxY = (uint)y >> 3;
            ulong microTileOffset = (ulong)microTileBytes * (idxX + idxY * microTilesPerRow);
            uint pixelIndex = PixelIndexWithinMicroTile(x, y, bppBits, tileMode);
            ulong pixelOffset = (ulong)(bppBits * pixelIndex) >> 3;
            return pixelOffset + microTileOffset;
        }

        private static ulong MacroTiledAddr(int x, int y, uint bppBits, uint pitch,
            uint tileMode, uint pipeSwizzle, uint bankSwizzle)
        {
            uint thickness = SurfaceThickness(tileMode);
            uint pixelIndex = PixelIndexWithinMicroTile(x, y, bppBits, tileMode);
            // sample = 0, fatia = 0: só o deslocamento dentro do micro-tile.
            ulong elemOffset = (ulong)(bppBits * pixelIndex + 7) / 8;

            uint pipe = PipeFromCoord(x, y);
            uint bank = BankFromCoord(x, y);
            uint swizzle = pipeSwizzle + 2 * bankSwizzle;
            uint bankPipe = pipe + 2 * bank;
            uint rotation = RotationFromTileMode(tileMode);
            bankPipe ^= swizzle + 0 * rotation; // fatia 0, sem split de amostra
            bankPipe %= 8;
            pipe = bankPipe % 2;
            bank = bankPipe / 2;

            uint macroTilePitch, macroTileHeight;
            if (tileMode == 5 || tileMode == 9) { macroTilePitch = 16; macroTileHeight = 32; }
            else if (tileMode == 6 || tileMode == 10) { macroTilePitch = 8; macroTileHeight = 64; }
            else { macroTilePitch = 32; macroTileHeight = 16; }

            uint macroTilesPerRow = pitch / macroTilePitch;
            uint macroTileBytes = (thickness * bppBits * macroTileHeight * macroTilePitch + 7) / 8;
            uint macroTileIndexX = (uint)x / macroTilePitch;
            uint macroTileIndexY = (uint)y / macroTileHeight;
            ulong macroTileOffset = (ulong)(macroTileIndexX + macroTilesPerRow * macroTileIndexY) * macroTileBytes;

            if (IsBankSwapped(tileMode))
            {
                uint bankSwapWidth = BankSwappedWidth(tileMode, bppBits, 1, pitch);
                uint swapIndex = macroTilePitch * macroTileIndexX / bankSwapWidth;
                bank ^= BankSwapOrder[swapIndex & 3];
            }

            ulong totalOffset = elemOffset + (macroTileOffset >> 3);
            return ((ulong)bank << 9) | ((ulong)pipe << 8) |
                   (totalOffset & 255) | ((totalOffset & ~255UL) << 3);
        }

        private static uint PixelIndexWithinMicroTile(int x, int y, uint bpp, uint tileMode)
        {
            uint ux = (uint)x, uy = (uint)y;
            uint b0 = 0, b1 = 0, b2 = 0, b3 = 0, b4 = 0, b5 = 0;
            switch (bpp)
            {
                case 8:
                    b0 = ux & 1; b1 = (ux & 2) >> 1; b2 = (ux & 4) >> 2;
                    b3 = (uy & 2) >> 1; b4 = uy & 1; b5 = (uy & 4) >> 2;
                    break;
                case 16:
                    b0 = ux & 1; b1 = (ux & 2) >> 1; b2 = (ux & 4) >> 2;
                    b3 = uy & 1; b4 = (uy & 2) >> 1; b5 = (uy & 4) >> 2;
                    break;
                case 32:
                case 96:
                    b0 = ux & 1; b1 = (ux & 2) >> 1; b2 = uy & 1;
                    b3 = (ux & 4) >> 2; b4 = (uy & 2) >> 1; b5 = (uy & 4) >> 2;
                    break;
                case 64:
                    b0 = ux & 1; b1 = uy & 1; b2 = (ux & 2) >> 1;
                    b3 = (ux & 4) >> 2; b4 = (uy & 2) >> 1; b5 = (uy & 4) >> 2;
                    break;
                case 128:
                    b0 = uy & 1; b1 = ux & 1; b2 = (ux & 2) >> 1;
                    b3 = (ux & 4) >> 2; b4 = (uy & 2) >> 1; b5 = (uy & 4) >> 2;
                    break;
                default:
                    b0 = ux & 1; b1 = (ux & 2) >> 1; b2 = uy & 1;
                    b3 = (ux & 4) >> 2; b4 = (uy & 2) >> 1; b5 = (uy & 4) >> 2;
                    break;
            }
            // z = 0 (1 fatia): os bits de espessura são 0.
            return 32 * b5 | 16 * b4 | 8 * b3 | 4 * b2 | b0 | 2 * b1;
        }

        private static uint PipeFromCoord(int x, int y)
        {
            return (uint)(((y >> 3) ^ (x >> 3)) & 1);
        }

        private static uint BankFromCoord(int x, int y)
        {
            return (uint)(((y >> 5) ^ (x >> 3)) & 1 |
                          2 * (((y >> 4) ^ (x >> 4)) & 1));
        }

        private static uint RotationFromTileMode(uint tileMode)
        {
            switch (tileMode)
            {
                case 4: case 5: case 6: case 7:
                case 8: case 9: case 10: case 11:
                    return 2;
                case 12: case 13: case 14: case 15:
                    return 1;
                default:
                    return 0;
            }
        }

        private static uint BankSwappedWidth(uint tileMode, uint bpp, uint numSamples, uint pitch)
        {
            if (!IsBankSwapped(tileMode)) return 0;
            uint bytesPerSample = 8 * bpp;
            uint samplesPerTile, slicesPerTile;
            if (bytesPerSample != 0)
            {
                samplesPerTile = 2048 / bytesPerSample;
                slicesPerTile = Math.Max(1, numSamples / samplesPerTile);
            }
            else slicesPerTile = 1;
            if (IsThickMacroTiled(tileMode)) numSamples = 4;
            uint bytesPerTileSlice = numSamples * bytesPerSample / slicesPerTile;
            uint factor = MacroTileAspectRatio(tileMode);
            uint swapTiles = Math.Max(1, 128 / bpp);
            uint swapWidth = swapTiles * 32;
            uint heightBytes = numSamples * factor * bpp * 2 / slicesPerTile;
            uint swapMax = 0x4000 / heightBytes;
            uint swapMin = 256 / bytesPerTileSlice;
            uint bankSwapWidth = Math.Min(swapMax, Math.Max(swapMin, swapWidth));
            while (bankSwapWidth >= 2 * pitch) bankSwapWidth >>= 1;
            return bankSwapWidth;
        }

        // ---- tabelas e utilitários do tile mode ----

        private static uint SurfaceThickness(uint tileMode)
        {
            switch (tileMode)
            {
                case 3: case 7: case 11: case 13: case 15:
                    return 4;
                case 16: case 17:
                    return 8;
                default:
                    return 1;
            }
        }

        private static bool IsThickMacroTiled(uint tileMode)
        {
            return tileMode == 7 || tileMode == 11 ||
                   tileMode == 13 || tileMode == 15;
        }

        private static bool IsBankSwapped(uint tileMode)
        {
            return tileMode == 8 || tileMode == 9 || tileMode == 10 ||
                   tileMode == 11 || tileMode == 14 || tileMode == 15;
        }

        private static uint MacroTileAspectRatio(uint tileMode)
        {
            switch (tileMode)
            {
                case 5: case 9:
                    return 2;
                case 6: case 10:
                    return 4;
                default:
                    return 1;
            }
        }

        private static uint ConvertToNonBankSwappedMode(uint tileMode)
        {
            switch (tileMode)
            {
                case 8: return 4;
                case 9: return 5;
                case 10: return 6;
                case 11: return 7;
                case 14: return 12;
                case 15: return 13;
                default: return tileMode;
            }
        }

        private static uint NextPow2(uint v)
        {
            uint r = 1;
            while (r < v) r *= 2;
            return r;
        }

        private static uint AlignUp(uint v, uint align)
        {
            if (align == 0) return v;
            return (v + align - 1) / align * align;
        }
    }
}
