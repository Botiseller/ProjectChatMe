using System;

namespace Business.Entities
{
    //Chat que un negocio embebe en su sitio con <chat-me key="{Id}">. El Id es la clave publica que va en el tag.
    public class Widget
    {
        public Guid Id { get; set; }
        public Shop Shop { get; set; }
        public WidgetConfiguracion Configuracion { get; set; }
        //Origenes que pueden embeberlo, separados por espacio. Van tal cual al frame-ancestors del CSP: "*" es cualquiera.
        public string Dominios { get; set; }
    }

    //Se guarda serializado en Widgets.Configuracion. Lo que falte lo completa WidgetBusinessService con los valores
    //de ChatMe, asi una opcion nueva no obliga a tocar los widgets que ya existen.
    public class WidgetConfiguracion
    {
        //Un solo color: burbuja, encabezado, boton de enviar y mensajes del usuario. El texto que va encima (blanco o
        //negro) se calcula, para que ningun negocio pueda dejar texto ilegible.
        public string Color { get; set; }
        //URL de la imagen (en S3) que va en el encabezado del chat abierto.
        public string Logo { get; set; }
        //URL de la imagen (en S3) de la burbuja con el chat cerrado. Sin icono va el globo de conversacion de ChatMe.
        public string Icono { get; set; }
        public string Titulo { get; set; }
        //Primer mensaje que ve el visitante, antes de escribir nada.
        public string Bienvenida { get; set; }
        //"derecha" o "izquierda": de que lado de la pantalla va la burbuja.
        public string Posicion { get; set; }
    }
}
