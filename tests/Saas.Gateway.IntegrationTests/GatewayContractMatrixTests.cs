using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Saas.Gateway.Routing;
using Saas.Gateway.Tenancy;
using Xunit;

namespace Saas.Gateway.IntegrationTests;

public sealed class GatewayContractMatrixTests : IAsyncLifetime
{
    private readonly List<WebApplication> _upstreams = [];
    private readonly Dictionary<string, string> _upstreamUrls = new(StringComparer.Ordinal);
    private GatewayTestFactory _factory = null!;
    private WebApplicationFactory<Program> _configured = null!;
    private HttpClient _client = null!;
    private int _forwardedCount;

    public async Task InitializeAsync()
    {
        foreach (var cluster in new[] { "identity", "platform", "clinical", "agenda", "billing", "documents", "bi", "prescription" })
        {
            var app = await StartUpstreamAsync(cluster);
            _upstreams.Add(app);
            _upstreamUrls[cluster] = app.Urls.Single() + "/";
        }

        _factory = new GatewayTestFactory();
        var settings = _upstreamUrls.ToDictionary(
            kv => $"Gateway:Upstreams:{kv.Key}",
            kv => (string?)kv.Value);
        settings["Traffic:SessionPerMinute"] = "10000";
        settings["Traffic:IdentityPerMinute"] = "10000";
        settings["Traffic:DocumentUploadPerMinute"] = "10000";

        _configured = _factory.WithWebHostBuilder(b =>
            b.ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(settings)));
        _client = _configured.CreateClient();
    }

    private async Task<WebApplication> StartUpstreamAsync(string cluster)
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        var app = builder.Build();
        app.Map("/{**catchAll}", async Task<IResult> (HttpContext context) =>
        {
            Interlocked.Increment(ref _forwardedCount);
            if (cluster == "prescription" && context.Request.Headers.Accept == "text/html")
            {
                context.Response.Headers.CacheControl = "private, no-store";
                return Results.Content("<html><body>Receta sintética</body></html>", "text/html", Encoding.UTF8);
            }

            using var reader = new StreamReader(context.Request.Body);
            var body = await reader.ReadToEndAsync();
            return Results.Json(new
            {
                cluster,
                method = context.Request.Method,
                path = context.Request.Path.Value,
                query = context.Request.QueryString.Value,
                authorization = context.Request.Headers.Authorization.ToString(),
                expectedVersion = context.Request.Headers["X-Expected-Tenant-Version"].ToString(),
                body,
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

    [Fact]
    public void IndependentContractReference_MatchesCatalogOneToOne()
    {
        Assert.Equal(110, GatewayContractExpectations.All.Count);
        var expected = GatewayContractExpectations.All
            .Select(e => $"{e.Cluster}:{e.Method} {e.Template}")
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();
        var actual = GatewayRouteCatalog.AllRoutes
            .Select(r => $"{r.ClusterId}:{r.Method} {r.Path}")
            .OrderBy(x => x, StringComparer.Ordinal)
            .ToArray();
        Assert.Equal(expected, actual);
    }

    public static IEnumerable<object[]> AllContractOperations() =>
        GatewayContractExpectations.All.Select(e => new object[] { e });

    [Fact]
    public async Task PrescriptionHtml_PreservesContentAndCacheHeaders_AndPreparationIsPrivate()
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/v1/prescriptions/{Guid.NewGuid():D}/html");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken(TenantContext.Specialist));
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("text/html"));
        using var response = await _client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("text/html", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Contains("Receta sintética", await response.Content.ReadAsStringAsync(), StringComparison.Ordinal);

        var forwarded = Volatile.Read(ref _forwardedCount);
        using var preparation = new HttpRequestMessage(
            HttpMethod.Post, "/vital.tenant_preparation.v1.TenantPreparationService/EnsureTenantReady");
        preparation.Headers.Authorization = request.Headers.Authorization;
        using var rejected = await _client.SendAsync(preparation);
        Assert.Equal(HttpStatusCode.NotFound, rejected.StatusCode);
        Assert.Equal(forwarded, Volatile.Read(ref _forwardedCount));
    }

    [Theory]
    [MemberData(nameof(AllContractOperations))]
    public async Task AllPublicOperations_EnforceRolePerimeterAndPreserveContractVerbatim(ContractExpectation spec)
    {
        var resourceId = Guid.NewGuid();
        var path = spec.MaterializePath(resourceId);
        var query = spec.SampleQuery ?? string.Empty;
        var url = path + query;

        await AssertActor(spec, url, path, query, actor: null, token: null);
        await AssertActor(spec, url, path, query, TenantContext.SuperAdmin, _factory.MintToken(TenantContext.SuperAdmin, null));
        await AssertActor(spec, url, path, query, TenantContext.ClinicAdmin, _factory.MintToken(TenantContext.ClinicAdmin));
        await AssertActor(spec, url, path, query, TenantContext.Specialist, _factory.MintToken(TenantContext.Specialist));
        await AssertActor(spec, url, path, query, TenantContext.Auxiliary, _factory.MintToken(TenantContext.Auxiliary));
    }

    private async Task AssertActor(ContractExpectation spec, string url, string expectedPath,
        string expectedQuery, string? actor, string? token)
    {
        bool allowed = actor is null ? spec.IsAnonymous : spec.AllowedRoles.Contains(actor, StringComparer.Ordinal);
        int before = Volatile.Read(ref _forwardedCount);

        using var req = new HttpRequestMessage(new HttpMethod(spec.Method), url);
        if (token is not null)
        {
            req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }
        req.Headers.Add("X-Expected-Tenant-Version", "v-expected");
        req.Headers.Add("X-Tenant-Id", "forged-tenant");
        req.Headers.Add("X-User-Id", "forged-user");
        req.Headers.Add("X-Role", "SUPER_ADMIN");
        req.Headers.Add("X-Internal-Service-Key", "forged-key");
        if (spec.SampleBody is not null)
        {
            req.Content = new StringContent(spec.SampleBody, Encoding.UTF8, "application/json");
        }

        using var res = await _client.SendAsync(req);

        if (!allowed)
        {
            var expectedDeny = actor is null ? HttpStatusCode.Unauthorized : HttpStatusCode.Forbidden;
            Assert.Equal(expectedDeny, res.StatusCode);
            Assert.Equal(before, Volatile.Read(ref _forwardedCount));
            return;
        }

        Assert.Equal(HttpStatusCode.OK, res.StatusCode);
        Assert.Equal(before + 1, Volatile.Read(ref _forwardedCount));

        using var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync());
        Assert.Equal(spec.Cluster, doc.RootElement.GetProperty("cluster").GetString());
        Assert.Equal(spec.Method, doc.RootElement.GetProperty("method").GetString());
        Assert.Equal(expectedPath, doc.RootElement.GetProperty("path").GetString());
        Assert.Equal(expectedQuery, doc.RootElement.GetProperty("query").GetString());
        Assert.Equal("v-expected", doc.RootElement.GetProperty("expectedVersion").GetString());
        Assert.False(doc.RootElement.GetProperty("forgedLeaked").GetBoolean());
        Assert.Equal(token is not null ? "Bearer " + token : string.Empty,
            doc.RootElement.GetProperty("authorization").GetString());
        if (spec.SampleBody is not null)
        {
            Assert.Equal(spec.SampleBody, doc.RootElement.GetProperty("body").GetString());
        }
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        _configured?.Dispose();
        _factory?.Dispose();
        foreach (var app in _upstreams)
        {
            await app.DisposeAsync();
        }
    }
}
