using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.Remoting.Contexts;
using Business.CallAPI.Services;
using Common.Mail.Models;
using Common.Utility;

namespace Common.Mail
{
    public class MailService
    {
        public bool SendMail(MailConfiguracion mailConfiguracion)
        {
            bool enviado = true;
            const string apiKey = "9B8E8FC0B7E76AA35E4627EF7B263FF30A18E5294A9EE83B094A87BC138CDDDDC5C01E810F5786B052825B1B308B354C5C10AE3FE5C3E03286DD56B79389B9D0BBA114195222B5B7";
            MailRequest mailRequest = new MailRequest();

            try
            {
                //Va cifrada con CryptoHelper para que la key de SendGrid no quede en claro en el repo.
                string uiKey = CryptoHelper.DecryptStringToString(apiKey);

                Dictionary<string, string> headerParams = new Dictionary<string, string>();
                headerParams.Add("Authorization", "Bearer " + uiKey);
                //headerParams.Add("Content-Type", "application/json");

                if (string.IsNullOrEmpty(mailConfiguracion.EmisorMail))
                    throw new Exception("mail emisor no proporcionado");
                if (mailConfiguracion.ReceptorMail == null || !mailConfiguracion.ReceptorMail.Any())
                    throw new Exception("mail receptor no proporcionado");

                //from mail
                mailRequest.from = new MailGeneralClass
                {
                    email = mailConfiguracion.EmisorMail,
                    name = "Botiseller"
                };
                mailRequest.personalizations = new List<Personalization>();

                //to mail
                Personalization personalization = new Personalization
                {
                    to = new List<MailGeneralClass>()
                };

                foreach (var mail in mailConfiguracion.ReceptorMail)
                {
                    MailGeneralClass toMail = new MailGeneralClass
                    {
                        email = mail,
                        name = mail
                    };

                    personalization.to.Add(toMail);

                }



                if (mailConfiguracion.CCMail != null)
                {
                    personalization.cc = new List<MailGeneralClass>();

                    foreach (var mail in mailConfiguracion.CCMail)
                    {
                        MailGeneralClass toMail = new MailGeneralClass
                        {
                            email = mail,
                            name = mail
                        };

                        personalization.cc.Add(toMail);

                    }
                }


                personalization.subject = mailConfiguracion.Asunto;

                mailRequest.personalizations.Add(personalization);
                mailRequest.content = new List<Content>();

                Content contentMail = new Content
                {
                    type = "text/html",
                    value = mailConfiguracion.BodyHtml
                };

                mailRequest.content.Add(contentMail);

                MiddelwareBaseService.CalltoApiPost<MailResponse>("https://api.sendgrid.com/v3/mail/send", null, Common.Utility.Helper.SerializeObjectSimple(mailRequest), headerParams);
            }
            catch
            {
                enviado = false;
            }



            return enviado;
        }
    }
}
