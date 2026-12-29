using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using ShopOn.Carting.IntegrationTests.Helpers;
using System.Net;
using System.Security.Claims;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using Microsoft.Extensions.Options;
using ShopOn.Carting.Domain.Entities;
using ShopOn.Carting.Application.Models;

namespace ShopOn.Carting.Tests.Integration;

public class CartApiTests : IClassFixture<MongoDbFixture>, IDisposable
{
    private readonly MongoDbFixture _fixture;
    private readonly WebApplicationFactory<ShopOn.Carting.Service.Program> _appFactory;
    private readonly HttpClient _client;
    private readonly CartItemDto _testCartItem;
    private readonly IMongoCollection<CartItem> _collection;
    private readonly List<string> _cartIdsToClean = new();

    public CartApiTests(MongoDbFixture fixture)
    {
        _fixture = fixture;
        _collection = fixture.Client.GetDatabase("ShopOnTest").GetCollection<CartItem>("cartitems");
        var cartId = Guid.NewGuid().ToString();
        _cartIdsToClean.Add(cartId);
        _testCartItem = new CartItemDto
        {
            CartId = cartId,
            ProductId = 8,
            Name = "Test CartItem",
            Image = "test.png",
            Price = 12.50m,
            Quantity = 2
        };

        _appFactory = new WebApplicationFactory<ShopOn.Carting.Service.Program>()
            .WithWebHostBuilder(builder =>
            {
                builder.UseEnvironment("Test");
                builder.ConfigureAppConfiguration((_, configuration) =>
                    configuration.AddInMemoryCollection(new Dictionary<string, string?>
                    {
                        ["MongoDbSettings:ConnectionString"] = fixture.Runner.ConnectionString,
                        ["MongoDbSettings:DatabaseName"] = "ShopOnTest"
                    }));
                builder.ConfigureTestServices(services =>
                {
                    services.AddAuthentication(options => options.DefaultScheme = TestAuthenticationHandler.SchemeName)
                        .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                            TestAuthenticationHandler.SchemeName, _ => { });
                });
            });
        _client = _appFactory.CreateClient();
    }

    [Fact]
    public async Task GetAllCartItems_ShouldReturnOnlyItemsInRequestedCart()
    {
        var otherCartId = Guid.NewGuid().ToString();
        _cartIdsToClean.Add(otherCartId);
        var otherCartItem = new CartItem
        {
            CartId = otherCartId,
            ProductId = 9,
            Name = "Other cart item",
            Image = "other.png",
            Price = 1m,
            Quantity = 1,
            ExtGuid = Guid.NewGuid().ToString()
        };
        await _collection.InsertManyAsync(new[] { ToEntity(_testCartItem), otherCartItem });

        using var request = CreateRequest(HttpMethod.Get, $"/cartitems/{_testCartItem.CartId}");
        using var response = await _client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var items = await ReadJsonAsync<CartItemDto[]>(response.Content);

        var item = Assert.Single(items!);
        Assert.Equal(_testCartItem.CartId, item.CartId);
        Assert.Equal(_testCartItem.Name, item.Name);
        Assert.Equal(_testCartItem.Quantity, item.Quantity);
    }

    [Fact]
    public async Task GetAllCartItems_WhenCartIsEmpty_ReturnsEmptyCollection()
    {
        using var request = CreateRequest(HttpMethod.Get, $"/cartitems/{_testCartItem.CartId}");
        using var response = await _client.SendAsync(request);

        response.EnsureSuccessStatusCode();
        var items = await ReadJsonAsync<CartItemDto[]>(response.Content);

        Assert.NotNull(items);
        Assert.Empty(items);
    }

    [Fact]
    public async Task AddCartItem_PersistsNewItemWithGeneratedIdentifiers()
    {
        using var request = CreateRequest(HttpMethod.Post, "/cartitems", _testCartItem);
        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var item = await _collection.Find(x => x.CartId == _testCartItem.CartId).SingleAsync();
        Assert.NotEqual(MongoDB.Bson.ObjectId.Empty, item.Id);
        Assert.True(Guid.TryParse(item.ExtGuid, out _));
        Assert.Equal(_testCartItem.CartId, item.CartId);
        Assert.Equal(_testCartItem.ProductId, item.ProductId);
        Assert.Equal(_testCartItem.Name, item.Name);
        Assert.Equal(_testCartItem.Image, item.Image);
        Assert.Equal(_testCartItem.Price, item.Price);
        Assert.Equal(_testCartItem.Quantity, item.Quantity);
    }

    [Fact]
    public async Task AddCartItem_WhenProductAlreadyExists_IncreasesQuantity()
    {
        var existingItem = ToEntity(_testCartItem);
        existingItem.ExtGuid = Guid.NewGuid().ToString();
        await _collection.InsertOneAsync(existingItem);
        var additionalItem = new CartItemDto
        {
            CartId = _testCartItem.CartId,
            ProductId = _testCartItem.ProductId,
            Name = _testCartItem.Name,
            Image = _testCartItem.Image,
            Price = _testCartItem.Price,
            Quantity = 3
        };

        using var request = CreateRequest(HttpMethod.Post, "/cartitems", additionalItem, "Store customer");
        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var savedItem = await _collection.Find(x => x.CartId == _testCartItem.CartId).SingleAsync();
        Assert.Equal(_testCartItem.Quantity + additionalItem.Quantity, savedItem.Quantity);
        Assert.Equal(existingItem.ExtGuid, savedItem.ExtGuid);
    }

    [Fact]
    public async Task GetCartItem_ReturnsItemAndMissingItemReturnsNotFound()
    {
        var item = ToEntity(_testCartItem);
        item.ExtGuid = Guid.NewGuid().ToString();
        await _collection.InsertOneAsync(item);

        using var request = CreateRequest(HttpMethod.Get, $"/cartitems/{item.CartId}/{item.ExtGuid}", role: "Store customer");
        using var response = await _client.SendAsync(request);

        response.EnsureSuccessStatusCode();
        var result = await ReadJsonAsync<CartItemDto>(response.Content);
        Assert.NotNull(result);
        Assert.Equal(item.ExtGuid, result.ExtGuid);
        Assert.Equal(item.Name, result.Name);

        using var missingRequest = CreateRequest(HttpMethod.Get, $"/cartitems/{item.CartId}/{Guid.NewGuid()}");
        using var missingResponse = await _client.SendAsync(missingRequest);
        Assert.Equal(HttpStatusCode.NotFound, missingResponse.StatusCode);
    }

    [Fact]
    public async Task RemoveCartItem_DeletesRequestedItem()
    {
        var item = ToEntity(_testCartItem);
        item.ExtGuid = Guid.NewGuid().ToString();
        await _collection.InsertOneAsync(item);

        using var request = CreateRequest(HttpMethod.Delete, $"/cartitems/{item.CartId}/{item.ExtGuid}", role: "Store customer");
        using var response = await _client.SendAsync(request);

        response.EnsureSuccessStatusCode();
        Assert.Equal(0, await _collection.CountDocumentsAsync(x => x.CartId == item.CartId));
    }

    [Fact]
    public async Task CartEndpoint_RejectsUnauthenticatedRequest()
    {
        using var request = CreateRequest(HttpMethod.Get, $"/cartitems/{_testCartItem.CartId}", authenticated: false);
        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task AddCartItem_WhenDtoIsInvalid_ReturnsBadRequest()
    {
        var invalidItem = new CartItemDto
        {
            CartId = _testCartItem.CartId,
            ProductId = _testCartItem.ProductId,
            Name = _testCartItem.Name,
            Quantity = 0
        };
        using var request = CreateRequest(HttpMethod.Post, "/cartitems", invalidItem);
        using var response = await _client.SendAsync(request);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(0, await _collection.CountDocumentsAsync(x => x.CartId == _testCartItem.CartId));
    }

    private static CartItem ToEntity(CartItemDto dto) => new()
    {
        Id = MongoDB.Bson.ObjectId.GenerateNewId(),
        CartId = dto.CartId,
        ProductId = dto.ProductId,
        Name = dto.Name,
        Image = dto.Image,
        Price = dto.Price,
        Quantity = dto.Quantity,
        ExtGuid = Guid.NewGuid().ToString()
    };

    private static async Task<T?> ReadJsonAsync<T>(HttpContent content)
    {
        var json = await content.ReadAsStringAsync();
        return JsonSerializer.Deserialize<T>(json, new JsonSerializerOptions(JsonSerializerDefaults.Web));
    }

    private static HttpRequestMessage CreateRequest(
        HttpMethod method,
        string uri,
        object? body = null,
        string role = "Manager",
        bool authenticated = true)
    {
        var request = new HttpRequestMessage(method, uri);
        if (body is not null)
        {
            request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");
        }

        if (authenticated)
        {
            request.Headers.Add("X-Test-Role", role);
        }
        else
        {
            request.Headers.Add("X-Test-Unauthenticated", "true");
        }

        return request;
    }

    public void Dispose()
    {
        _client.Dispose();
        _appFactory.Dispose();
        foreach (var cartId in _cartIdsToClean)
        {
            _collection.DeleteMany(x => x.CartId == cartId);
        }
    }
}

internal sealed class TestAuthenticationHandler : AuthenticationHandler<AuthenticationSchemeOptions>
{
    public const string SchemeName = "IntegrationTest";

    public TestAuthenticationHandler(
        IOptionsMonitor<AuthenticationSchemeOptions> options,
        ILoggerFactory logger,
        UrlEncoder encoder)
        : base(options, logger, encoder)
    {
    }

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (Request.Headers.ContainsKey("X-Test-Unauthenticated"))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var role = Request.Headers["X-Test-Role"].FirstOrDefault();
        if (string.IsNullOrWhiteSpace(role))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "integration-test-user"),
            new Claim("role", role)
        };
        var identity = new ClaimsIdentity(claims, SchemeName, ClaimTypes.Name, "role");
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);
        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
