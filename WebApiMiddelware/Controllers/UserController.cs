using System;
using System.Web.Http;
using Business.Contracts.Service;
using Business.Dto.Dtos.Authentication;
using Business.Entities.Security;
using Business.Service;
using Framework.Core.Header;

namespace WebApiMiddelware.Controllers
{
    public class UserController : MidlewareBaseController
    {
        private readonly IUserBusinessService _service;
        public UserController(IInternalHeader header) : base(header)
        {
            _service = new UserBusinessService();
        }


        [Route("User/Search"), HttpGet]
        public IHttpActionResult Search(string param)
        {
            try
            {
                return Ok(_service.search(param));
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Route("User/SearchProvider"), HttpGet]
        public IHttpActionResult Search(string userid, int providerId)
        {
            try
            {
                return Ok(_service.search(userid,providerId));
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Route("User/Create"), HttpPost]
        public IHttpActionResult Create(User user)
        {
            try
            {
                return Ok(_service.create(user));
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        [Route("User/Get"), HttpGet]
        public IHttpActionResult Get(int id)
        {
            try
            {
                return Ok(_service.get(id));
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }

        //Guarda el usuario entero, tal como llega: quien llama hace antes el Get, cambia lo que necesita y lo manda
        //de vuelta. Asi un dato nuevo del usuario no necesita su propio endpoint.
        [Route("User/Save"), HttpPost]
        public IHttpActionResult Save(User user)
        {
            try
            {
                return Ok(_service.update(user));
            }
            catch (Exception ex)
            {
                return BadRequest(ex.Message);
            }
        }



    }
}