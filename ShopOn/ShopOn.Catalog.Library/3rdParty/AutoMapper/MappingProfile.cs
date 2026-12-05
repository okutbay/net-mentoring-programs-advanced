using AutoMapper;
using ShopOn.Catalog.Library.Entities;
using ShopOn.Catalog.Library.Models;

namespace ShopOn.Library._3rdParty.AutoMapper;

public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Cataloging
        CreateMap<Category, CategoryDto>();
        CreateMap<CategoryDto, Category>();

        CreateMap<Product, ProductDto>();
        CreateMap<ProductDto, Product>();

    }
}
