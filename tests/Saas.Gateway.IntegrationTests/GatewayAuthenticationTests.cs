using System.Net;
using System.Net.Http.Headers;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Xunit;

namespace Saas.Gateway.IntegrationTests;

public sealed class GatewayAuthenticationTests : IAsyncLifetime
{
    private WebApplication _upstream = null!;
    private GatewayTestFactory _factory = null!;
    private HttpClient _client = null!;
    private int _forwarded;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        _upstream = builder.Build();
        _upstream.MapGet("/probe/{policy}", () =>
        {
            Interlocked.Increment(ref _forwarded);
            return Results.Ok();
        });
        await _upstream.StartAsync();
        _factory = new GatewayTestFactory { Destination = _upstream.Urls.Single() + "/" };
        _client = _factory.CreateClient();
    }

    [Theory]
    [InlineData("authenticated", "ADMIN_CLINICA", GatewayTestFactory.ClinicId)]
    [InlineData("authenticated", "SUPER_ADMIN", null)]
    [InlineData("platform", "SUPER_ADMIN", null)]
    [InlineData("clinic", "ADMIN_CLINICA", GatewayTestFactory.ClinicId)]
    [InlineData("clinic", "ESPECIALISTA", GatewayTestFactory.ClinicId)]
    [InlineData("clinic", "AUXILIAR", GatewayTestFactory.ClinicId)]
    public async Task ValidIdentity_ReachesUpstream(string route, string role, string? tenant)
    {
        using var response = await Send(route, _factory.MintToken(role, tenant));
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, Volatile.Read(ref _forwarded));
    }

    [Theory]
    [InlineData("platform", "ADMIN_CLINICA", GatewayTestFactory.ClinicId)]
    [InlineData("clinic", "SUPER_ADMIN", null)]
    public async Task WrongRole_IsForbidden(string route, string role, string? tenant)
    {
        using var response = await Send(route, _factory.MintToken(role, tenant));
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(0, Volatile.Read(ref _forwarded));
    }

    [Theory]
    [InlineData("expired")]
    [InlineData("future")]
    [InlineData("wrong-key")]
    [InlineData("issuer")]
    [InlineData("audience")]
    [InlineData("hs256")]
    [InlineData("unsigned")]
    [InlineData("missing-sub")]
    [InlineData("duplicate-role")]
    public async Task InvalidToken_IsUnauthorized(string fault)
    {
        using var response = await Send("authenticated", _factory.MintToken(fault: fault));
        AssertUnauthorized(response);
    }

    [Theory]
    [InlineData("SUPER_ADMIN", GatewayTestFactory.ClinicId)]
    [InlineData("ADMIN_CLINICA", null)]
    [InlineData("ESPECIALISTA", "invalid")]
    [InlineData("AUXILIAR", "00000000-0000-0000-0000-000000000000")]
    [InlineData("UNKNOWN_ROLE", GatewayTestFactory.ClinicId)]
    public async Task InvalidContext_IsUnauthorized(string role, string? tenant)
    {
        using var response = await Send("authenticated", _factory.MintToken(role, tenant));
        AssertUnauthorized(response);
    }

    [Fact]
    public async Task MissingToken_IsUnauthorized()
    {
        using var response = await Send("authenticated", null);
        AssertUnauthorized(response);
    }

    [Fact]
    public async Task ExplicitAnonymousRoute_ReachesUpstreamWithoutJwt()
    {
        using var response = await Send("anonymous", null);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(1, Volatile.Read(ref _forwarded));
    }

    private async Task<HttpResponseMessage> Send(string route, string? token)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, $"/probe/{route}");
        if (token is not null) request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await _client.SendAsync(request);
    }

    private void AssertUnauthorized(HttpResponseMessage response)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Contains(response.Headers.WwwAuthenticate, value => value.Scheme == "Bearer");
        Assert.Equal(0, Volatile.Read(ref _forwarded));
    }

    public async Task DisposeAsync()
    {
        _client?.Dispose();
        _factory?.Dispose();
        if (_upstream is not null) await _upstream.DisposeAsync();
    }
}
