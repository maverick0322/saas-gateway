using Saas.Gateway.Authorization;
using Saas.Gateway.Routing;

namespace Saas.Gateway.UnitTests;

public sealed class GatewayRouteCatalogTests
{
    private static readonly string[] ExpectedPolicies =
    [
        "anonymous",
        GatewayPolicies.Authenticated,
        GatewayPolicies.PlatformAdmin,
        GatewayPolicies.ClinicAccount,
        GatewayPolicies.ClinicAdmin,
        GatewayPolicies.SpecialistOnly,
        GatewayPolicies.AuxiliaryOnly,
        GatewayPolicies.ClinicalStaff,
        GatewayPolicies.ClinicAdminOrAuxiliary,
        GatewayPolicies.ClinicAdminOrSpecialist
    ];

    [Fact]
    public void Catalog_HasExpectedTotalsPerService()
    {
        Assert.Equal(132, GatewayRouteCatalog.AllRoutes.Count);
        Assert.Equal(11, GatewayRouteCatalog.GetRoutesForCluster("identity").Count());
        Assert.Equal(15, GatewayRouteCatalog.GetRoutesForCluster("platform").Count());
        Assert.Equal(41, GatewayRouteCatalog.GetRoutesForCluster("clinical").Count());
        Assert.Equal(32, GatewayRouteCatalog.GetRoutesForCluster("agenda").Count());
        Assert.Equal(16, GatewayRouteCatalog.GetRoutesForCluster("billing").Count());
        Assert.Equal(4, GatewayRouteCatalog.GetRoutesForCluster("documents").Count());
        Assert.Equal(2, GatewayRouteCatalog.GetRoutesForCluster("bi").Count());
        Assert.Equal(11, GatewayRouteCatalog.GetRoutesForCluster("prescription").Count());
    }

    [Fact]
    public void Catalog_HasUniqueRouteIdsAndMethodPathPairs()
    {
        var routeIds = GatewayRouteCatalog.AllRoutes.Select(r => r.RouteId).ToArray();
        Assert.Equal(routeIds.Length, routeIds.Distinct(StringComparer.Ordinal).Count());

        var methodPaths = GatewayRouteCatalog.AllRoutes.Select(r => $"{r.Method} {r.Path}").ToArray();
        Assert.Equal(methodPaths.Length, methodPaths.Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void Catalog_UsesOnlyApprovedClustersPoliciesAndExplicitPaths()
    {
        foreach (var route in GatewayRouteCatalog.AllRoutes)
        {
            Assert.Contains(route.ClusterId, GatewayRouteCatalog.ApprovedClusters);
            Assert.Contains(route.Policy, ExpectedPolicies);
            Assert.StartsWith("/v1/", route.Path, StringComparison.Ordinal);
            Assert.DoesNotContain("*", route.Path, StringComparison.Ordinal);
            Assert.DoesNotContain("{**", route.Path, StringComparison.Ordinal);
            Assert.Contains(route.Method, new[] { "GET", "POST", "PUT", "PATCH", "DELETE" });
        }
    }

    [Theory]
    [InlineData("GET", "/health/live")]
    [InlineData("GET", "/health/ready")]
    [InlineData("GET", "/health")]
    [InlineData("GET", "/openapi/v1.json")]
    [InlineData("GET", "/scalar/v1")]
    [InlineData("GET", "/v1/bi/aggregates/tenants-by-state")]
    [InlineData("GET", "/v1/bi/aggregates/contracted-capacity")]
    [InlineData("GET", "/v1/metrics/clinic/encounters")]
    [InlineData("GET", "/v1/metrics/clinic/activity")]
    [InlineData("GET", "/v1/metrics/clinic/operating-rooms")]
    [InlineData("GET", "/v1/metrics/platform/activity")]
    [InlineData("GET", "/v1/metrics/clinic/payments")]
    [InlineData("GET", "/v1/metrics/clinic/cuts")]
    [InlineData("GET", "/v1/metrics/platform/consumption")]
    [InlineData("POST", "/internal/provisioning")]
    public void Catalog_ExcludesInternalBiMetricsAndDiagnosticRoutes(string method, string path)
    {
        Assert.False(GatewayRouteCatalog.TryFind(method, path, out _));
    }

    [Fact]
    public void Catalog_AllowsAnonymousOnlyOnFourIdentitySessionRoutes()
    {
        var anonymous = GatewayRouteCatalog.AllRoutes
            .Where(r => r.Policy == "anonymous")
            .Select(r => $"{r.Method} {r.Path}")
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(
        [
            "POST /v1/auth/login",
            "POST /v1/auth/logout",
            "POST /v1/auth/platform/login",
            "POST /v1/auth/refresh"
        ], anonymous);
    }

    [Fact]
    public void Catalog_EnforcesPlatformDocumentsAndBillingClinicalBoundaries()
    {
        var platformRoutes = GatewayRouteCatalog.GetRoutesForCluster("platform").ToArray();
        Assert.All(platformRoutes, r => Assert.Equal(GatewayPolicies.PlatformAdmin, r.Policy));

        Assert.True(GatewayRouteCatalog.TryFind("POST", "/v1/documents", out var upload));
        Assert.Equal(GatewayPolicies.SpecialistOnly, upload!.Policy);
        Assert.Equal(GatewayTrafficProfile.DocumentUpload, upload.Profile);

        Assert.True(GatewayRouteCatalog.TryFind("PUT", "/v1/encounters/{encounterId:guid}/charge-sheet", out var chargeSheet));
        Assert.Equal("billing", chargeSheet!.ClusterId);

        Assert.True(GatewayRouteCatalog.TryFind("GET", "/v1/encounters/{encounterId:guid}/notes", out var notes));
        Assert.Equal("clinical", notes!.ClusterId);

        Assert.True(GatewayRouteCatalog.TryFind("GET", "/v1/bi/platform/dashboard", out var platformBi));
        Assert.Equal("bi", platformBi!.ClusterId);
        Assert.Equal(GatewayPolicies.PlatformAdmin, platformBi.Policy);

        Assert.True(GatewayRouteCatalog.TryFind("GET", "/v1/bi/clinic/dashboard", out var clinicBi));
        Assert.Equal("bi", clinicBi!.ClusterId);
        Assert.Equal(GatewayPolicies.ClinicAdmin, clinicBi.Policy);
    }

    [Fact]
    public void Catalog_PreservesExactGuidConstraintsPerOwnerContract()
    {
        var nonPlatformParameterized = GatewayRouteCatalog.AllRoutes
            .Where(r => r.ClusterId != "platform" && r.Path.Contains('{', StringComparison.Ordinal))
            .ToArray();

        Assert.All(nonPlatformParameterized, r =>
        {
            var segments = r.Path.Split('/').Where(s => s.StartsWith('{'));
            Assert.All(segments, s => Assert.EndsWith(":guid}", s, StringComparison.Ordinal));
        });

        var platformParameterized = GatewayRouteCatalog.GetRoutesForCluster("platform")
            .Where(r => r.Path.Contains('{', StringComparison.Ordinal))
            .ToArray();

        Assert.All(platformParameterized, r =>
            Assert.DoesNotContain(":guid}", r.Path, StringComparison.Ordinal));
    }
}
