using System.Security.Claims;

namespace IdentityServer;

public static class Roles
{
    public const string Manager = "Manager";
    public const string StoreCustomer = "Store customer";
}

public static class Permissions
{
    public const string Read = "Read";
    public const string Create = "Create";
    public const string Update = "Update";
    public const string Delete = "Delete";
}

public sealed record DemoUser(
    string SubjectId,
    string UserName,
    string Password,
    string Role,
    IReadOnlyCollection<string> Permissions)
{
    public IEnumerable<Claim> Claims =>
        new[]
        {
            new Claim("name", UserName),
            new Claim("role", Role)
        }.Concat(Permissions.Select(permission => new Claim("permission", permission)));
}

public static class DemoUsers
{
    // In-memory sample credentials for demo purposes.
    private static readonly IReadOnlyList<DemoUser> Users =
    [
        new DemoUser("manager-1", "manager", "manager-password", Roles.Manager,
            [Permissions.Read, Permissions.Create, Permissions.Update, Permissions.Delete]),
        new DemoUser("customer-1", "customer", "customer-password", Roles.StoreCustomer,
            [Permissions.Read])
    ];

    public static DemoUser? FindByUserName(string? userName) =>
        string.IsNullOrWhiteSpace(userName)
            ? null
            : Users.FirstOrDefault(user => string.Equals(user.UserName, userName, StringComparison.OrdinalIgnoreCase));

    public static DemoUser? FindBySubjectId(string? subjectId) =>
        string.IsNullOrWhiteSpace(subjectId)
            ? null
            : Users.FirstOrDefault(user => string.Equals(user.SubjectId, subjectId, StringComparison.Ordinal));
}
