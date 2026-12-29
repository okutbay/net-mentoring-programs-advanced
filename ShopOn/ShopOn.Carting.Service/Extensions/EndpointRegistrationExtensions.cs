using ShopOn.Library.Exceptions;
using ShopOn.Carting.Application.Models;
using ShopOn.Carting.Application.Business.Interfaces;

namespace ShopOn.Carting.Service.Extensions;

internal static partial class EndpointRegistrationExtensions
{
    public static void MapCartItemsEndpoints(this WebApplication app)
    {
        app.MapGet("identity", (System.Security.Claims.ClaimsPrincipal user) =>
                user.Claims.Select(claim => new { claim.Type, claim.Value }))
            .RequireAuthorization("CartAccess");

        var cartItemsGroup = app.MapGroup("cartitems").WithTags("CartItems")
            .RequireAuthorization("CartAccess");

        // GET /cartitems/{cartid} gets items of the cart
        cartItemsGroup.MapGet("/{cartid}",
            async (string cartid, ICartBusiness cartBusiness, CancellationToken token) =>
                await cartBusiness.GetCartItems(cartid, token)
        );

        // GET /cartitems/{id} gets a cart item
        cartItemsGroup.MapGet("/{cartid}/{id}",
            async (string cartid, string id, ICartBusiness cartBusiness, CancellationToken token) =>
            {
                try
                {
                    var cartItem = await cartBusiness.GetCartItem(cartid, id, token);
                    return Results.Ok(cartItem);
                }
                catch (EntityNotFoundException ex)
                {

                    return Results.NotFound($"{ex.Message}");
                }
            });

        // POST New CartItem
        cartItemsGroup.MapPost("",
            async (CartItemDto cartItemDto, ICartBusiness cartItemBusiness, CancellationToken token) =>
            {
                await cartItemBusiness.AddCartItem(cartItemDto, token);
                return Results.Created($"/cartitems/{cartItemDto.CartId}/{cartItemDto.ExtGuid}", cartItemDto);
            }).ExcludeFromDescription();

        // DELETE /cartitems/{id} deletes a cart item
        cartItemsGroup.MapDelete("/{cartid}/{id}",
            async (string cartid, string id, ICartBusiness cartBusiness, CancellationToken token) =>
            {
                try
                {
                    await cartBusiness.RemoveCartItem(cartid, id, token);
                    return Results.Ok(id);
                }
                catch (EntityNotFoundException ex)
                {

                    return Results.NotFound($"{ex.Message}");
                }
            });
    }
}
