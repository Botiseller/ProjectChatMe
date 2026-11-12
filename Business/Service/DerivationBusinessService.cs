using System;
using System.Collections.Generic;
using Business.Contracts.Service;
using Business.Dto.Dtos.Authentication;
using Business.Entities;
using ChatbotDesarrollo.Core.Facade;

namespace Business.Service
{
    public class DerivationBusinessService : IDerivationBusinessService
    {
        //Guarda lo que hoy llega entero en /go?t= y devuelve el id que va en el link. El usuario se resuelve ya, con el
        //mismo Loggin que usa /open (busca por proveedor y por telefono, y si no existe lo crea): asi la derivacion queda
        //asociada aunque nunca se abra, y al abrirla /open encuentra ese mismo usuario en vez de crear otro.
        //derivation.businessId ya viene controlado por la API publica contra el negocio del access_token.
        public Guid Create(AuthenticationDto derivation)
        {
            var user = new SecurityBusinessService().Loggin(derivation).Usuario;

            return ChatbotDesarrolloServicesFacade.DerivationServices.create(new Derivation()
            {
                Id = Guid.NewGuid(),
                DateCreated = DateTime.UtcNow,
                User = user,
                Shop = new Shop() { Id = derivation.businessId },
                Content = Common.Utility.Helper.SerializeObjectSimple(derivation)
            }).Id;
        }

        //La derivacion tal como se guardo, para que /open la lea en vez del t. La fecha de apertura es la de la primera
        //vez: el mismo link se puede abrir varias veces (WhatsApp y despues el navegador, o mas tarde) y no se pisa.
        public Derivation Open(Guid id)
        {
            var derivation = ChatbotDesarrolloServicesFacade.DerivationServices.get(id);
            if (derivation == null)
                throw new ArgumentException("El link no existe.");

            if (derivation.DateOpened == null)
            {
                derivation.DateOpened = DateTime.UtcNow;
                ChatbotDesarrolloServicesFacade.DerivationServices.open(derivation);
            }

            return derivation;
        }

        //shopId lo pone la API publica con el negocio del access_token. El hasta incluye el dia entero: quien pide hasta
        //el 22 espera ver los links del 22, y la fecha llega sin hora.
        public List<Derivation> GetByShop(int shopId, DateTime from, DateTime to)
        {
            return ChatbotDesarrolloServicesFacade.DerivationServices.getByShop(shopId, from.Date, to.Date.AddDays(1));
        }
    }
}
