using System;
using System.Web.Http;
using Business.Contracts.Service;
using Business.Dto.Dtos.Authentication;
using Business.Service;
using Framework.Core.Header;

namespace WebApiMiddelware.Controllers
{
    public class DerivationController : MidlewareBaseController
    {
        private readonly IDerivationBusinessService _service;
        public DerivationController(IInternalHeader header) : base(header)
        {
            _service = new DerivationBusinessService();
        }

        [Route("Derivation/Create"), HttpPost]
        public IHttpActionResult Create(AuthenticationDto derivation)
        {
            try
            {
                return Ok(_service.Create(derivation));
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Route("Derivation/GetByShop"), HttpGet]
        public IHttpActionResult GetByShop(int shopId, DateTime from, DateTime to)
        {
            try
            {
                return Ok(_service.GetByShop(shopId, from, to));
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        //El id va en el cuerpo, como en Widget/Open: CallPost manda los parametros en el body.
        [Route("Derivation/Open"), HttpPost]
        public IHttpActionResult Open([FromBody] Guid id)
        {
            try
            {
                return Ok(_service.Open(id));
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
