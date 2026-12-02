using System.Security.Claims;
using Saas.Gateway.Tenancy;
using Xunit;

namespace Saas.Gateway.UnitTests;

public sealed class TenantContextTests
{
    [Fact]
    public void ClinicAccount_ResolvesOnlyAuthenticatedClaims()
    {
        var account = Guid.NewGuid();
        var tenant = Guid.NewGuid();
        var identity = new ClaimsIdentity(new[]
        {
            new Claim("sub", account.ToString()),
            new Claim("tenant_id", tenant.ToString()),
            new Claim("role", TenantContext.Specialist)
        }, "test");

        Assert.True(TenantContext.TryResolve(new ClaimsPrincipal(identity), out var context));
        Assert.Equal(new TenantContext(account, tenant, TenantContext.Specialist), context);
    }

    [Fact]
    public void GlobalAccount_HasNoTenant()
    {
        var account = Guid.NewGuid();
        var identity = new ClaimsIdentity(new[]
        {
            new Claim("sub", account.ToString()),
            new Claim("role", TenantContext.SuperAdmin)
        }, "test");

        Assert.True(TenantContext.TryResolve(new ClaimsPrincipal(identity), out var context));
        Assert.Equal(new TenantContext(account, null, TenantContext.SuperAdmin), context);
    }

    [Fact]
    public void DuplicateTenant_IsRejected()
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim("sub", Guid.NewGuid().ToString()),
            new Claim("role", TenantContext.ClinicAdmin),
            new Claim("tenant_id", Guid.NewGuid().ToString()),
            new Claim("tenant_id", Guid.NewGuid().ToString())
        }, "test");

        Assert.False(TenantContext.TryResolve(new ClaimsPrincipal(identity), out _));
    }

    [Fact]
    public void UnauthenticatedClaims_AreRejected()
    {
        var identity = new ClaimsIdentity(new[]
        {
            new Claim("sub", Guid.NewGuid().ToString()),
            new Claim("role", TenantContext.SuperAdmin)
        });
        Assert.False(TenantContext.TryResolve(new ClaimsPrincipal(identity), out _));
    }
}
