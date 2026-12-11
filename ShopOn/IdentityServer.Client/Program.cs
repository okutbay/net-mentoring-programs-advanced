using Duende.IdentityModel.Client;
using System.Text.Json;

const string authority = "https://localhost:5001";
var username = args.Length > 0 ? args[0] : "manager";
var password = args.Length > 1 ? args[1] : "manager-password";

using var client = new HttpClient();
var discovery = await client.GetDiscoveryDocumentAsync(authority);
if (discovery.IsError)
{
    Console.Error.WriteLine(discovery.Error);
    Console.Error.WriteLine(discovery.Exception);
    return 1;
}

var tokenResponse = await client.RequestPasswordTokenAsync(new PasswordTokenRequest
{
    Address = discovery.TokenEndpoint,
    ClientId = "client",
    ClientSecret = "secret",
    UserName = username,
    Password = password,
    Scope = "shopon.catalog.service shopon.carting.service offline_access"
});

if (tokenResponse.IsError)
{
    Console.Error.WriteLine(tokenResponse.Error);
    Console.Error.WriteLine(tokenResponse.ErrorDescription);
    return 1;
}

Console.WriteLine($"Access token issued for {username}; expires in {tokenResponse.ExpiresIn} seconds.");

using var apiClient = new HttpClient();
foreach (var endpoint in new[]
         {
             "https://localhost:6001/identity",
             "https://localhost:7144/identity"
         })
{
    apiClient.SetBearerToken(tokenResponse.AccessToken!);
    using var response = await apiClient.GetAsync(endpoint);
    if (!response.IsSuccessStatusCode)
    {
        Console.Error.WriteLine($"Token validation failed at {endpoint}: {response.StatusCode}");
        return 1;
    }

    using var document = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
    Console.WriteLine(JsonSerializer.Serialize(document.RootElement, new JsonSerializerOptions { WriteIndented = true }));
}

var refreshResponse = await client.RequestRefreshTokenAsync(new RefreshTokenRequest
{
    Address = discovery.TokenEndpoint,
    ClientId = "client",
    ClientSecret = "secret",
    RefreshToken = tokenResponse.RefreshToken!
});

if (refreshResponse.IsError)
{
    Console.Error.WriteLine(refreshResponse.Error);
    Console.Error.WriteLine(refreshResponse.ErrorDescription);
    return 1;
}

Console.WriteLine("Refresh token accepted; a new access token was issued.");
return 0;
