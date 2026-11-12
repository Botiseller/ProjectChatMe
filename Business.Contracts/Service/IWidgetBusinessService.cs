using System;
using System.Collections.Generic;
using Business.Entities;

namespace Business.Contracts.Service
{
    public interface IWidgetBusinessService
    {
        Widget Get(Guid id);
        Chat Open(Guid id);
        List<Widget> GetByShop(int shopId);
        Widget Save(Widget widget);
        void Delete(Widget widget);
    }
}
