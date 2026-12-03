using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.Options;
using Saas.Gateway.Authentication;
using Saas.Gateway.Authorization;
using Saas.Gateway.Errors;
using Saas.Gateway.Observability;
using Saas.Gateway.Routing;
using Saas.Gateway.TrafficControl;

var builder = WebApplication.CreateBuilder(args);

builder.WebHost.ConfigureKestrel(options =>
{
    options.Limits.MaxRequestHeadersTotalSize = 32 * 1024;
    options.Limits.MaxRequestBodySize = 1024 * 1024;
});
// Framework proxy diagnostics may include full URLs and exception details.
// Keep only sanitized request summaries from our own middleware.
builder.Logging.AddFilter("Yarp.ReverseProxy", LogLevel.None);
builder.Logging.AddFilter("Microsoft.AspNetCore", LogLevel.None);
builder.Logging.AddFilter("System.Net.Http", LogLevel.None);

builder.Services.AddGatewayAuthentication();
builder.Services.AddGatewayAuthorization();
builder.Services.AddGatewayTraffic();
builder.Services.AddSingleton<Yarp.ReverseProxy.Configuration.IProxyConfigProvider, GatewayUpstreamConfigProvider>();
var reverseProxy = builder.Services.AddReverseProxy();
if (builder.Environment.IsEnvironment("GatewayTests"))
{
    reverseProxy.LoadFromConfig(builder.Configuration.GetSection("ReverseProxy"));
}
reverseProxy
    .AddConfigFilter<GatewayRouteFilter>()
    .AddTransforms(GatewayResponseTransforms.Apply)
    .ConfigureHttpClient((_, handler) => handler.ActivityHeadersPropagator = new GatewayTracePropagator());

var app = builder.Build();

try
{
    _ = app.Services.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
        .Get(JwtBearerDefaults.AuthenticationScheme);
}
catch (InvalidOperationException)
{
    app.Logger.LogCritical("Gateway startup rejected: {Code}", "GATEWAY_JWT_CONFIGURATION_INVALID");
    throw;
}

app.UseMiddleware<GatewayTraceContext>();
app.UseMiddleware<GatewayRequestLog>();
app.UseGatewayProblems();
app.UseRouting();
app.UseCors();
app.UseAuthentication();
app.UseRateLimiter();
app.UseAuthorization();
app.UseRequestTimeouts();
app.Use(GatewayProblems.PropagateProxyTimeout);
app.Use(GatewayProblems.EnforceDeclaredLength);

app.MapGet("/health/live", () => Results.Ok(new
{
    status = "Healthy",
    service = "saas-gateway",
    scope = "process-only"
})).AllowAnonymous();

app.MapGet("/health/ready", () => Results.Ok(new
{
    status = "Healthy",
    service = "saas-gateway",
    scope = "process-only"
})).AllowAnonymous();

app.MapReverseProxy().RequireAuthorization(GatewayPolicies.Authenticated);

app.Run();

public partial class Program { }
