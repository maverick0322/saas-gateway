using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Xunit;

namespace Saas.Gateway.IntegrationTests;

public sealed class GatewayBootstrapTests
    : IClassFixture<WebApplicationFactory<Program>>
{
    private readonly WebApplicationFactory<Program> _factory;

    public GatewayBootstrapTests(
        WebApplicationFactory<Program> factory)
    {
        _factory = factory;
    }

    [Theory]
    [InlineData("/health/live")]
    [InlineData("/health/ready")]
    public async Task HealthEndpoint_ReturnsHealthy(
        string path)
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(path);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var payload =
            await response.Content.ReadFromJsonAsync<JsonElement>();

        Assert.Equal(
            "Healthy",
            payload.GetProperty("status").GetString());

        Assert.Equal(
            "saas-gateway",
            payload.GetProperty("service").GetString());

        Assert.Equal(
            "process-only",
            payload.GetProperty("scope").GetString());
    }

    [Theory]
    [InlineData("/")]
    [InlineData("/v1/tenants")]
    [InlineData("/internal/provisioning")]
    public async Task UnconfiguredRoute_ReturnsNotFound(
        string path)
    {
        using var client = _factory.CreateClient();

        using var response = await client.GetAsync(path);

        Assert.Equal(
            HttpStatusCode.NotFound,
            response.StatusCode);
    }
}
