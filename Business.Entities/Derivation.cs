using System;
using Business.Entities.Security;

namespace Business.Entities
{
    //Un link de WhatsApp a ChatMe (/go/{Id}). Guarda lo que antes viajaba entero en el link, para que la URL quede corta
    //y para saber que conversaciones se abrieron desde WhatsApp y cuando.
    public class Derivation
    {
        public Guid Id { get; set; }
        public DateTime DateCreated { get; set; }
        //null hasta la primera vez que alguien abre el link.
        public DateTime? DateOpened { get; set; }
        public User User { get; set; }
        //El negocio al que lleva el link: para que cada empresa pueda ver sus links y cuales se abrieron.
        public Shop Shop { get; set; }
        //Id del usuario en el proveedor del negocio (UsuarioProveedor). Solo lo carga el listado.
        public string ExternalUserId { get; set; }
        //El chat del usuario con el negocio, null si todavia no existe (el link nunca se abrio). Solo lo carga el listado.
        public Chat Chat { get; set; }
        //El AuthenticationDto serializado, tal como llego. Va como texto porque Business.Entities no conoce Business.Dto:
        //lo serializa y lo lee el business.
        public string Content { get; set; }
    }
}
