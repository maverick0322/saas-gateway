var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddReverseProxy()
    .LoadFromConfig(
        builder.Configuration.GetSection("ReverseProxy"));

var app = builder.Build();

app.MapGet("/health/live", () => Results.Ok(new
{
    status = "Healthy",
    service = "saas-gateway",
    scope = "process-only"
}));

app.MapGet("/health/ready", () => Results.Ok(new
{
    status = "Healthy",
    service = "saas-gateway",
    scope = "process-only"
}));

app.MapReverseProxy();

app.Run();

public partial class Program { }
