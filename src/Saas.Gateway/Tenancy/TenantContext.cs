using System.Security.Claims;

namespace Saas.Gateway.Tenancy;

public sealed record TenantContext(Guid AccountId, Guid? TenantId, string Role)
{
    public const string SuperAdmin = "SUPER_ADMIN";
    public const string ClinicAdmin = "ADMIN_CLINICA";
    public const string Specialist = "ESPECIALISTA";
    public const string Auxiliary = "AUXILIAR";

    // This method resolves an already authenticated identity; it does not authenticate a token.
    public static bool TryResolve(ClaimsPrincipal? principal, out TenantContext? context)
    {
        context = null;
        if (principal?.Identity?.IsAuthenticated != true
            || !TryReadGuid(SingleClaim(principal, "sub"), out var accountId))
        {
            return false;
        }

        var role = SingleClaim(principal, "role");
        var tenants = principal.FindAll("tenant_id").ToArray();

        if (role == SuperAdmin)
        {
            if (tenants.Length != 0) return false;
            context = new TenantContext(accountId, null, SuperAdmin);
            return true;
        }

        if (role is not (ClinicAdmin or Specialist or Auxiliary)
            || tenants.Length != 1
            || !TryReadGuid(tenants[0].Value, out var tenantId))
        {
            return false;
        }

        context = new TenantContext(accountId, tenantId, role);
        return true;
    }

    private static string? SingleClaim(ClaimsPrincipal principal, string name)
    {
        var claims = principal.FindAll(name).ToArray();
        return claims.Length == 1 ? claims[0].Value : null;
    }

    private static bool TryReadGuid(string? value, out Guid id) =>
        Guid.TryParse(value, out id) && id != Guid.Empty;
}
