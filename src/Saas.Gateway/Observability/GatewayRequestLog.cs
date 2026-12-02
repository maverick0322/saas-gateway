using System.Diagnostics;
using Yarp.ReverseProxy.Model;

namespace Saas.Gateway.Observability;

public sealed class GatewayRequestLog(RequestDelegate next, ILogger<GatewayRequestLog> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        long start = Stopwatch.GetTimestamp();
        try
        {
            await next(context);
        }
        finally
        {
            if (!context.RequestAborted.IsCancellationRequested)
                LogResult(context, start);
        }
    }

    private void LogResult(HttpContext context, long start)
    {
        var route = context.GetEndpoint()?.Metadata.GetMetadata<RouteModel>()?.Config;
        if (route is null && context.Response.StatusCode < 400) return;
        int status = context.Response.StatusCode;
        var severity = status >= 500 ? LogLevel.Error : LogLevel.Information;
        logger.Log(severity,
            "Gateway {Method} {RouteId} {ClusterId} returned {StatusCode} in {ElapsedMs} ms; trace {TraceId}",
            context.Request.Method, route?.RouteId ?? "unmatched", route?.ClusterId ?? "none", status,
            Stopwatch.GetElapsedTime(start).TotalMilliseconds,
            Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier);
    }
}
