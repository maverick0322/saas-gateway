using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Saas.Gateway.IntegrationTests;

public sealed class GatewayTrafficTests : IAsyncLifetime
{
    private WebApplication _upstream = null!;
    private GatewayTestFactory _factory = null!;
    private int _forwarded;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _upstream = builder.Build();
        _upstream.MapMethods("/probe/{policy}", ["GET", "POST"], async Task<IResult> (HttpContext context) =>
        {
            Interlocked.Increment(ref _forwarded);
            if (context.Request.Path == "/probe/slow")
                await Task.Delay(TimeSpan.FromSeconds(10), context.RequestAborted);
            if (context.Request.Query.ContainsKey("conflict"))
            {
                context.Response.Headers["X-Tenant-Version"] = "synthetic-version";
                return Results.Problem(statusCode: 409, title: "Upstream conflict",
                    extensions: new Dictionary<string, object?> { ["code"] = "CONCURRENCY_CONFLICT" });
            }
            if (context.Request.Query.ContainsKey("badRequest"))
                return Results.Problem(statusCode: 400, title: "Upstream bad request",
                    extensions: new Dictionary<string, object?> { ["code"] = "UPSTREAM_BAD_REQUEST" });
            if (context.Request.Query.ContainsKey("empty")) return Results.NotFound();
            context.Response.Headers["Access-Control-Allow-Origin"] = "*";
            context.Response.Headers["Location"] = "/v1/tenants/synthetic";
            return Results.Json(new
            {
                authorization = context.Request.Headers.Authorization.ToString(),
                version = context.Request.Headers["X-Expected-Tenant-Version"].ToString(),
                traceparent = context.Request.Headers["traceparent"].ToString(),
                traceMetadataLeaked = context.Request.Headers.Keys.Any(key => key.Equals("baggage", StringComparison.OrdinalIgnoreCase)
                    || key.Equals("Correlation-Context", StringComparison.OrdinalIgnoreCase)
                    || key.Equals("tracestate", StringComparison.OrdinalIgnoreCase)),
                leaked = context.Request.Headers.Keys.Any(key => key.StartsWith("X-Internal-", StringComparison.OrdinalIgnoreCase)
                    || key.StartsWith("X-Forwarded-", StringComparison.OrdinalIgnoreCase)
                    || key.Equals("X-Tenant-Id", StringComparison.OrdinalIgnoreCase)
                    || key.Equals("X-Role", StringComparison.OrdinalIgnoreCase)
                    || key.Equals("Forwarded", StringComparison.OrdinalIgnoreCase))
            });
        });
        _upstream.MapGet("/v1/tenants", () =>
        {
            Interlocked.Increment(ref _forwarded);
            return Results.Ok(new { synthetic = true });
        });
        await _upstream.StartAsync();
        _factory = new GatewayTestFactory { Destination = _upstream.Urls.Single() + "/" };
    }

    private WebApplicationFactory<Program> Configure(params (string Key, string Value)[] changes) =>
        _factory.WithWebHostBuilder(builder => builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(changes.ToDictionary(pair => pair.Key, pair => (string?)pair.Value))));

    [Fact]
    public async Task Headers_AreFilteredAndContractPreserved()
    {
        using var client = _factory.CreateClient();
        string token = _factory.MintToken();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/probe/authenticated");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Add("X-Expected-Tenant-Version", "expected-version");
        request.Headers.Add("X-Tenant-Id", "forged");
        request.Headers.Add("X-Role", "SUPER_ADMIN");
        request.Headers.Add("X-Internal-Service-Key", "forged");
        request.Headers.Add("X-Forwarded-For", "203.0.113.1");
        request.Headers.Add("Forwarded", "for=203.0.113.1");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.True(json.RootElement.GetProperty("authorization").GetString() == "Bearer " + token, "Bearer was not preserved.");
        Assert.Equal("expected-version", json.RootElement.GetProperty("version").GetString());
        Assert.False(json.RootElement.GetProperty("leaked").GetBoolean());
        Assert.Equal("/v1/tenants/synthetic", response.Headers.Location?.OriginalString);
        Assert.False(response.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task UpstreamConflict_IsPreserved()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync("/probe/anonymous?conflict=1");
        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("synthetic-version", response.Headers.GetValues("X-Tenant-Version").Single());
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("CONCURRENCY_CONFLICT", json.RootElement.GetProperty("code").GetString());
    }

    [Fact]
    public async Task EmptyUpstream404_IsNotReplaced()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync("/probe/anonymous?empty=1");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("", await response.Content.ReadAsStringAsync());
    }

    [Fact]
    public async Task Unauthorized_UsesOwnProblemDetailsAndChallenge()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync("/probe/authenticated");
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(response.Headers.WwwAuthenticate, value => value.Scheme == "Bearer");
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("GATEWAY_UNAUTHORIZED", json.RootElement.GetProperty("code").GetString());
        Assert.Equal(0, Volatile.Read(ref _forwarded));
    }

    [Theory]
    [InlineData("https://frontend.example.test", true)]
    [InlineData("https://unapproved.example.test", false)]
    public async Task CorsPreflight_DoesNotRequireJwt(string origin, bool allowed)
    {
        using var factory = Configure(("Traffic:AllowedOrigins:0", "https://frontend.example.test"));
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Options, "/probe/authenticated");
        request.Headers.Add("Origin", origin);
        request.Headers.Add("Access-Control-Request-Method", "GET");
        request.Headers.Add("Access-Control-Request-Headers", "authorization");
        using var response = await client.SendAsync(request);
        Assert.Equal(allowed, response.Headers.Contains("Access-Control-Allow-Origin"));
        if (allowed) Assert.Equal(origin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
        Assert.Equal(0, Volatile.Read(ref _forwarded));
    }

    [Fact]
    public async Task CorsActualResponse_UsesGatewayOrigin()
    {
        const string origin = "https://frontend.example.test";
        using var factory = Configure(("Traffic:AllowedOrigins:0", origin));
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/probe/anonymous");
        request.Headers.Add("Origin", origin);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(origin, response.Headers.GetValues("Access-Control-Allow-Origin").Single());
    }

    [Fact]
    public async Task TraceMetadata_IsFilteredAtProxyBoundary()
    {
        using var client = _factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Get, "/probe/anonymous");
        const string traceId = "4bf92f3577b34da6a3ce929d0e0e4736";
        request.Headers.TryAddWithoutValidation("traceparent", "00-" + traceId + "-00f067aa0ba902b7-01");
        request.Headers.TryAddWithoutValidation("tracestate", "vendor=synthetic");
        request.Headers.TryAddWithoutValidation("baggage", "synthetic=must-not-forward");
        request.Headers.TryAddWithoutValidation("Correlation-Context", "synthetic=must-not-forward");
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.False(json.RootElement.GetProperty("traceMetadataLeaked").GetBoolean());
        var forwarded = json.RootElement.GetProperty("traceparent").GetString();
        Assert.True(System.Diagnostics.ActivityContext.TryParse(forwarded, null, out var parsed));
        Assert.Equal(traceId, parsed.TraceId.ToString());
    }

    [Fact]
    public async Task UnavailableDestination_ReturnsGatewayProblem()
    {
        await _upstream.StopAsync();
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync("/probe/anonymous");
        Assert.Equal(HttpStatusCode.BadGateway, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("GATEWAY_BAD_GATEWAY", json.RootElement.GetProperty("code").GetString());
        Assert.Equal(0, Volatile.Read(ref _forwarded));
        using var health = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, health.StatusCode);
    }

    [Fact]
    public async Task SessionRateLimit_IgnoresForgedIp()
    {
        using var factory = Configure(("Traffic:SessionPerMinute", "1"));
        using var client = factory.CreateClient();
        using var first = await client.GetAsync("/probe/anonymous");
        using var request = new HttpRequestMessage(HttpMethod.Get, "/probe/anonymous");
        request.Headers.Add("X-Forwarded-For", "203.0.113.8");
        using var second = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
        Assert.True(second.Headers.Contains("Retry-After"));
        Assert.Equal(1, Volatile.Read(ref _forwarded));
    }

    [Fact]
    public async Task AuthenticatedRateLimit_UsesIdentity()
    {
        using var factory = Configure(("Traffic:IdentityPerMinute", "1"));
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken());
        using var first = await client.GetAsync("/probe/authenticated");
        using var second = await client.GetAsync("/probe/clinic");
        Assert.Equal(HttpStatusCode.OK, first.StatusCode);
        Assert.Equal(HttpStatusCode.TooManyRequests, second.StatusCode);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken());
        using var third = await client.GetAsync("/probe/clinic");
        Assert.Equal(HttpStatusCode.OK, third.StatusCode);
        Assert.Equal(2, Volatile.Read(ref _forwarded));
    }

    [Fact]
    public async Task OversizedDeclaredBody_IsRejectedBeforeForwarding()
    {
        using var factory = Configure(("ReverseProxy:Routes:anonymous:Match:Methods:0", "POST"));
        using var client = factory.CreateClient();
        using var body = new ByteArrayContent(new byte[32 * 1024 + 1]);
        using var response = await client.PostAsync("/probe/anonymous", body);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal(0, Volatile.Read(ref _forwarded));
    }

    [Fact]
    public async Task UnlistedMethodAndPath_AreNotProxied()
    {
        using var client = _factory.CreateClient();
        using var response = await client.PostAsync("/probe/anonymous", null);
        Assert.True(response.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.MethodNotAllowed);
        using var internalResponse = await client.GetAsync("/internal/provisioning");
        Assert.Equal(HttpStatusCode.NotFound, internalResponse.StatusCode);
        Assert.Equal(0, Volatile.Read(ref _forwarded));
    }

    [Fact]
    public async Task UpstreamBadRequest_IsPreserved()
    {
        using var client = _factory.CreateClient();
        using var response = await client.GetAsync("/probe/anonymous?badRequest=1");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        Assert.Equal("UPSTREAM_BAD_REQUEST", json.RootElement.GetProperty("code").GetString());
        Assert.Equal(1, Volatile.Read(ref _forwarded));
    }

    [Fact]
    public async Task Timeout_DoesNotRetryMutation()
    {
        using var factory = Configure(("ReverseProxy:Routes:anonymous:Match:Methods:0", "POST"),
            ("ReverseProxy:Routes:anonymous:Match:Path", "/probe/slow"), ("Traffic:NormalSeconds", "1"));
        using var client = factory.CreateClient();
        using var response = await client.PostAsync("/probe/slow", new StringContent("synthetic"));
        Assert.Equal(HttpStatusCode.GatewayTimeout, response.StatusCode);
        Assert.Equal(1, Volatile.Read(ref _forwarded));
    }

    [Fact]
    public async Task ApprovedPlatformRoute_RequiresGlobalAccount()
    {
        using var factory = Configure(
            ("ReverseProxy:Clusters:platform:Destinations:one:Address", _upstream.Urls.Single() + "/"),
            ("ReverseProxy:Routes:tenants:ClusterId", "platform"),
            ("ReverseProxy:Routes:tenants:Match:Path", "/v1/tenants"),
            ("ReverseProxy:Routes:tenants:Match:Methods:0", "GET"),
            ("ReverseProxy:Routes:tenants:AuthorizationPolicy", "PlatformAdmin"));
        using var client = factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken());
        using var denied = await client.GetAsync("/v1/tenants");
        Assert.Equal(HttpStatusCode.Forbidden, denied.StatusCode);
        Assert.Equal(0, Volatile.Read(ref _forwarded));
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("SUPER_ADMIN", null));
        using var allowed = await client.GetAsync("/v1/tenants");
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        Assert.Equal(1, Volatile.Read(ref _forwarded));
    }

    [Theory]
    [InlineData("ReverseProxy:Routes:anonymous:Match:Path", "/{**rest}")]
    [InlineData("ReverseProxy:Routes:anonymous:Match:Path", "/internal/provisioning")]
    [InlineData("ReverseProxy:Routes:anonymous:AuthorizationPolicy", "")]
    [InlineData("ReverseProxy:Clusters:test:HttpClient:DangerousAcceptAnyServerCertificate", "true")]
    public void UnsafeRouteConfiguration_IsRejected(string key, string value)
    {
        using var factory = Configure((key, value));
        Assert.ThrowsAny<Exception>(() => { using var client = factory.CreateClient(); });
    }

    public async Task DisposeAsync()
    {
        _factory?.Dispose();
        if (_upstream is not null) await _upstream.DisposeAsync();
    }
}
