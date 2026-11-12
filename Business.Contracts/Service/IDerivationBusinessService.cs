using System;
using System.Collections.Generic;
using Business.Dto.Dtos.Authentication;
using Business.Entities;

namespace Business.Contracts.Service
{
    public interface IDerivationBusinessService
    {
        Guid Create(AuthenticationDto derivation);
        Derivation Open(Guid id);
        List<Derivation> GetByShop(int shopId, DateTime from, DateTime to);
    }
}
