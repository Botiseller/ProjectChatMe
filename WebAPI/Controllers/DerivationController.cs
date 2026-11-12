using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Web.Http;
using Business.Dto.Dtos.Authentication;
using WebAPI.Models.Derivation;
using WebApiMessage.Models.Response;

namespace WebAPI.Controllers
{
    //Links de WhatsApp a ChatMe. Recibe el mismo objeto que hoy viaja entero en /go?t=, lo guarda y devuelve el link
    //corto que lo abre.
    public class DerivationController : BaseController
    {
        [HttpPost]
        public GenericResponse<string> Create([FromBody] AuthenticationDto derivation, [FromUri] string authentication)
        {
            var r = new GenericResponse<string>();
            createThred();
            try {
                var auth = DecryptAuthentication(authentication);

                //Un negocio solo puede crear links a su propio chat.
                if (derivation.businessId != auth.shopId)
                    throw new Exception("The businessId does not match the access token.");

                var id = middlewareChatme.derivation.Create(derivation);

                r.Code = 200;
                r.Result = ConfigurationManager.AppSettings["UrlChatMe"] + "/go/" + id;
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

        //GET v1/Derivation?from=2026-10-01&to=2026-10-22: los links del negocio creados en esas fechas, el hasta incluido.
        [HttpGet]
        public GenericResponse<List<DerivationResponse>> Get([FromUri] DateTime from, [FromUri] DateTime to, [FromUri] string authentication)
        {
            var r = new GenericResponse<List<DerivationResponse>>();
            createThred();
            try {
                var auth = DecryptAuthentication(authentication);

                r.Code = 200;
                r.Result = middlewareChatme.derivation.GetByShop(auth.shopId, from, to).Select(DerivationResponse.convert).ToList();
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

    }
}
