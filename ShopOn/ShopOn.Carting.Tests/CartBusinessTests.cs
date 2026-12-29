using AutoMapper;
using MongoDB.Bson;
using Moq;
using ShopOn.Carting.Application.Business;
using ShopOn.Carting.Application.Models;
using ShopOn.Carting.Domain.Entities;
using ShopOn.Carting.Tests.Providers;
using ShopOn.Library.Data.Interfaces;
using ShopOn.Library.Providers.Interfaces;

namespace ShopOn.Carting.Tests;

public class CartBusinessTests
{
    private readonly Mock<IRepository<CartItem>> _mockRepository;
    private readonly Mock<IMapper> _mockMapper;
    private readonly CartBusiness _cartBusiness;
    private readonly IGuidProvider _guidProvider;

    public CartBusinessTests()
    {
        _mockRepository = new Mock<IRepository<CartItem>>();
        _mockMapper = new Mock<IMapper>();
        _guidProvider = new GuidProviderUnitTest(Guid.NewGuid());
        _cartBusiness = new CartBusiness(_mockRepository.Object, 
            _guidProvider, 
            _mockMapper.Object);        
    }

    [Fact]
    public async Task GetCartItems_ReturnsOnlyItemsForRequestedCart()
    {
        var cartId = "7399284F-C4B9-4E73-ADA6-6F069221D0EE";
        var cartItems = new List<CartItem>
        {
            new CartItem { CartId = cartId, Name = "CartItem 1" },
            new CartItem { CartId = cartId, Name = "CartItem 2" },
            new CartItem { CartId = "another-cart", Name = "Other cart item" }
        };
        System.Linq.Expressions.Expression<Func<CartItem, bool>>? requestedFilter = null;
        var cartItemsDto = cartItems.Where(item => item.CartId == cartId)
            .Select(item => new CartItemDto { Name = item.Name }).ToArray();

        _mockRepository.Setup(x => x.GetAll(
                It.IsAny<System.Linq.Expressions.Expression<Func<CartItem, bool>>>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .Callback<System.Linq.Expressions.Expression<Func<CartItem, bool>>, bool, CancellationToken>(
                (filter, _, _) => requestedFilter = filter)
            .ReturnsAsync((System.Linq.Expressions.Expression<Func<CartItem, bool>> filter, bool _, CancellationToken _) =>
                cartItems.Where(filter.Compile()).ToArray());
        _mockMapper.Setup(x => x.Map<CartItemDto[]>(It.IsAny<IEnumerable<CartItem>>())).Returns(cartItemsDto);

        var result = await _cartBusiness.GetCartItems(cartId);

        Assert.Collection(result,
            item => Assert.Equal("CartItem 1", item.Name),
            item => Assert.Equal("CartItem 2", item.Name));
        Assert.NotNull(requestedFilter);
        Assert.False(requestedFilter.Compile()(new CartItem { CartId = "another-cart" }));
    }

    [Fact]
    public async Task AddCartItem_AddsCartItemSuccessfully()
    {
        var cartId = "7399284F-C4B9-4E73-ADA6-6F069221D0EE";
        var cartItemDto = new CartItemDto
        {
            CartId = cartId,
            ProductId = 8,
            Name = "New CartItem",
            Image = "new.png",
            Price = 12.50m,
            Quantity = 2
        };
        var generatedGuid = Guid.NewGuid();
        var business = new CartBusiness(_mockRepository.Object, new GuidProviderUnitTest(generatedGuid), _mockMapper.Object);
        CartItem? addedItem = null;

        _mockRepository.Setup(x => x.GetAll(
                It.IsAny<System.Linq.Expressions.Expression<Func<CartItem, bool>>>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CartItem>());
        _mockRepository.Setup(x => x.Add(It.IsAny<CartItem>(), It.IsAny<CancellationToken>()))
            .Callback<CartItem, CancellationToken>((item, _) => addedItem = item)
            .Returns(Task.CompletedTask);
        _mockRepository.Setup(x => x.SaveChanges(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        await business.AddCartItem(cartItemDto);

        Assert.NotNull(addedItem);
        Assert.NotEqual(ObjectId.Empty, addedItem.Id);
        Assert.Equal(generatedGuid.ToString(), addedItem.ExtGuid);
        Assert.Equal(cartId, addedItem.CartId);
        Assert.Equal(cartItemDto.ProductId, addedItem.ProductId);
        Assert.Equal(cartItemDto.Name, addedItem.Name);
        Assert.Equal(cartItemDto.Image, addedItem.Image);
        Assert.Equal(cartItemDto.Price, addedItem.Price);
        Assert.Equal(cartItemDto.Quantity, addedItem.Quantity);
        _mockRepository.Verify(x => x.Add(addedItem, It.IsAny<CancellationToken>()), Times.Once);
        _mockRepository.Verify(x => x.SaveChanges(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task GetCartItem_ReturnsMatchingItem()
    {
        var cartId = "7399284F-C4B9-4E73-ADA6-6F069221D0EE";
        var item = new CartItem { CartId = cartId, ExtGuid = "item-1", Name = "CartItem 1" };
        var dto = new CartItemDto { CartId = cartId, Name = item.Name };
        System.Linq.Expressions.Expression<Func<CartItem, bool>>? requestedFilter = null;
        _mockRepository.Setup(x => x.Get(
                It.IsAny<System.Linq.Expressions.Expression<Func<CartItem, bool>>>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .Callback<System.Linq.Expressions.Expression<Func<CartItem, bool>>, bool, CancellationToken>(
                (filter, _, _) => requestedFilter = filter)
            .ReturnsAsync((System.Linq.Expressions.Expression<Func<CartItem, bool>> filter, bool _, CancellationToken _) =>
                filter.Compile()(item) ? item : null);
        _mockMapper.Setup(x => x.Map<CartItemDto>(item)).Returns(dto);

        var result = await _cartBusiness.GetCartItem(cartId, "item-1");

        Assert.Same(dto, result);
        Assert.NotNull(requestedFilter);
        Assert.True(requestedFilter.Compile()(item));
        Assert.False(requestedFilter.Compile()(new CartItem { CartId = "another-cart", ExtGuid = "item-1" }));
        Assert.False(requestedFilter.Compile()(new CartItem { CartId = cartId, ExtGuid = "another-item" }));
    }

    [Fact]
    public async Task GetCartItem_WhenMissing_ThrowsEntityNotFoundException()
    {
        _mockRepository.Setup(x => x.Get(
                It.IsAny<System.Linq.Expressions.Expression<Func<CartItem, bool>>>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync((CartItem?)null);

        var exception = await Assert.ThrowsAsync<ShopOn.Library.Exceptions.EntityNotFoundException>(
            () => _cartBusiness.GetCartItem("cart-1", "missing-item"));

        Assert.Contains("cart-1 (missing-item)", exception.Message);
        _mockMapper.Verify(x => x.Map<CartItemDto>(It.IsAny<CartItem>()), Times.Never);
    }

    [Fact]
    public async Task GetCartItems_WhenCartIdIsEmpty_ThrowsArgumentException()
    {
        var exception = await Assert.ThrowsAsync<ArgumentException>(() => _cartBusiness.GetCartItems(" "));

        Assert.Equal("cartId", exception.ParamName);
        _mockRepository.Verify(x => x.GetAll(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddCartItem_WhenDtoIsInvalid_ThrowsWithoutAccessingRepository()
    {
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => _cartBusiness.AddCartItem(new CartItemDto { CartId = "cart-1", Quantity = 0 }));

        Assert.Contains("Validation failed:", exception.Message);
        _mockRepository.Verify(x => x.GetAll(
            It.IsAny<System.Linq.Expressions.Expression<Func<CartItem, bool>>>(),
            It.IsAny<bool>(),
            It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task AddCartItem_WhenProductAlreadyExists_IncreasesQuantity()
    {
        var cartId = "cart-1";
        var existingItem = new CartItem
        {
            Id = ObjectId.GenerateNewId(),
            CartId = cartId,
            ExtGuid = "existing-item",
            ProductId = 8,
            Name = "Existing item",
            Quantity = 10
        };
        _mockRepository.Setup(x => x.GetAll(
                It.IsAny<System.Linq.Expressions.Expression<Func<CartItem, bool>>>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { existingItem });
        _mockRepository.Setup(x => x.SaveChanges(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        await _cartBusiness.AddCartItem(new CartItemDto
        {
            CartId = cartId,
            ProductId = existingItem.ProductId,
            Name = "Existing item",
            Quantity = 3
        });

        Assert.Equal(13, existingItem.Quantity);
        _mockRepository.Verify(x => x.Update(existingItem), Times.Once);
        _mockRepository.Verify(x => x.Add(It.IsAny<CartItem>(), It.IsAny<CancellationToken>()), Times.Never);
        _mockRepository.Verify(x => x.SaveChanges(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task AddCartItem_WhenQuantityExceedsLimit_ThrowsWithoutSaving()
    {
        var existingItem = new CartItem { CartId = "cart-1", ProductId = 8, Quantity = 98 };
        _mockRepository.Setup(x => x.GetAll(
                It.IsAny<System.Linq.Expressions.Expression<Func<CartItem, bool>>>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { existingItem });

        var exception = await Assert.ThrowsAsync<ShopOn.Library.Exceptions.OperationNotAvailableException>(
            () => _cartBusiness.AddCartItem(new CartItemDto
            {
                CartId = "cart-1",
                ProductId = 8,
                Name = "Existing item",
                Quantity = 2
            }));

        Assert.Contains("99 units", exception.Message);
        Assert.Equal(98, existingItem.Quantity);
        _mockRepository.Verify(x => x.Update(It.IsAny<CartItem>()), Times.Never);
        _mockRepository.Verify(x => x.SaveChanges(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task RemoveCartItem_DeletesMatchingItemAndSaves()
    {
        var item = new CartItem { CartId = "cart-1", ExtGuid = "item-1" };
        _mockRepository.Setup(x => x.GetAll(
                It.IsAny<System.Linq.Expressions.Expression<Func<CartItem, bool>>>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { item });
        _mockRepository.Setup(x => x.SaveChanges(It.IsAny<CancellationToken>())).ReturnsAsync(1);

        await _cartBusiness.RemoveCartItem("cart-1", "item-1");

        _mockRepository.Verify(x => x.Delete(item), Times.Once);
        _mockRepository.Verify(x => x.SaveChanges(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task RemoveCartItem_WhenMissing_ThrowsWithoutSaving()
    {
        _mockRepository.Setup(x => x.GetAll(
                It.IsAny<System.Linq.Expressions.Expression<Func<CartItem, bool>>>(),
                It.IsAny<bool>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<CartItem>());

        await Assert.ThrowsAsync<ShopOn.Library.Exceptions.EntityNotFoundException>(
            () => _cartBusiness.RemoveCartItem("cart-1", "missing-item"));

        _mockRepository.Verify(x => x.Delete(It.IsAny<CartItem>()), Times.Never);
        _mockRepository.Verify(x => x.SaveChanges(It.IsAny<CancellationToken>()), Times.Never);
    }
}
