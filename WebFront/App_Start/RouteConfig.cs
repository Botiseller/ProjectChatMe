using System.Web.Mvc;
using System.Web.Routing;

namespace WebFront
{
    public class RouteConfig
    {
        public static void RegisterRoutes(RouteCollection routes)
        {
            routes.IgnoreRoute("{resource}.axd/{*pathInfo}");

            //El id es el de la derivacion (ver AuthenticationController.Open). Opcional mientras sigan llegando links con ?t=.
            routes.MapRoute(name: "go", url: "go/{id}",
                defaults: new { controller = "Authentication", action = "Go", id = UrlParameter.Optional }
            );

            routes.MapRoute(name: "open", url: "open/{id}",
                defaults: new { controller = "Authentication", action = "Open", id = UrlParameter.Optional }
            );

            //La raiz es el dominio que se comparte: con sesion muestra los chats y sin sesion el <deny users="?" />
            //del Web.config la manda al login, igual que /chats.
            routes.MapRoute(name: "root", url: "",
                defaults: new { controller = "chats", action = "chats" }
            );

            routes.MapRoute(name: "chats", url: "chats",
                defaults: new { controller = "chats", action = "chats" }
            );

            routes.MapRoute(name: "news", url: "news",
                defaults: new { controller = "News", action = "News" }
            );

            routes.MapRoute(name: "feed", url: "feed",
                defaults: new { controller = "Feed", action = "Feed" }
            );

            routes.MapRoute(name: "NotLoggin", url: "NotLoggin",
                defaults: new { controller = "Authentication", action = "NotLoggin" }
            );

            routes.MapRoute(name: "login", url: "login",
                defaults: new { controller = "Authentication", action = "Authentication" }
            );

            routes.MapRoute(name: "ChatGetLote", url: "Chats/GetLote",
                defaults: new { controller = "Chats", action = "GetLote" }
            );

            routes.MapRoute(name: "ChatGetMessages", url: "Chats/GetMessages",
                defaults: new { controller = "Chats", action = "GetMessages" }
            );

            routes.MapRoute(name: "ChatSendMessage", url: "Chats/SendMessage",
                defaults: new { controller = "Chats", action = "SendMessage" }
            );

            routes.MapRoute(name: "ChatMarkAsRead", url: "Chats/MarkAsRead",
                defaults: new { controller = "Chats", action = "MarkAsRead" }
            );

            //Antes que widget/{key}: si no, "Open" se tomaria como la clave de un widget.
            routes.MapRoute(name: "WidgetOpen", url: "Widget/Open",
                defaults: new { controller = "Widget", action = "Open" }
            );

            //El chat que el negocio embebe en su sitio (ver widget/core.js). /widget/core.js no pasa por aca: es un
            //archivo que existe, y esos IIS los sirve antes del ruteo.
            routes.MapRoute(name: "widget", url: "widget/{key}",
                defaults: new { controller = "Widget", action = "Widget" }
            );

            //A donde manda el widget cuando el navegador no le deja usar la cookie dentro del iframe. Sin sesion, el
            //<deny users="?" /> del Web.config lleva al login con ReturnUrl y el login vuelve aca.
            routes.MapRoute(name: "chatNegocio", url: "chat/{key}",
                defaults: new { controller = "Widget", action = "Chat" }
            );

            //Ultima siempre: matchea cualquier cosa, asi que si se pone antes se come a todas las rutas
            //explicitas de arriba (/go terminaba resolviendo GoController.chats).
            routes.MapRoute(
                name: "Default",
                url: "{controller}/{action}/{id}",
                defaults: new { action = "chats", id = UrlParameter.Optional }
            );



        }

        


    }
}
