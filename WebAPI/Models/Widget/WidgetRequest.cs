using System;
using Business.Entities;

namespace WebAPI.Models.Widget
{
    //Sin WidgetId es un widget nuevo; con uno que ya existe, se actualiza (lo decide WidgetManager.save).
    public class WidgetRequest
    {
        public Guid? WidgetId { get; set; }
        public string Color { get; set; }
        public string Logo { get; set; }
        //Imagen de la burbuja con el chat cerrado. Vacio: el globo de conversacion de ChatMe.
        public string Icon { get; set; }
        public string Title { get; set; }
        public string Welcome { get; set; }
        //"derecha" o "izquierda".
        public string Position { get; set; }
        //Sitios que pueden embeberlo, separados por espacio (ej. "https://www.minegocio.com"). "*" es cualquiera.
        public string Domains { get; set; }

        //El negocio sale del access_token y no del cuerpo: asi un negocio solo puede tocar sus widgets.
        public Business.Entities.Widget parse(int shopId)
        {
            return new Business.Entities.Widget()
            {
                Id = WidgetId ?? Guid.Empty,
                Shop = new Business.Entities.Shop() { Id = shopId },
                Dominios = Domains,
                Configuracion = new WidgetConfiguracion()
                {
                    Color = Color,
                    Logo = Logo,
                    Icono = Icon,
                    Titulo = Title,
                    Bienvenida = Welcome,
                    Posicion = Position
                }
            };
        }
    }
}
