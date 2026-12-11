using Duende.IdentityServer.Models;
using Duende.IdentityServer.Validation;

namespace IdentityServer;

public sealed class DemoResourceOwnerPasswordValidator : IResourceOwnerPasswordValidator
{
    public Task ValidateAsync(ResourceOwnerPasswordValidationContext context, CancellationToken cancellationToken)
    {
        var user = DemoUsers.FindByUserName(context.UserName);
        if (user is null || !string.Equals(user.Password, context.Password, StringComparison.Ordinal))
        {
            context.Result = new GrantValidationResult(TokenRequestErrors.InvalidGrant, "Invalid username or password.");
            return Task.CompletedTask;
        }

        context.Result = new GrantValidationResult(user.SubjectId, "password", user.Claims);
        return Task.CompletedTask;
    }
}
