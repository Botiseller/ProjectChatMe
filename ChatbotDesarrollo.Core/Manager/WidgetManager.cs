using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using Business.Entities;
using Framework.Core.Entity;
using ModelChatbotDesarrollo.Core;

namespace ChatbotDesarrollo.Core.Manager
{
    public sealed class WidgetManager : EntityManager<Widgets, Chatbot_DesarrolloEntities>
    {
        //El widget con su negocio, o null si la clave no existe. No filtra por usuario: lo pide la pantalla del widget
        //antes de que haya nadie logueado.
        internal Widget get(Guid id)
        {
            var w = Context.Widgets.Include(x => x.Negocios.SubRubros.Rubros)
                                   .Where(x => x.WidgetId == id).FirstOrDefault();
            if (w == null)
                return null;

            return ToWidget(w);
        }

        //Todos los widgets del negocio, tal como estan guardados.
        internal List<Widget> getByShop(int shopId)
        {
            return Context.Widgets.Include(x => x.Negocios.SubRubros.Rubros)
                                  .Where(x => x.Negocios.NegocioId == shopId)
                                  .ToList()
                                  .Select(ToWidget)
                                  .ToList();
        }

        //Un solo guardado para nuevo y existente: si el id no esta en la base es nuevo (con el id que vino, o uno
        //generado si no vino ninguno); si esta, se actualiza. Uno que existe pero es de otro negocio se trata como
        //inexistente, para no confirmarle a nadie que esa clave es de alguien.
        internal Widget save(Widget widget)
        {
            var w = Context.Widgets.Include(x => x.Negocios).Where(x => x.WidgetId == widget.Id).FirstOrDefault();

            if (w == null)
            {
                w = new Widgets()
                {
                    WidgetId = widget.Id == Guid.Empty ? Guid.NewGuid() : widget.Id,
                    Negocios = Context.Negocios.Where(x => x.NegocioId == widget.Shop.Id).FirstOrDefault()
                };
                Context.Widgets.Add(w);
            }
            else if (w.Negocios.NegocioId != widget.Shop.Id)
            {
                throw new ArgumentException("El widget no existe.");
            }

            w.Configuracion = Common.Utility.Helper.SerializeObjectSimple(widget.Configuracion ?? new WidgetConfiguracion());
            w.Dominios = widget.Dominios;
            SaveChanges();

            return get(w.WidgetId);
        }

        //Mismo criterio que save: uno de otro negocio se trata como inexistente.
        internal void delete(Widget widget)
        {
            var w = Context.Widgets.Include(x => x.Negocios).Where(x => x.WidgetId == widget.Id).FirstOrDefault();
            if (w == null || w.Negocios.NegocioId != widget.Shop.Id)
                throw new ArgumentException("El widget no existe.");

            Context.Widgets.Remove(w);
            SaveChanges();
        }

        private static Widget ToWidget(Widgets w)
        {
            //Mismo armado que ChatManager.GetLote: las columnas mandan sobre el JSON de Negocios.Negocio.
            var shop = Common.Utility.Helper.DeserializeObject<Shop>(w.Negocios.Negocio) ?? new Shop();
            shop.Id = w.Negocios.NegocioId;
            shop.Nombre = w.Negocios.Nombre;
            shop.SubRubro = ShopManager.ToSubRubro(w.Negocios.SubRubros);

            return new Widget()
            {
                Id = w.WidgetId,
                Shop = shop,
                Configuracion = Common.Utility.Helper.DeserializeObject<WidgetConfiguracion>(w.Configuracion),
                Dominios = w.Dominios
            };
        }
    }
}
