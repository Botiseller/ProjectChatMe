using System;

namespace Common.Mail.Models
{
    [Serializable]
    public class Adjunto
    {
        public byte[] Archivo { get; set; }
        public string ArchivoNombre { get; set; }
        public string Tipo { get; set; }
        
    }
}
