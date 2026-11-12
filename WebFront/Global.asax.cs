using Business.Entities.Security;
using Common.Services.Interceptor;
using Common.Utility;
using System;
using System.Linq;
using System.Threading;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;
using System.Web.Routing;
using System.Web.Security;
using WebFront.Controllers;

namespace WebFront
{
    public class MvcApplication : HttpApplication
    {
     
        protected void Application_Start()
        {
            AreaRegistration.RegisterAllAreas();
            FilterConfig.RegisterGlobalFilters(GlobalFilters.Filters);
            RouteConfig.RegisterRoutes(RouteTable.Routes);
            BundleConfig.RegisterBundles(BundleTable.Bundles);
        }

        protected void Session_Start(object sender, EventArgs e)
        {
            Session.Timeout = 525600;
        }

        protected void Application_BeginRequest(object sender, EventArgs e)
        {
            var page = Request.Path;

            //Con la cookie en SameSite=None (ver Application_EndRequest) el navegador la manda tambien en un POST que
            //arme otro sitio, y ese POST mandaria mensajes en nombre del usuario. Sec-Fetch-Site lo pone el navegador
            //y la pagina no lo puede falsificar: el widget y la app postean desde este mismo origen (same-origin), asi
            //que solo se corta lo que viene de afuera. Un navegador viejo que no lo manda pasa como antes.
            if (Request.HttpMethod == "POST" && Request.Headers["Sec-Fetch-Site"] == "cross-site")
            {
                Response.StatusCode = 403;
                CompleteRequest();
            }
        }

        //La cookie de login la escriben CreateState (AuthenticationController) y tambien el FormsAuthenticationModule
        //cuando renueva el ticket, asi que se ajusta aca, a la salida, para cubrir las dos. SameSite=None para que viaje
        //dentro del iframe del widget; y None sin Secure el navegador la descarta. En http://localhost Chrome y Firefox
        //aceptan Secure igual, asi que en desarrollo sigue andando.
        protected void Application_EndRequest(object sender, EventArgs e)
        {
            if (!Response.Cookies.AllKeys.Contains(FormsAuthentication.FormsCookieName))
                return;

            var cookie = Response.Cookies[FormsAuthentication.FormsCookieName];
            cookie.SameSite = SameSiteMode.None;
            cookie.Secure = true;
        }

        protected void Application_AuthenticateRequest(object sender, EventArgs e)
        {
            var application = (HttpApplication)sender;
            var context = application.Context;

            if (Request.IsAuthenticated)
            {
                var cookie = context.Request.Cookies[FormsAuthentication.FormsCookieName];

                if (cookie == null) return;

                var authTicket = FormsAuthentication.Decrypt(cookie.Value);

                var familyUser =Common.Utility.Helper.DecodeBase64String(authTicket.UserData);
                var o = Helper.DeserializeObject<Session>(familyUser);
                //build a custom identity and custom principal object based on this username
                CustomIdentity identity = new CustomIdentity
                {
                    Name = "Name",
                    session = o
                };

                GenericPrincipal principal = new GenericPrincipal(identity, null);

                //set the principal to the current context
                //HttpContext.Current.User = principal;
                Thread.CurrentPrincipal = principal;
            }
        }


        protected void Application_Error(object sender, EventArgs e)
        {
            log4net.ILog log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);

            var httpContext = ((MvcApplication)sender).Context;
            var currentRouteData = RouteTable.Routes.GetRouteData(new HttpContextWrapper(httpContext));
            var currentController = " ";
            var currentAction = " ";

            if (currentRouteData != null)
            {
                if (currentRouteData.Values["controller"] != null && !string.IsNullOrEmpty(currentRouteData.Values["controller"].ToString()))
                {
                    currentController = currentRouteData.Values["controller"].ToString();
                }

                if (currentRouteData.Values["action"] != null && !string.IsNullOrEmpty(currentRouteData.Values["action"].ToString()))
                {
                    currentAction = currentRouteData.Values["action"].ToString();
                }
            }

            var ex = Server.GetLastError();
            ErrorController errorController = new ErrorController();
            RouteData routeData = new RouteData();
            var action = "Error";

            if (ex is HttpException)
            {
                var httpEx = ex as HttpException;

                switch (httpEx.GetHttpCode())
                {
                    case 404:
                        action = "NotFound";
                        break;

                    case 401:
                        action = "NotAutorized";
                        break;

                    default:
                        action = "Error";
                        break;
                }
            }

            //logueo del error
            log.Error(action + ": " + ex.Message);

            httpContext.ClearError();
            httpContext.Response.Clear();

            var exception = ex as HttpException;

            httpContext.Response.StatusCode = exception != null ? exception.GetHttpCode() : 500;
            httpContext.Response.TrySkipIisCustomErrors = true;

            routeData.Values["controller"] = "Error";
            routeData.Values["action"] = action;

            errorController.ViewData.Model = new HandleErrorInfo(ex, currentController, currentAction);
            ((IController)errorController).Execute(new RequestContext(new HttpContextWrapper(httpContext), routeData));
        }

        protected void Session_End(object sender, EventArgs e)
        {
        }

        protected void Application_End(object sender, EventArgs e)
        {
        }
    }
}
