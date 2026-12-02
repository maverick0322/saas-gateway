using System.Diagnostics;
using Yarp.ReverseProxy.Model;
using Yarp.ReverseProxy.Forwarder;
using Saas.Gateway.Errors;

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
        var error = context.Features.Get<IForwarderErrorFeature>()?.Error.ToString();
        var code = context.Items.ContainsKey(GatewayProblems.UnexpectedFailureKey)
            ? "GATEWAY_UNEXPECTED_FAILURE" : error ?? (status >= 500 ? "HTTP_" + status : "none");
        logger.Log(severity,
            "Gateway {Method} {RouteId} {ClusterId} returned {StatusCode} in {ElapsedMs} ms; code {FailureCode}; trace {TraceId}",
            context.Request.Method, route?.RouteId ?? "unmatched", route?.ClusterId ?? "none", status,
            Stopwatch.GetElapsedTime(start).TotalMilliseconds, code,
            Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier);
    }
}
