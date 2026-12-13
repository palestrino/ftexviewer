using System;

namespace FtexViewer.Core
{
    /// <summary>Erro ao ler ou decodificar um arquivo de textura.</summary>
    public sealed class FtexException : Exception
    {
        public FtexException(string message) : base(message) { }
        public FtexException(string message, Exception inner) : base(message, inner) { }
    }
}
