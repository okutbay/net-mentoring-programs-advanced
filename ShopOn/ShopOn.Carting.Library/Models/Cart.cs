using MongoDB.Bson;

using ShopOn.Library.Exceptions;

namespace ShopOn.Carting.Application.Models;

public class CartDto
{
    public string CartId { get; set; }
    public List<CartItemDto> Items { get; set; } = new();

    public CartDto(string cartId)
    {
        CartId = cartId;
    }

    public CartItemDto? FindItem(int productId) =>
        Items.FirstOrDefault(i => i.ProductId == productId);

    public void AddOrUpdateItem(CartItemDto dto, int maxQuantity)
    {
        var item = FindItem(dto.ProductId);
        if (item != null)
        {
            int newQuantity = item.Quantity + dto.Quantity;
            if (newQuantity > maxQuantity)
                throw new OperationNotAvailableException($"Cannot add more than {maxQuantity} units of a product to the cart.");
            item.Quantity = newQuantity;
        }
        else
        {
            var newItem = new CartItemDto
            {
                Id = ObjectId.Empty.ToString(), // it will be assigned later
                ExtGuid = dto.ExtGuid,
                CartId = CartId,
                ProductId = dto.ProductId,
                Name = dto.Name,
                Image = dto.Image,
                Price = dto.Price,
                Quantity = dto.Quantity,
            };
            Items.Add(newItem);
        }
    }

    public void RemoveItem(string extGuid)
    {
        var item = Items.FirstOrDefault(i => i.ExtGuid == extGuid);
        if (item == null)
            throw new EntityNotFoundException($"Cart item ({extGuid}) is not found");
        Items.Remove(item);
    }
}
