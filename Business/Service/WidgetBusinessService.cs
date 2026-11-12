using System;
using System.Collections.Generic;
using Business.Contracts.Service;
using Business.Entities;
using Business.Entities.Security;
using ChatbotDesarrollo.Core.Facade;

namespace Business.Service
{
    public class WidgetBusinessService : IWidgetBusinessService
    {
        //El widget listo para mostrar: lo que el negocio no configuro sale con los valores de ChatMe. Se completa aca y
        //no en la pantalla para que el widget, el link de "abrir en ChatMe" y lo que venga despues muestren lo mismo.
        //null si la clave no existe.
        public Widget Get(Guid id)
        {
            var widget = ChatbotDesarrolloServicesFacade.WidgetServices.get(id);
            if (widget == null)
                return null;

            var configuracion = widget.Configuracion ?? new WidgetConfiguracion();

            if (string.IsNullOrWhiteSpace(configuracion.Color))
                configuracion.Color = "#6D3AF2";
            if (string.IsNullOrWhiteSpace(configuracion.Titulo))
                configuracion.Titulo = widget.Shop.Nombre;
            if (string.IsNullOrWhiteSpace(configuracion.Bienvenida))
                configuracion.Bienvenida = "¡Hola! ¿En qué te podemos ayudar?";
            //Cualquier cosa que no sea "izquierda" va a la derecha, que es donde se espera un chat.
            if (configuracion.Posicion != "izquierda")
                configuracion.Posicion = "derecha";

            widget.Configuracion = configuracion;
            return widget;
        }

        //El chat del usuario de la sesion con el negocio del widget: el que ya tenia, o uno nuevo y vacio. Lo llama el
        //widget apenas sabe quien es el usuario, haya entrado ya logueado o recien se haya logueado ahi.
        public Chat Open(Guid id)
        {
            var widget = Get(id);
            if (widget == null)
                throw new ArgumentException("El chat no existe.");

            return new ChatBusinessService().create(new Chat()
            {
                DateInit = DateTime.UtcNow,
                Shop = widget.Shop,
                User = new User() { UsuarioId = Common.Utility.Helper.GetUserBySession() },
                Messages = new List<Message>()
            });
        }

        //Lo que el negocio configuro, sin los valores de ChatMe: es lo que se edita, no lo que se muestra.
        public List<Widget> GetByShop(int shopId)
        {
            return ChatbotDesarrolloServicesFacade.WidgetServices.getByShop(shopId);
        }

        //widget.Shop lo pone la API publica con el negocio del access_token, nunca el que manda el cliente.
        public Widget Save(Widget widget)
        {
            return ChatbotDesarrolloServicesFacade.WidgetServices.save(widget);
        }

        //Igual que Save: widget.Shop es el negocio del access_token.
        public void Delete(Widget widget)
        {
            ChatbotDesarrolloServicesFacade.WidgetServices.delete(widget);
        }
    }
}
