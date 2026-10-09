using System;
using System.Collections.Generic;

namespace Common.Mail.Models
{
    [Serializable]
    public class Content
    {
        public string type { get; set; }
        public string value { get; set; }
    }
    [Serializable]
    public class MailGeneralClass
    {
        public string email { get; set; }
        public string name { get; set; }
    }

    
    [Serializable]
    public class Personalization
    {
        public IList<MailGeneralClass> to { get; set; }
        public IList<MailGeneralClass> cc { get; set; }
        public string subject { get; set; }
    }



    public class MailRequest
    {
        public IList<Personalization> personalizations { get; set; }
        public IList<Content> content { get; set; }
        public MailGeneralClass from { get; set; }
        public MailGeneralClass reply_to { get; set; }
    }




}
