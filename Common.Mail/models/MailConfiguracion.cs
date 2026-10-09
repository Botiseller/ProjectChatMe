using System;
using System.Collections.Generic;

namespace Common.Mail.Models
{
    [Serializable]
    public class MailConfiguracion
    {
        public string Asunto { get; set; }
        public string EmisorMail { get; set; }
        public List<string> ReceptorMail { get; set; }
        public List<string> CCMail { get; set; }
        public string Body { get; set; }
        public string BodyHtml { get; set; }
        public List<Adjunto> adjuntos { get; set; }

    }

}
