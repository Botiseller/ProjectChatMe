using System;
using System.Web.Mvc;
using System.Web.Security;

namespace WebFront.Controllers
{
    public class WidgetController : BaseController
    {
        //La pantalla que va dentro del iframe que pone widget/core.js en el sitio del negocio. Se muestra con o sin
        //sesion: sin sesion el visitante ve el chat igual, y el login se lo pide la pantalla cuando quiere escribir.
        [HttpGet]
        [AllowAnonymous]
        public ActionResult Widget(string key)
        {
            Guid id;
            var widget = Guid.TryParse(key, out id) ? middlewareChatMeService.widget.Get(id) : null;
            if (widget == null)
                return HttpNotFound();

            //Solo los sitios del negocio pueden embeberlo: si alguien copia el tag en otro sitio, el navegador no
            //muestra el iframe. 'self' es para cuando la misma pantalla se abre suelta, en una pestaña de ChatMe.
            Response.Headers["Content-Security-Policy"] = "frame-ancestors 'self' " + widget.Dominios;

            return View(widget);
        }

        //El chat del usuario con el negocio del widget. Lo pide la pantalla del widget cuando ya sabe quien es el
        //usuario (entro logueado o se acaba de loguear ahi). Devuelve tambien el clientCode, que es con lo que se
        //conecta el websocket: si se logueo recien, la pagina no lo tenia al cargar.
        [HttpPost]
        [AllowAnonymous]
        public JsonResult Open(string key)
        {
            var chat = middlewareChatMeService.widget.Open(Guid.Parse(key));
            var identity = User.Identity as FormsIdentity;

            return Json(new { chat, clientCode = identity == null ? string.Empty : identity.Ticket.UserData });
        }

        //A donde manda el widget cuando el navegador no le deja usar la sesion dentro del iframe (Safari, Firefox,
        //incognito): se abre en una pestaña de ChatMe, donde la cookie es la de siempre. Sin sesion ni siquiera llega
        //aca: el <deny users="?" /> lo manda al login, que vuelve con el ReturnUrl.
        [HttpGet]
        public ActionResult Chat(string key)
        {
            var chat = middlewareChatMeService.widget.Open(Guid.Parse(key));

            //Mismo link que arma AuthenticationController.Go: la ruta #chat/:id de Sammy abre esa conversacion.
            return Redirect("/chats#chat/" + Uri.EscapeDataString(Common.Utility.Helper.Base64Encode(chat.Id.ToString())));
        }
    }
}
