using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Saas.Gateway.IntegrationTests;

public sealed class GatewayCatalogIntegrationTests : IAsyncLifetime
{
    private readonly List<WebApplication> _upstreams = [];
    private readonly Dictionary<string, string> _upstreamUrls = new(StringComparer.Ordinal);
    private readonly Dictionary<string, int> _hitCounts = new(StringComparer.Ordinal);
    private GatewayTestFactory _factory = null!;

    public async Task InitializeAsync()
    {
        foreach (var cluster in new[] { "identity", "platform", "clinical", "agenda", "billing", "documents", "bi" })
        {
            var app = await StartUpstreamAsync(cluster);
            _upstreams.Add(app);
            _upstreamUrls[cluster] = app.Urls.Single() + "/";
        }

        _factory = new GatewayTestFactory();
    }

    private async Task<WebApplication> StartUpstreamAsync(string cluster)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var app = builder.Build();

        app.Map("/{**catchAll}", async Task<IResult> (HttpContext context) =>
        {
            _hitCounts[cluster] = _hitCounts.GetValueOrDefault(cluster) + 1;

            if (context.Request.Query.ContainsKey("problem403"))
            {
                return Results.Problem(statusCode: 403, title: "Downstream forbidden",
                    extensions: new Dictionary<string, object?> { ["code"] = "FORBIDDEN_DOCUMENT_READ" });
            }

            if (context.Request.Query.ContainsKey("problem422"))
            {
                return Results.Problem(statusCode: 422, title: "Unprocessable",
                    extensions: new Dictionary<string, object?> { ["code"] = "QUOTA_REDUCTION_NOT_SUPPORTED" });
            }

            if (context.Request.Query.ContainsKey("problem500"))
            {
                return Results.Problem(statusCode: 500, title: "Upstream error",
                    extensions: new Dictionary<string, object?> { ["code"] = "UPSTREAM_FAILURE" });
            }

            context.Response.Headers["Set-Cookie"] = "upstream_session=must-strip; HttpOnly";
            context.Response.Headers["X-Tenant-Version"] = "v42";

            using var reader = new StreamReader(context.Request.Body);
            var body = await reader.ReadToEndAsync();

            return Results.Json(new
            {
                cluster,
                method = context.Request.Method,
                path = context.Request.Path.Value,
                query = context.Request.QueryString.Value,
                body,
                hasAuth = context.Request.Headers.Authorization.ToString().StartsWith("Bearer ", StringComparison.Ordinal),
                forgedLeaked = context.Request.Headers.Keys.Any(k =>
                    k.Equals("X-Tenant-Id", StringComparison.OrdinalIgnoreCase)
                    || k.Equals("X-User-Id", StringComparison.OrdinalIgnoreCase)
                    || k.Equals("X-Role", StringComparison.OrdinalIgnoreCase)
                    || k.StartsWith("X-Internal-", StringComparison.OrdinalIgnoreCase))
            });
        });

        await app.StartAsync();
        return app;
    }

    private WebApplicationFactory<Program> WithUpstreams(params string[] clusters)
    {
        var settings = clusters.ToDictionary(
            c => $"Gateway:Upstreams:{c}",
            c => (string?)_upstreamUrls[c]);
        return _factory.WithWebHostBuilder(b =>
            b.ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(settings)));
    }

    [Fact]
    public async Task AllSevenClusters_RouteCorrectlyAndStripUntrustedHeaders()
    {
        using var factory = WithUpstreams("identity", "platform", "clinical", "agenda", "billing", "documents", "bi");
        using var client = factory.CreateClient();

        var id = Guid.NewGuid().ToString("D");
        await AssertForwarded(client, HttpMethod.Post, "/v1/auth/login", null, "identity", "{\"clinicSlug\":\"c1\"}");
        await AssertForwarded(client, HttpMethod.Get, "/v1/tenants?page=1&pageSize=10",
            _factory.MintToken("SUPER_ADMIN", null), "platform");
        await AssertForwarded(client, HttpMethod.Get, $"/v1/patients/{id}",
            _factory.MintToken("ESPECIALISTA"), "clinical");
        await AssertForwarded(client, HttpMethod.Get, "/v1/appointments?fromDateGmt6=2026-12-01",
            _factory.MintToken("AUXILIAR"), "agenda");
        await AssertForwarded(client, HttpMethod.Put, $"/v1/encounters/{id}/charge-sheet",
            _factory.MintToken("ESPECIALISTA"), "billing", "{\"items\":[]}");
        await AssertForwarded(client, HttpMethod.Get, $"/v1/documents/{id}",
            _factory.MintToken("AUXILIAR"), "documents");
        await AssertForwarded(client, HttpMethod.Get, "/v1/bi/platform/dashboard?fromDateGmt6=2026-11-01&toDateGmt6=2026-11-30",
            _factory.MintToken("SUPER_ADMIN", null), "bi");
        await AssertForwarded(client, HttpMethod.Get, "/v1/bi/clinic/dashboard?fromDateGmt6=2026-11-01&toDateGmt6=2026-11-30",
            _factory.MintToken("ADMIN_CLINICA"), "bi");
    }

    private static async Task AssertForwarded(HttpClient client, HttpMethod method, string url, string? token,
        string expectedCluster, string? jsonBody = null)
    {
        using var req = new HttpRequestMessage(method, url);
        if (token is not null)
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        req.Headers.Add("X-Tenant-Id", "forged-tenant");
        req.Headers.Add("X-Role", "SUPER_ADMIN");
        req.Headers.Add("X-Internal-Service-Key", "forged-secret");
        if (jsonBody is not null)
        {
            req.Content = new StringContent(jsonBody, Encoding.UTF8, "application/json");
        }

        using var res = await client.SendAsync(req);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.False(res.Headers.Contains("Set-Cookie"));
        Assert.Equal("v42", res.Headers.GetValues("X-Tenant-Version").Single());

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        Assert.Equal(expectedCluster, doc.RootElement.GetProperty("cluster").GetString());
        Assert.Equal(method.Method, doc.RootElement.GetProperty("method").GetString());
        Assert.False(doc.RootElement.GetProperty("forgedLeaked").GetBoolean());
        if (token is not null)
        {
            Assert.True(doc.RootElement.GetProperty("hasAuth").GetBoolean());
        }
        if (jsonBody is not null)
        {
            Assert.Equal(jsonBody, doc.RootElement.GetProperty("body").GetString());
        }
    }

    [Fact]
    public async Task LiteralVsParameterizedAndCrossServiceEncounterRoutes_DoNotCollide()
    {
        using var factory = WithUpstreams("clinical", "billing");
        using var client = factory.CreateClient();
        var token = _factory.MintToken("ESPECIALISTA");
        var id = Guid.NewGuid().ToString("D");

        await AssertForwarded(client, HttpMethod.Get, "/v1/clinical-notes/open", token, "clinical");
        await AssertForwarded(client, HttpMethod.Get, $"/v1/clinical-notes/{id}", token, "clinical");
        await AssertForwarded(client, HttpMethod.Post, "/v1/patients/search", token, "clinical", "{}");
        await AssertForwarded(client, HttpMethod.Get, $"/v1/encounters/{id}/notes", token, "clinical");
        await AssertForwarded(client, HttpMethod.Put, $"/v1/encounters/{id}/charge-sheet", token, "billing", "{}");
    }

    [Fact]
    public async Task SelectiveUpstreamConfiguration_ExposesOnlyConfiguredClusters()
    {
        using var factory = WithUpstreams("platform");
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("ESPECIALISTA"));

        using var clinicalResponse = await client.GetAsync($"/v1/patients/{Guid.NewGuid():D}");
        Assert.Equal(HttpStatusCode.NotFound, clinicalResponse.StatusCode);
        Assert.Equal(0, _hitCounts.GetValueOrDefault("clinical"));
    }

    [Theory]
    [InlineData("Gateway:Upstreams:unknown", "http://127.0.0.1:18080/")]
    [InlineData("Gateway:Upstreams:platform", "http://127.0.0.1:18080/with-path")]
    [InlineData("Gateway:Upstreams:platform", "ftp://127.0.0.1:18080/")]
    public void InvalidUpstreamConfiguration_FailsClosedOnStartup(string key, string value)
    {
        using var factory = _factory.WithWebHostBuilder(b =>
            b.ConfigureAppConfiguration((_, cfg) =>
                cfg.AddInMemoryCollection(new Dictionary<string, string?> { [key] = value })));

        Assert.ThrowsAny<Exception>(() => { using var _ = factory.CreateClient(); });
    }

    [Theory]
    [InlineData("/v1/bi/aggregates/tenants-by-state")]
    [InlineData("/v1/bi/aggregates/contracted-capacity")]
    [InlineData("/v1/metrics/clinic/encounters")]
    [InlineData("/v1/metrics/clinic/activity")]
    [InlineData("/v1/metrics/platform/activity")]
    [InlineData("/v1/metrics/clinic/payments")]
    [InlineData("/v1/metrics/clinic/cuts")]
    [InlineData("/v1/metrics/platform/consumption")]
    [InlineData("/openapi/v1.json")]
    [InlineData("/scalar/v1")]
    public async Task InternalBiMetricsAndOpenApiRoutes_AreNotExposed(string path)
    {
        using var factory = WithUpstreams("identity", "platform", "clinical", "agenda", "billing", "documents");
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("SUPER_ADMIN", null));

        using var response = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Empty(_hitCounts);
    }

    [Theory]
    [InlineData("SUPER_ADMIN", null, "GET", "/v1/patients/{id}", false)]
    [InlineData("SUPER_ADMIN", null, "GET", "/v1/staff", false)]
    [InlineData("SUPER_ADMIN", null, "GET", "/v1/appointments", false)]
    [InlineData("SUPER_ADMIN", null, "GET", "/v1/catalog/concepts", false)]
    [InlineData("ADMIN_CLINICA", GatewayTestFactory.ClinicId, "GET", "/v1/tenants", false)]
    [InlineData("ADMIN_CLINICA", GatewayTestFactory.ClinicId, "GET", "/v1/staff", true)]
    [InlineData("ESPECIALISTA", GatewayTestFactory.ClinicId, "GET", "/v1/staff", false)]
    [InlineData("ADMIN_CLINICA", GatewayTestFactory.ClinicId, "GET", "/v1/clinical-records/{id}/history", false)]
    [InlineData("ADMIN_CLINICA", GatewayTestFactory.ClinicId, "GET", "/v1/clinical-records/{id}/timeline", false)]
    [InlineData("AUXILIAR", GatewayTestFactory.ClinicId, "GET", "/v1/clinical-records/{id}/timeline", false)]
    [InlineData("AUXILIAR", GatewayTestFactory.ClinicId, "POST", "/v1/clinical-records/{id}/encounters", false)]
    [InlineData("ESPECIALISTA", GatewayTestFactory.ClinicId, "POST", "/v1/appointments", false)]
    [InlineData("AUXILIAR", GatewayTestFactory.ClinicId, "POST", "/v1/cuts/{id}/confirm", false)]
    [InlineData("AUXILIAR", GatewayTestFactory.ClinicId, "POST", "/v1/adjustments", false)]
    [InlineData("AUXILIAR", GatewayTestFactory.ClinicId, "POST", "/v1/documents", false)]
    [InlineData("ADMIN_CLINICA", GatewayTestFactory.ClinicId, "GET", "/v1/documents/{id}/content", false)]
    public async Task RolePerimeterMatrix_EnforcesApprovedAccess(string role, string? tenant, string method,
        string pathTemplate, bool expectedAllowed)
    {
        using var factory = WithUpstreams("identity", "platform", "clinical", "agenda", "billing", "documents");
        using var client = factory.CreateClient();
        var path = pathTemplate.Replace("{id}", Guid.NewGuid().ToString("D"), StringComparison.Ordinal);

        using var req = new HttpRequestMessage(new HttpMethod(method), path);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken(role, tenant));
        if (method == "POST")
        {
            req.Content = new StringContent("{}", Encoding.UTF8, "application/json");
        }

        using var res = await client.SendAsync(req);
        Assert.Equal(expectedAllowed ? HttpStatusCode.OK : HttpStatusCode.Forbidden, res.StatusCode);
        Assert.Equal(expectedAllowed ? 1 : 0, _hitCounts.Values.Sum());
    }

    [Theory]
    [InlineData("problem403", HttpStatusCode.Forbidden, "FORBIDDEN_DOCUMENT_READ")]
    [InlineData("problem422", HttpStatusCode.UnprocessableEntity, "QUOTA_REDUCTION_NOT_SUPPORTED")]
    [InlineData("problem500", HttpStatusCode.InternalServerError, "UPSTREAM_FAILURE")]
    public async Task UpstreamErrors_ArePropagatedVerbatim(string queryFlag, HttpStatusCode expectedStatus,
        string expectedCode)
    {
        using var factory = WithUpstreams("platform");
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("SUPER_ADMIN", null));

        using var res = await client.GetAsync($"/v1/tenants?{queryFlag}=1");
        Assert.Equal(expectedStatus, res.StatusCode);
        using var json = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        Assert.Equal(expectedCode, json.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task StoppingOneCluster_DoesNotBreakOtherClustersOrHealth()
    {
        using var factory = WithUpstreams("platform", "clinical");
        using var client = factory.CreateClient();

        await _upstreams[1].StopAsync(); // platform stopped

        using var platformReq = new HttpRequestMessage(HttpMethod.Get, "/v1/tenants");
        platformReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("SUPER_ADMIN", null));
        using var platformRes = await client.SendAsync(platformReq);
        Assert.Equal(HttpStatusCode.BadGateway, platformRes.StatusCode);

        using var clinicalReq = new HttpRequestMessage(HttpMethod.Get, $"/v1/patients/{Guid.NewGuid():D}");
        clinicalReq.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("ESPECIALISTA"));
        using var clinicalRes = await client.SendAsync(clinicalReq);
        Assert.Equal(HttpStatusCode.OK, clinicalRes.StatusCode);

        using var ready = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
    }

    [Theory]
    [InlineData("Production", "ReverseProxy:Clusters:platform:Destinations:one:Address", "http://127.0.0.1:18080/")]
    [InlineData("Production", "ReverseProxy:Routes:r1:ClusterId", "platform")]
    [InlineData("Development", "ReverseProxy:Clusters:platform:Destinations:one:Address", "http://127.0.0.1:18080/")]
    [InlineData("Development", "ReverseProxy:Routes:r1:Match:Path", "/v1/tenants")]
    public void ResidualReverseProxyConfig_IsRejectedOutsideGatewayTests(string env, string key, string value)
    {
        using var factory = _factory.WithWebHostBuilder(b =>
        {
            b.UseEnvironment(env);
            b.ConfigureAppConfiguration((_, cfg) =>
                cfg.AddInMemoryCollection(new Dictionary<string, string?> { [key] = value }));
        });

        var failure = Assert.ThrowsAny<Exception>(() => { using var _ = factory.CreateClient(); });
        Assert.Contains("Direct ReverseProxy configuration is forbidden", failure.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Development")]
    public async Task NormalEnvironments_WithEmptyUpstreams_BootWithZeroRoutes(string env)
    {
        using var factory = _factory.WithWebHostBuilder(b => b.UseEnvironment(env));
        using var client = factory.CreateClient();
        using var res = await client.GetAsync("/v1/tenants");
        Assert.Equal(HttpStatusCode.NotFound, res.StatusCode);
    }

    [Fact]
    public void ConflictingClusterBetweenUpstreamsAndLegacyReverseProxy_IsRejectedInGatewayTests()
    {
        using var factory = _factory.WithWebHostBuilder(b =>
            b.ConfigureAppConfiguration((_, cfg) =>
                cfg.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["Gateway:Upstreams:platform"] = _upstreamUrls["platform"],
                    ["ReverseProxy:Clusters:platform:Destinations:one:Address"] = _upstreamUrls["platform"]
                })));

        var failure = Assert.ThrowsAny<Exception>(() => { using var _ = factory.CreateClient(); });
        Assert.Contains("Conflicting cluster configuration", failure.ToString(), StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("GET", "/v1/patients/not-a-guid")]
    [InlineData("GET", "/v1/clinical-records/admin")]
    [InlineData("GET", "/v1/appointments/export")]
    [InlineData("GET", "/v1/documents/list")]
    [InlineData("GET", "/v1/documents/not-a-guid/content")]
    [InlineData("PUT", "/v1/staff/me/role")]
    [InlineData("PUT", "/v1/encounters/not-a-guid/charge-sheet")]
    [InlineData("GET", "/v1/patients/..%2Finternal")]
    [InlineData("GET", "/v1/clinical-notes/open%2Fextra")]
    [InlineData("DELETE", "/v1/patients/11111111-1111-1111-1111-111111111111")]
    public async Task NonGuidEncodedAndInvalidMethodPaths_AreNotForwarded(string method, string path)
    {
        using var factory = WithUpstreams("identity", "platform", "clinical", "agenda", "billing", "documents");
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("ESPECIALISTA"));

        using var req = new HttpRequestMessage(new HttpMethod(method), path);
        using var res = await client.SendAsync(req);
        Assert.True(res.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed);
        Assert.Empty(_hitCounts);
    }

    [Fact]
    public async Task PlatformNonGuidPath_IsForwardedToOwnerForContractual400()
    {
        using var factory = WithUpstreams("platform");
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("SUPER_ADMIN", null));

        using var res = await client.GetAsync("/v1/tenants/not-a-guid");
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(1, _hitCounts.GetValueOrDefault("platform"));
    }

    [Theory]
    [InlineData("/v1/clinical-notes/open/")]
    [InlineData("/V1/CLINICAL-NOTES/OPEN")]
    public async Task TrailingSlashAndCaseInsensitivePath_FollowAspNetCoreRoutingSemantics(string path)
    {
        using var factory = WithUpstreams("clinical");
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("ESPECIALISTA"));

        using var res = await client.GetAsync(path);
        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(1, _hitCounts.GetValueOrDefault("clinical"));
    }

    public async Task DisposeAsync()
    {
        _factory?.Dispose();
        foreach (var app in _upstreams)
        {
            await app.DisposeAsync();
        }
    }
}
