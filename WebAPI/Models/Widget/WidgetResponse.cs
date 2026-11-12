using System;
using Business.Entities;

namespace WebAPI.Models.Widget
{
    public class WidgetResponse
    {
        //La clave que va en <chat-me key="...">.
        public Guid WidgetId { get; set; }
        public string Color { get; set; }
        public string Logo { get; set; }
        public string Icon { get; set; }
        public string Title { get; set; }
        public string Welcome { get; set; }
        public string Position { get; set; }
        public string Domains { get; set; }

        public static WidgetResponse convert(Business.Entities.Widget widget)
        {
            var c = widget.Configuracion ?? new WidgetConfiguracion();

            return new WidgetResponse()
            {
                WidgetId = widget.Id,
                Color = c.Color,
                Logo = c.Logo,
                Icon = c.Icono,
                Title = c.Titulo,
                Welcome = c.Bienvenida,
                Position = c.Posicion,
                Domains = widget.Dominios
            };
        }
    }
}
