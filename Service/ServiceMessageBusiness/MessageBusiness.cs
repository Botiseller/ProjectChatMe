using System;
using System.Collections.Generic;
using System.Configuration;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading;
using Business.Entities;
using Business.Service;
using Common.Mail;
using Common.Mail.Models;

namespace ServiceMessageBusiness
{
    //Toda la logica del servicio de mensajes vive aca. El servicio de windows (ServiceMessage) y la consola de prueba
    //(ServiceMessageManual) solo llaman a Execute: asi lo que se prueba a mano es exactamente lo que corre instalado.
    public class MessageBusiness
    {
        //Cada cuanto corre la vuelta, y a la vez el margen para que el usuario lea por su cuenta antes de avisarle. Son el
        //mismo numero a proposito: cada vuelta mira los mensajes de entre 30 y 60 minutos atras, la ventana avanza lo
        //mismo que duerme el hilo, y asi cada mensaje cae en una sola vuelta y no se avisa dos veces por el mismo.
        private const int Minutes = 30;

        //Tiene que ser de un dominio autenticado en SendGrid; con otro remitente SendGrid lo acepta pero no llega.
        private const string MailFrom = "notifications@chatme.biz";

        public void Execute()
        {
            while (true)
            {
                //Un error en una vuelta (la base no responde, por ejemplo) no puede matar el hilo: el servicio seguiria
                //instalado y "corriendo", pero sin avisar nunca mas.
                try
                {
                    var now = DateTime.UtcNow;
                    var unread = new ChatBusinessService().GetUnreadMessages(now.AddMinutes(-Minutes * 2), now.AddMinutes(-Minutes));

                    //Las plantillas van embebidas en la dll y no como archivos sueltos: el servicio de windows corre con
                    //System32 como carpeta actual, y un path relativo no las encontraria.
                    string template;
                    using (var stream = typeof(MessageBusiness).Assembly.GetManifestResourceStream("ServiceMessageBusiness.Templates.UnreadMessages.html"))
                    using (var reader = new StreamReader(stream))
                        template = reader.ReadToEnd();

                    string shopTemplate;
                    using (var stream = typeof(MessageBusiness).Assembly.GetManifestResourceStream("ServiceMessageBusiness.Templates.UnreadMessagesShop.html"))
                    using (var reader = new StreamReader(stream))
                        shopTemplate = reader.ReadToEnd();

                    //Un mail por usuario con todos los negocios que le escribieron, y no uno por chat: con varios negocios
                    //le llegarian varios mails juntos diciendo lo mismo.
                    foreach (var chats in unread.GroupBy(x => x.User.UsuarioId))
                    {
                        var user = chats.First().User;

                        //Sin mail no hay a donde avisar. Se lo pide el modal de chats.cshtml la proxima vez que entre.
                        if (string.IsNullOrWhiteSpace(user.Mail))
                            continue;

                        //Un try por mail: si falla uno, los demas usuarios igual reciben su aviso.
                        try
                        {
                            SendMail(chats.OrderByDescending(x => x.Count).ToList(), template, shopTemplate);
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine("Usuario " + user.UsuarioId + ": " + ex.Message);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine(ex.Message);
                }

                Thread.Sleep(TimeSpan.FromMinutes(Minutes));
            }
        }

        //Le avisa al usuario por mail cuantos mensajes sin leer tiene, con una fila por negocio que abre ese chat.
        //chats son todos del mismo usuario.
        private void SendMail(List<UnreadMessagesDto> chats, string template, string shopTemplate)
        {
            var user = chats[0].User;
            var total = chats.Sum(x => x.Count);
            var url = ConfigurationManager.AppSettings["WebFrontUrl"];

            //Mismo link que arma AuthenticationController.Go al entrar desde el chatbot: el chatId en base64 y url-encode,
            //que la ruta #chat/:id de Sammy (Scripts/Sammy/Main.Sammy.js) decodifica para abrir ese chat directo.
            var links = chats.Select(x => url + "/chats#chat/" + Uri.EscapeDataString(Common.Utility.Helper.Base64Encode(x.ChatId.ToString()))).ToList();

            //Los nombres los cargan los usuarios y los negocios, asi que van encodeados: un "<" o un "&" romperia el html.
            var negocios = string.Empty;
            for (var i = 0; i < chats.Count; i++)
                negocios += shopTemplate
                    .Replace("[Inicial]", WebUtility.HtmlEncode(chats[i].Shop.Nombre.Trim().Substring(0, 1).ToUpper()))
                    .Replace("[Negocio]", WebUtility.HtmlEncode(chats[i].Shop.Nombre))
                    .Replace("[TextoCantidad]", chats[i].Count == 1 ? "1 mensaje sin leer" : chats[i].Count + " mensajes sin leer")
                    .Replace("[Link]", links[i]);

            //Con un solo negocio el mail nombra al negocio y el boton abre ese chat; con varios, dice cuantos son y el boton
            //lleva a la lista de chats, donde estan todos.
            var unSolo = chats.Count == 1;
            var cantidad = total == 1 ? "1 mensaje sin leer" : total + " mensajes sin leer";
            var quien = unSolo ? chats[0].Shop.Nombre : chats.Count + " negocios";
            var asunto = "Tenés " + cantidad + " de " + quien;

            var html = template
                .Replace("[Asunto]", WebUtility.HtmlEncode(asunto))
                .Replace("[IntroTexto]", WebUtility.HtmlEncode(quien) + (unSolo ? " te escribió" : " te escribieron"))
                .Replace("[Intro]", "<b style=\"color:#161122;\">" + WebUtility.HtmlEncode(quien) + "</b>" + (unSolo ? " te escribió" : " te escribieron"))
                .Replace("[Saludo]", "Hola " + WebUtility.HtmlEncode(user.Nombre))
                .Replace("[TextoCantidad]", cantidad)
                .Replace("[Cantidad]", total.ToString())
                .Replace("[Negocios]", negocios)
                .Replace("[Link]", unSolo ? links[0] : url + "/chats");

            new MailService().SendMail(new MailConfiguracion()
            {
                EmisorMail = MailFrom,
                ReceptorMail = new List<string>() { user.Mail },
                Asunto = asunto,
                BodyHtml = html
            });
        }
    }
}
