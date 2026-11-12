using System;
using System.Collections.Generic;
using Business.Entities;
using ChatbotDesarrollo.Core.Logic;
using ChatbotDesarrollo.Core.Manager;
using Framework.Core.Entity;
using ModelChatbotDesarrollo.Core;

namespace ChatbotDesarrollo.Core.Services
{
    public class DerivationServices : EntityServices<Derivaciones, DerivationManager, DerivationLogic, Chatbot_DesarrolloEntities>
    {
        public Derivation create(Derivation derivation)
        {
            return DefaultLogic.DefaultManager.create(derivation);
        }

        public Derivation get(Guid id)
        {
            return DefaultLogic.DefaultManager.get(id);
        }

        public List<Derivation> getByShop(int shopId, DateTime from, DateTime to)
        {
            return DefaultLogic.DefaultManager.getByShop(shopId, from, to);
        }

        public void open(Derivation derivation)
        {
            DefaultLogic.DefaultManager.open(derivation);
        }
    }
}
