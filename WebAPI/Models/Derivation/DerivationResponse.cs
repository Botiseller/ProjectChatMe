using System;
using System.Configuration;

namespace WebAPI.Models.Derivation
{
    //Un link de WhatsApp a ChatMe del negocio. Las fechas van en UTC.
    public class DerivationResponse
    {
        public Guid LinkId { get; set; }
        public string Link { get; set; }
        public DateTime DateCreated { get; set; }
        //null si el link nunca se abrio.
        public DateTime? DateOpened { get; set; }
        //null si el usuario todavia no tiene chat con el negocio.
        public DateTime? ChatDateInit { get; set; }
        public string Name { get; set; }
        public string Email { get; set; }
        public string Phone { get; set; }
        //Id del usuario en el proveedor del negocio, el mismo que llega en el webhook.
        public string ExternalUserId { get; set; }

        public static DerivationResponse convert(Business.Entities.Derivation derivation)
        {
            return new DerivationResponse()
            {
                LinkId = derivation.Id,
                //Mismo armado que DerivationController.Create.
                Link = ConfigurationManager.AppSettings["UrlChatMe"] + "/go/" + derivation.Id,
                DateCreated = derivation.DateCreated,
                DateOpened = derivation.DateOpened,
                ChatDateInit = derivation.Chat?.DateInit,
                Name = derivation.User.Nombre,
                Email = derivation.User.Mail,
                Phone = derivation.User.Telefono,
                ExternalUserId = derivation.ExternalUserId
            };
        }
    }
}
