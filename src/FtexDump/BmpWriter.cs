using System;
using System.IO;

namespace FtexDump
{
    /// <summary>Escreve um BMP 32 bits (BGRA) — formato trivial, sem System.Drawing.</summary>
    public static class BmpWriter
    {
        public static void Write(string path, byte[] bgra, int width, int height)
        {
            // BMP 32bpp é guardado de baixo para cima; nosso BGRA já está na
            // ordem B,G,R,A por pixel, então basta inverter as linhas.
            int rowBytes = width * 4;
            int pixelBytes = rowBytes * height;
            int fileSize = 54 + pixelBytes;
            using (var fs = new FileStream(path, FileMode.Create))
            using (var w = new BinaryWriter(fs))
            {
                w.Write((byte)'B'); w.Write((byte)'M');
                w.Write(fileSize);
                w.Write((short)0); w.Write((short)0);
                w.Write(54);
                w.Write(40); // tamanho do cabeçalho BITMAPINFOHEADER
                w.Write(width);
                w.Write(-height); // altura negativa = linhas de cima para baixo
                w.Write((short)1);
                w.Write((short)32);
                w.Write(0); // sem compressão
                w.Write(pixelBytes);
                w.Write(2835); w.Write(2835); // ~72 dpi
                w.Write(0); w.Write(0);
                w.Write(bgra);
            }
        }
    }
}
