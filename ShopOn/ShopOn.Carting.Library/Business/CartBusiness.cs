using AutoMapper;
using MongoDB.Bson;
using ShopOn.Library.Data.Interfaces;
using ShopOn.Library.Exceptions;
using ShopOn.Library.Providers.Interfaces;
using System.ComponentModel.DataAnnotations;
using ShopOn.Carting.Application.Models;
using ShopOn.Carting.Application.Business.Interfaces;
using ShopOn.Carting.Application.Constants;
using ShopOn.Carting.Domain.Entities;

namespace ShopOn.Carting.Application.Business;

public class CartBusiness(IRepository<CartItem> repository,
    IGuidProvider guidProvider,
    IMapper mapper) : ICartBusiness
{
    public async Task<CartItemDto[]> GetCartItems(string cartId, CancellationToken token = default)
    {
        ValidateCartId(cartId);

        var cartItems = await repository.GetAll(
            x => x.CartId == cartId,
            token: token);

        return mapper.Map<CartItemDto[]>(cartItems);
    }

    public async Task<CartItemDto> GetCartItem(string cartId, string cartItemId, CancellationToken token = default)
    {
        ValidateCartId(cartId);

        var cartItem = await repository.Get(
            x => x.CartId == cartId && x.ExtGuid == cartItemId,
            token: token);

        if (cartItem is null)
            throw new EntityNotFoundException($"Cart item {cartId} ({cartItemId}) is not found");

        return mapper.Map<CartItemDto>(cartItem);
    }

    public async Task AddCartItemWithOutCart(CartItemDto cartItemToAdd, CancellationToken token = default)
    {
        // Check if the product already exists in the cart
        var existingCartItem = await repository.Get(
            x => x.CartId == cartItemToAdd.CartId && x.ProductId == cartItemToAdd.ProductId,
            token: token);

        if (existingCartItem != null)
        {
            int newQuantity = existingCartItem.Quantity + cartItemToAdd.Quantity;
            if (newQuantity > Common.Cart.MaxAllowedProductQuantity)
                throw new OperationNotAvailableException($"Cannot add more than {Common.Cart.MaxAllowedProductQuantity} units of a product to the cart.");

            existingCartItem.Quantity = newQuantity;
            repository.Update(existingCartItem);
        }
        else
        {
            var dbCartItem = new CartItem
            {
                Id = ObjectId.GenerateNewId(),
                ExtGuid = guidProvider.GetGuid().ToString(),
                CartId = cartItemToAdd.CartId,
                ProductId = cartItemToAdd.ProductId,
                Name = cartItemToAdd.Name,
                Image = cartItemToAdd.Image,
                Price = cartItemToAdd.Price,
                Quantity = cartItemToAdd.Quantity
            };
            await repository.Add(dbCartItem, token);
        }

        await repository.SaveChanges(token);
    }


    public async Task RemoveCartItemWithOutCart(string cartId, string id, CancellationToken token = default)
    {
        CartItem? cartItem = await repository.Get(
            x => x.ExtGuid == id && x.CartId == cartId,
            token: token);

        if (cartItem is null)
            throw new EntityNotFoundException($"Cart item ({cartId}) is not found");

        repository.Delete(cartItem);
        await repository.SaveChanges(token);
    }


    public async Task AddCartItem(CartItemDto cartItemToAdd, CancellationToken token = default)
    {
        ValidateCartItemDto(cartItemToAdd);
        ValidateCartId(cartItemToAdd.CartId);

        var cartItems = await repository.GetAll(x => x.CartId == cartItemToAdd.CartId, token: token);
        var existingItem = cartItems.FirstOrDefault(x => x.ProductId == cartItemToAdd.ProductId);

        if (existingItem != null)
        {
            int newQuantity = existingItem.Quantity + cartItemToAdd.Quantity;
            if (newQuantity > Common.Cart.MaxAllowedProductQuantity)
                throw new OperationNotAvailableException($"Cannot add more than {Common.Cart.MaxAllowedProductQuantity} units of a product to the cart.");

            existingItem.Quantity = newQuantity;
            repository.Update(existingItem);
        }
        else
        {
            var dbCartItem = new CartItem
            {
                Id = ObjectId.GenerateNewId(),
                ExtGuid = guidProvider.GetGuid().ToString(),
                CartId = cartItemToAdd.CartId,
                ProductId = cartItemToAdd.ProductId,
                Name = cartItemToAdd.Name,
                Image = cartItemToAdd.Image,
                Price = cartItemToAdd.Price,
                Quantity = cartItemToAdd.Quantity
            };
            await repository.Add(dbCartItem, token);
        }

        await repository.SaveChanges(token);
    }

    public async Task RemoveCartItem(string cartId, string id, CancellationToken token = default)
    {
        ValidateCartId(cartId);

        var cartItems = await repository.GetAll(x => x.CartId == cartId, token: token);
        var itemToRemove = cartItems.FirstOrDefault(i => i.ExtGuid == id);
        if (itemToRemove == null)
            throw new EntityNotFoundException($"item ({id}) is not found");

        repository.Delete(itemToRemove);
        await repository.SaveChanges(token);
    }




    private void ValidateCartItemDto(CartItemDto dto)
    {
        var context = new ValidationContext(dto);
        var results = new List<ValidationResult>();
        if (!Validator.TryValidateObject(dto, context, results, true))
        {
            var errors = string.Join("; ", results.Select(r => r.ErrorMessage));
            throw new ArgumentException($"Validation failed: {errors}");
        }
    }

    private void ValidateCartId(string cartId)
    {
        if (string.IsNullOrWhiteSpace(cartId))
            throw new ArgumentException("CartId must be provided and cannot be empty.", nameof(cartId));
    }
}
