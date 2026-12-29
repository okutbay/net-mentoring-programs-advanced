namespace ShopOn.Carting.Service.Middleware;

public sealed class IdentityTokenLogging
{
    private readonly RequestDelegate _next;
    private readonly ILogger<IdentityTokenLogging> _logger;

    public IdentityTokenLogging(RequestDelegate next, ILogger<IdentityTokenLogging> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            _logger.LogInformation(
                "Validated access token: subject {Subject}, issuer {Issuer}, token id {TokenId}, expiration {Expiration}, roles {Roles}, permissions {Permissions}, scopes {Scopes}",
                context.User.FindFirst("sub")?.Value,
                context.User.FindFirst("iss")?.Value,
                context.User.FindFirst("jti")?.Value,
                context.User.FindFirst("exp")?.Value,
                context.User.FindAll("role").Select(claim => claim.Value).ToArray(),
                context.User.FindAll("permission").Select(claim => claim.Value).ToArray(),
                context.User.FindAll("scope").Select(claim => claim.Value).ToArray());
        }

        await _next(context);
    }
}
