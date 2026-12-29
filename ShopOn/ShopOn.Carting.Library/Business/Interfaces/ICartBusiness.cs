using ShopOn.Carting.Application.Models;

namespace ShopOn.Carting.Application.Business.Interfaces;

public interface ICartBusiness
{
    public Task<CartItemDto[]> GetCartItems(string cartId, CancellationToken token = default);
    public Task<CartItemDto> GetCartItem(string cartId, string cartItemId, CancellationToken token = default);
    public Task AddCartItem(CartItemDto cartItemToAdd, CancellationToken token = default);
    public Task RemoveCartItem(string cartId, string id, CancellationToken token = default);
}
