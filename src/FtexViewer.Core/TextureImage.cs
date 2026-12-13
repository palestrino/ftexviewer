using System;
using System.Collections.Generic;
using System.IO;

namespace FtexViewer.Core
{
    /// <summary>Um nível de mipmap já decodificado para BGRA 32bpp.</summary>
    public sealed class MipLevel
    {
        public int Index;
        public int Width;
        public int Height;
        /// <summary>Pixels decodificados, BGRA, 4 bytes por pixel, linha por linha.</summary>
        public byte[] Bgra;
        /// <summary>Bytes originais codificados deste mip (blocos BC / pixels crus).</summary>
        public byte[] Encoded;
        public string Label
        {
            get { return L.T("mip.label", Index, Width, Height); }
        }
    }

    /// <summary>Uma textura carregada, pronta para exibir ou exportar.</summary>
    public sealed class TextureImage
    {
        public string FilePath;
        public string FileName
        {
            get { return Path.GetFileName(FilePath); }
        }
        /// <summary>Ex.: "Fox Engine (.ftex)", "FTEX IW2 (.ftc/.ftu)", "DDS".</summary>
        public string SourceKind;
        /// <summary>Ex.: "DXT5 (BC3)", "BGRA 8 bits", "DXT1 (BC1)".</summary>
        public string PixelFormatName;
        public int Width;
        public int Height;
        public int Depth = 1;
        public List<MipLevel> Mips = new List<MipLevel>();
        public int MipMapCount
        {
            get { return Mips.Count; }
        }
        /// <summary>Bytes DDS reconstruídos (cabeçalho + mips), para "Exportar DDS".</summary>
        public byte[] DdsBytes;
        /// <summary>Texto com detalhes (tipo, flags, arquivos .ftexs, tabela de mips...).</summary>
        public string Details = "";
        public List<string> Warnings = new List<string>();

        public MipLevel Mip0
        {
            get { return Mips.Count > 0 ? Mips[0] : null; }
        }
    }

    /// <summary>Formato de pixel que o decodificador sabe transformar em BGRA.</summary>
    public enum PixelFormatKind
    {
        Bgra32,     // A8R8G8B8 — 4 bytes/px, ordem na memória B,G,R,A
        Rgb24,      // R8G8B8 — 3 bytes/px
        Luminance8, // 1 byte/px, cinza
        R5G6B5,
        A1R5G5B5,
        A4R4G4B4,
        R8G8,       // 2 bytes/px (DXGI R8G8_UNORM)
        Rgba32,     // DXGI R8G8B8A8_UNORM — ordem na memória R,G,B,A
        Bc1,        // DXT1
        Bc2,        // DXT3
        Bc3,        // DXT5
        Bc4,        // 1 canal (DXT5-alfa)
        Bc5,        // 2 canais (normal map)
        Bc7         // BPTC (Fox Engine tipo 11, DDS DX10, GX2 0x37)
    }
}
