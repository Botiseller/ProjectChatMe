using System;
using System.Collections.Generic;
using System.Linq;
using System.Web.Http;
using WebAPI.Models.Widget;
using WebApiMessage.Models.Response;

namespace WebAPI.Controllers
{
    //Configuracion del chat que el negocio embebe en su sitio. El negocio es siempre el del access_token.
    public class WidgetController : BaseController
    {
        [HttpGet]
        public GenericResponse<List<WidgetResponse>> Get([FromUri] string authentication)
        {
            var r = new GenericResponse<List<WidgetResponse>>();
            createThred();
            try {
                var auth = DecryptAuthentication(authentication);

                r.Code = 200;
                r.Result = middlewareChatme.widget.GetByShop(auth.shopId).Select(WidgetResponse.convert).ToList();
            } catch (Exception ex) {
                r.Code = 500;
                r.Result = null;
                r.Errors = new List<ErrorMessage>() {
                    new ErrorMessage() {
                        Message = ex.Message
                    }
                };
            }

            return r;
        }

        //Nuevo o existente, por el mismo camino: ver WidgetRequest.
        [HttpPost]
        public GenericResponse<WidgetResponse> Save([FromBody] WidgetRequest widget, [FromUri] string authentication)
        {
            var r = new GenericResponse<WidgetResponse>();
            createThred();
            try {
                var auth = DecryptAuthentication(authentication);

                r.Code = 200;
                r.Result = WidgetResponse.convert(middlewareChatme.widget.Save(widget.parse(auth.shopId)));
            } catch (Exception ex) {
                r.Code = 500;
                r.Result = null;
                r.Errors = new List<ErrorMessage>() {
                    new ErrorMessage() {
                        Message = ex.Message
                    }
                };
            }

            return r;
        }

        //DELETE v1/Widget/{widgetId}: el id va en la ruta y no en el cuerpo, porque un DELETE con cuerpo muchos
        //clientes HTTP no lo mandan.
        [HttpDelete]
        public GenericResponse<bool> Delete(Guid id, [FromUri] string authentication)
        {
            var r = new GenericResponse<bool>();
            createThred();
            try {
                var auth = DecryptAuthentication(authentication);

                middlewareChatme.widget.Delete(new Business.Entities.Widget()
                {
                    Id = id,
                    Shop = new Business.Entities.Shop() { Id = auth.shopId }
                });

                r.Code = 200;
                r.Result = true;
            } catch (Exception ex) {
                r.Code = 500;
                r.Result = false;
                r.Errors = new List<ErrorMessage>() {
                    new ErrorMessage() {
                        Message = ex.Message
                    }
                };
            }

            return r;
        }

    }
}
