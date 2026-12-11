using Duende.IdentityServer.Models;

namespace IdentityServer;

public static class Config
{
    public static IEnumerable<IdentityResource> IdentityResources =>
    [
        new IdentityResources.OpenId(),
        new IdentityResources.Profile()
    ];

    public static IEnumerable<ApiScope> ApiScopes =>
    [
        new ApiScope("shopon.catalog.service", "ShopOn Catalog Service")
        {
            UserClaims = { "role", "permission", "name" }
        },
        new ApiScope("shopon.carting.service", "ShopOn Carting Service")
        {
            UserClaims = { "role", "permission", "name" }
        }
    ];

    public static IEnumerable<ApiResource> ApiResources =>
    [
        new ApiResource("shopon.catalog.service", "ShopOn Catalog Service")
        {
            Scopes = { "shopon.catalog.service" },
            UserClaims = { "role", "permission", "name" }
        },
        new ApiResource("shopon.carting.service", "ShopOn Carting Service")
        {
            Scopes = { "shopon.carting.service" },
            UserClaims = { "role", "permission", "name" }
        }
    ];

    public static IEnumerable<Client> Clients =>
    [
        new Client
        {
            ClientId = "client",
            // For Demo purposes; production clients will use Authorization Code with PKCE and a persistent user store.
            AllowedGrantTypes = GrantTypes.ResourceOwnerPassword,
            ClientSecrets =
            {
                new Secret("secret".Sha256())
            },
            AllowedScopes =
            {
                "shopon.catalog.service",
                "shopon.carting.service",
                "offline_access"
            },
            AllowOfflineAccess = true,
            RefreshTokenUsage = TokenUsage.OneTimeOnly,
            RefreshTokenExpiration = TokenExpiration.Sliding,
            SlidingRefreshTokenLifetime = 60 * 60 * 24 * 7,
            AbsoluteRefreshTokenLifetime = 60 * 60 * 24 * 30
        }
    ];
}
