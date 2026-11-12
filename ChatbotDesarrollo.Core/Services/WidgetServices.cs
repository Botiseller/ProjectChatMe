using System;
using System.Collections.Generic;
using Business.Entities;
using ChatbotDesarrollo.Core.Logic;
using ChatbotDesarrollo.Core.Manager;
using Framework.Core.Entity;
using ModelChatbotDesarrollo.Core;

namespace ChatbotDesarrollo.Core.Services
{
    public class WidgetServices : EntityServices<Widgets, WidgetManager, WidgetLogic, Chatbot_DesarrolloEntities>
    {
        public Widget get(Guid id)
        {
            return DefaultLogic.DefaultManager.get(id);
        }

        public List<Widget> getByShop(int shopId)
        {
            return DefaultLogic.DefaultManager.getByShop(shopId);
        }

        public Widget save(Widget widget)
        {
            return DefaultLogic.DefaultManager.save(widget);
        }

        public void delete(Widget widget)
        {
            DefaultLogic.DefaultManager.delete(widget);
        }
    }
}
