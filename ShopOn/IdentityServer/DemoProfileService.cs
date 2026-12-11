using Duende.IdentityServer.Models;
using Duende.IdentityServer.Services;

namespace IdentityServer;

public sealed class DemoProfileService : IProfileService
{
    public Task GetProfileDataAsync(ProfileDataRequestContext context, CancellationToken cancellationToken)
    {
        var subjectId = context.Subject.FindFirst("sub")?.Value;
        var user = DemoUsers.FindBySubjectId(subjectId);
        if (user is not null)
        {
            context.IssuedClaims.AddRange(user.Claims);
        }

        return Task.CompletedTask;
    }

    public Task IsActiveAsync(IsActiveContext context, CancellationToken cancellationToken)
    {
        var subjectId = context.Subject.FindFirst("sub")?.Value;
        context.IsActive = DemoUsers.FindBySubjectId(subjectId) is not null;
        return Task.CompletedTask;
    }
}
