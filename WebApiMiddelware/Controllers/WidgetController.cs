using System;
using System.Web.Http;
using Business.Contracts.Service;
using Business.Entities;
using Business.Service;
using Framework.Core.Header;

namespace WebApiMiddelware.Controllers
{
    public class WidgetController : MidlewareBaseController
    {
        private readonly IWidgetBusinessService _service;
        public WidgetController(IInternalHeader header) : base(header)
        {
            _service = new WidgetBusinessService();
        }

        //Sin usuario: el widget se muestra antes de que nadie se loguee.
        [Route("Widget/Get"), HttpGet]
        public IHttpActionResult Get(Guid id)
        {
            try
            {
                return Ok(_service.Get(id));
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        //El id va en el cuerpo, como el chatId de Chat/MarkAsRead: CallPost manda los parametros en el body.
        [Route("Widget/Open"), HttpPost]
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

        [Route("Widget/GetByShop"), HttpGet]
        public IHttpActionResult GetByShop(int shopId)
        {
            try
            {
                return Ok(_service.GetByShop(shopId));
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Route("Widget/Save"), HttpPost]
        public IHttpActionResult Save(Widget widget)
        {
            try
            {
                return Ok(_service.Save(widget));
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Route("Widget/Delete"), HttpPost]
        public IHttpActionResult Delete(Widget widget)
        {
            try
            {
                _service.Delete(widget);
                return Ok();
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }
    }
}
