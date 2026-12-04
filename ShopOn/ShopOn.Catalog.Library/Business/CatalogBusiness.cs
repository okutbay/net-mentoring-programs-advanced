using AutoMapper;
using ShopOn.Catalog.Library.Business.Interfaces;
using ShopOn.Library.Data.Interfaces;
using ShopOn.Catalog.Library.Entities;
using ShopOn.Library.Exceptions;
using ShopOn.Catalog.Library.Models;
using ShopOn.Library.Providers.Interfaces;
using ShopOn.Library.Messaging.Interfaces;
using ShopOn.Catalog.Library.Constants;

namespace ShopOn.Catalog.Library.Business;

public class CatalogBusiness(IRepository<Category> repository,
    IRepository<Product> repositoryProduct,
    IGuidProvider guidProvider,
    IBus bus,
    IMapper mapper) : ICatalogBusiness
{
    // Category
    public async Task<CategoryDto[]> GetCategories(CancellationToken token = default)
    {
        var categories = await repository.GetAll(token);
        var categoriesList = categories.ToList();
        var categoryDtos = mapper.Map<List<CategoryDto>>(categoriesList);

        // Build hierarchy
        var categoryDict = categoryDtos.ToDictionary(c => c.Id);
        foreach (var cat in categoryDtos)
        {
            if (!string.IsNullOrEmpty(cat.ParentCategoryId) && categoryDict.TryGetValue(cat.ParentCategoryId, out var parent))
            {
                parent.Children.Add(cat);
            }
        }
        // Return only root categories
        var roots = categoryDtos.Where(c => string.IsNullOrEmpty(c.ParentCategoryId)).ToArray();
        return roots;
    }


    public async Task<CategoryDto> GetCategory(string categoryId, CancellationToken token = default)
    {
        Category? category = await repository.Get(
            x => x.ExtGuid == categoryId,
            tracked: false,
            token: token);
        CategoryDto categoryDto = mapper.Map<CategoryDto>(category);
        return categoryDto;
    }

    public async Task AddCategory(CategoryDto categoryToAdd, CancellationToken token = default)
    {
        Category dbCategory = mapper.Map<Category>(categoryToAdd);
        dbCategory.ExtGuid = guidProvider.GetGuid().ToString();

        // Set parent if provided
        if (!string.IsNullOrEmpty(categoryToAdd.ParentCategoryId))
        {
            var parent = await repository.Get(x => x.ExtGuid == categoryToAdd.ParentCategoryId, token: token);
            if (parent == null)
                throw new EntityNotFoundException($"Parent category ({categoryToAdd.ParentCategoryId}) is not found");
            dbCategory.ParentCategoryId = parent.Id;
        }

        await repository.Add(dbCategory, token);
        await repository.SaveChanges(token);
    }


    public async Task UpdateCategory(CategoryDto categoryToUpdate, CancellationToken token = default)
    {
        CategoryDto categoryDto = await GetCategory(categoryToUpdate.ExtGuid, token);

        if (categoryDto is null)
            throw new EntityNotFoundException($"Category ({categoryToUpdate.ExtGuid}) is not found");

        Category dbCategory = mapper.Map<Category>(categoryDto);

        dbCategory.Image = categoryToUpdate.Image;
        dbCategory.Name = categoryToUpdate.Name;

        repository.Update(dbCategory);
        await repository.SaveChanges(token);
    }

    public async Task RemoveCategory(string categoryId, CancellationToken token = default)
    {
        Category? category = await repository.Get(
            x => x.ExtGuid == categoryId,
            token: token);

        if (category is null)
            throw new EntityNotFoundException($"Category ({categoryId}) is not found");

        repository.Delete(category);
        await repository.SaveChanges(token);
    }

    // Product
    public async Task<ProductDto[]> GetProducts(CancellationToken token = default)
    {
        var products = await repositoryProduct.GetAll(token);
        IEnumerable<ProductDto> productsDto = mapper.Map<IEnumerable<ProductDto>>(products);
        ProductDto[] productDtoArray = productsDto.ToArray();

        return productDtoArray;
    }

    public async Task<ProductDto> GetProduct(string productId, CancellationToken token = default)
    {
        Product? product = await repositoryProduct.Get(
            x => x.ExtGuid == productId,
            tracked: false,
            token: token);

        if (product != null)
        {
            product.Category = await repository.Get(
                x => x.Id == product.CategoryId,
                token: token);
        }

        ProductDto productDto = mapper.Map<ProductDto>(product);
        return productDto;
    }

    public async Task AddProduct(ProductDto productToAdd, CancellationToken token = default)
    {
        // Validate category exists
        var category = await repository.Get(x => x.Id == productToAdd.CategoryId, token: token);
        if (category == null)
            throw new EntityNotFoundException($"Category ({productToAdd.CategoryId}) is not found");

        Product dbProduct = mapper.Map<Product>(productToAdd);
        dbProduct.CategoryId = category.Id;

        await repositoryProduct.Add(dbProduct, token);
        await repositoryProduct.SaveChanges(token);
    }


    public async Task UpdateProduct(ProductDto productToUpdate, CancellationToken token = default)
    {
        ProductDto productDto = await GetProduct(productToUpdate.ExtGuid, token);

        if (productDto is null)
            throw new EntityNotFoundException($"Product ({productToUpdate.ExtGuid}) is not found");

        Product dbProduct = mapper.Map<Product>(productDto);
        
        var priceUpdated = dbProduct.Price != productToUpdate.Price;

        dbProduct.Name = productToUpdate.Name;
        dbProduct.Description = productToUpdate.Description;
        dbProduct.Image = productToUpdate.Image;
        dbProduct.Price = productToUpdate.Price;
        dbProduct.Amount = productToUpdate.Amount;

        repositoryProduct.Update(dbProduct);
        await repositoryProduct.SaveChanges(token);

        if (priceUpdated)
        {
            var message = $"{productToUpdate.ExtGuid}|{productToUpdate.Price}";
            await bus.SendNotificationAsync(message, Common.QueueName.CatalogItemChangeNotification, token);
        }
    }

    public async Task RemoveProduct(string productId, CancellationToken token = default)
    {
        Product? product = await repositoryProduct.Get(
            x => x.ExtGuid == productId,
            token: token);

        if (product is null)
            throw new EntityNotFoundException($"Product ({productId}) is not found");

        repositoryProduct.Delete(product);
        await repositoryProduct.SaveChanges(token);
    }
}
