using System;
using System.Collections.Generic;

namespace Common.Mail.Models
{
    [Serializable]
    
    public class Error
    {
        public string message { get; set; }
        public object field { get; set; }
        public object help { get; set; }
    }

    public class MailResponse
    {
        public List<Error> errors { get; set; }
    }

}
