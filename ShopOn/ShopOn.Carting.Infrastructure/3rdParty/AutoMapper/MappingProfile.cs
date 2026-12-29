using AutoMapper;
using ShopOn.Carting.Application.Models;
using ShopOn.Carting.Domain.Entities;

namespace ShopOn.Carting.Infrastructure._3rdParty.AutoMapper;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Carting
        CreateMap<CartItem, CartItemDto>()
            .ForSourceMember(x => x.Id, opt => opt.DoNotValidate())
            .ReverseMap();
    }
}
