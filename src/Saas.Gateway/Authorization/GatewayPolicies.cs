using Saas.Gateway.Tenancy;

namespace Saas.Gateway.Authorization;

public static class GatewayPolicies
{
    public const string Authenticated = "Authenticated";
    public const string PlatformAdmin = "PlatformAdmin";
    public const string ClinicAccount = "ClinicAccount";
    public const string ClinicAdmin = "ClinicAdmin";
    public const string SpecialistOnly = "SpecialistOnly";
    public const string AuxiliaryOnly = "AuxiliaryOnly";
    public const string ClinicalStaff = "ClinicalStaff";
    public const string ClinicAdminOrAuxiliary = "ClinicAdminOrAuxiliary";
    public const string ClinicAdminOrSpecialist = "ClinicAdminOrSpecialist";

    public static IServiceCollection AddGatewayAuthorization(this IServiceCollection services)
    {
        services.AddAuthorization(options =>
        {
            options.AddPolicy(Authenticated, policy => policy.RequireAuthenticatedUser());
            options.AddPolicy(PlatformAdmin, policy => policy.RequireAuthenticatedUser()
                .RequireRole(TenantContext.SuperAdmin));
            AddClinicPolicy(options, ClinicAccount, TenantContext.ClinicAdmin, TenantContext.Specialist, TenantContext.Auxiliary);
            AddClinicPolicy(options, ClinicAdmin, TenantContext.ClinicAdmin);
            AddClinicPolicy(options, SpecialistOnly, TenantContext.Specialist);
            AddClinicPolicy(options, AuxiliaryOnly, TenantContext.Auxiliary);
            AddClinicPolicy(options, ClinicalStaff, TenantContext.Specialist, TenantContext.Auxiliary);
            AddClinicPolicy(options, ClinicAdminOrAuxiliary, TenantContext.ClinicAdmin, TenantContext.Auxiliary);
            AddClinicPolicy(options, ClinicAdminOrSpecialist, TenantContext.ClinicAdmin, TenantContext.Specialist);
        });
        return services;
    }

    private static void AddClinicPolicy(Microsoft.AspNetCore.Authorization.AuthorizationOptions options,
        string name, params string[] roles)
    {
        options.AddPolicy(name, policy => policy
            .RequireAuthenticatedUser()
            .RequireRole(roles)
            .RequireClaim("tenant_id"));
    }
}
