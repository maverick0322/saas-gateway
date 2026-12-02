using Saas.Gateway.Tenancy;

namespace Saas.Gateway.Authorization;

public static class GatewayPolicies
{
    public const string Authenticated = "Authenticated";
    public const string PlatformAdmin = "PlatformAdmin";
    public const string ClinicAccount = "ClinicAccount";

    public static IServiceCollection AddGatewayAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(Authenticated, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PlatformAdmin, policy => policy.RequireAuthenticatedUser()
                .RequireRole(TenantContext.SuperAdmin));
            options.AddPolicy(ClinicAccount, policy => policy.RequireAuthenticatedUser()
                .RequireRole(TenantContext.ClinicAdmin, TenantContext.Specialist, TenantContext.Auxiliary)
                .RequireClaim("tenant_id"));
        });
        return services;
    }
}
