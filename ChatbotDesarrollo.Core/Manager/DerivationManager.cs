using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using Business.Entities;
using Business.Entities.Security;
using Framework.Core.Entity;
using ModelChatbotDesarrollo.Core;

namespace ChatbotDesarrollo.Core.Manager
{
    public sealed class DerivationManager : EntityManager<Derivaciones, Chatbot_DesarrolloEntities>
    {
        //Recibe la derivacion ya armada (id, fecha, usuario, negocio y contenido los decide el business) y solo la guarda.
        internal Derivation create(Derivation derivation)
        {
            Context.Derivaciones.Add(new Derivaciones()
            {
                DerivacionId = derivation.Id,
                FechaCreacion = derivation.DateCreated,
                Usuarios = Context.Usuarios.Where(x => x.UsuarioId == derivation.User.UsuarioId).FirstOrDefault(),
                Negocios = Context.Negocios.Where(x => x.NegocioId == derivation.Shop.Id).FirstOrDefault(),
                Derivacion = derivation.Content
            });
            SaveChanges();

            return derivation;
        }

        //null si el id no existe. No filtra por usuario: se pide al abrir el link, antes de que haya nadie logueado.
        internal Derivation get(Guid id)
        {
            var d = Context.Derivaciones.Include(x => x.Usuarios).Where(x => x.DerivacionId == id).FirstOrDefault();
            if (d == null)
                return null;

            return new Derivation()
            {
                Id = d.DerivacionId,
                DateCreated = d.FechaCreacion,
                DateOpened = d.FechaApertura,
                User = new User() { UsuarioId = d.Usuarios.UsuarioId },
                Content = d.Derivacion
            };
        }

        //Los links del negocio creados en [from, to), los mas nuevos primero. Una sola consulta: el id externo es el del
        //usuario en el proveedor del negocio (el mismo que va en el webhook) y el chat es el del usuario con ese negocio.
        internal List<Derivation> getByShop(int shopId, DateTime from, DateTime to)
        {
            return Context.Derivaciones
                .Where(x => x.Negocios.NegocioId == shopId && x.FechaCreacion >= from && x.FechaCreacion < to)
                .OrderByDescending(x => x.FechaCreacion)
                .Select(x => new
                {
                    x.DerivacionId,
                    x.FechaCreacion,
                    x.FechaApertura,
                    x.Usuarios.UsuarioId,
                    x.Usuarios.Nombre,
                    x.Usuarios.Mail,
                    x.Usuarios.Telefono,
                    ExternalUserId = x.Usuarios.UsuarioProveedor
                        .Where(p => p.ProveedorId == x.Negocios.Proveedores.ProveedorId)
                        .Select(p => p.UsuarioProveedorId)
                        .FirstOrDefault(),
                    Chat = x.Usuarios.Chats
                        .Where(c => c.Negocios.NegocioId == shopId)
                        .Select(c => new { c.ChatId, c.FechaInicio })
                        .FirstOrDefault()
                })
                .ToList()
                .Select(x => new Derivation()
                {
                    Id = x.DerivacionId,
                    DateCreated = x.FechaCreacion,
                    DateOpened = x.FechaApertura,
                    User = new User() { UsuarioId = x.UsuarioId, Nombre = x.Nombre, Mail = x.Mail, Telefono = x.Telefono },
                    Shop = new Shop() { Id = shopId },
                    ExternalUserId = x.ExternalUserId,
                    Chat = x.Chat == null ? null : new Chat() { Id = x.Chat.ChatId, DateInit = x.Chat.FechaInicio }
                })
                .ToList();
        }

        //Solo guarda la fecha de apertura que ya decidio el business.
        internal void open(Derivation derivation)
        {
            var d = Context.Derivaciones.Where(x => x.DerivacionId == derivation.Id).FirstOrDefault();
            d.FechaApertura = derivation.DateOpened;
            SaveChanges();
        }
    }
}
