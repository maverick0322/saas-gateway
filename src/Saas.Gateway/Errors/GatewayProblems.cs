using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Http.Timeouts;
using Yarp.ReverseProxy.Forwarder;
using Yarp.ReverseProxy.Model;

namespace Saas.Gateway.Errors;

public static class GatewayProblems
{
    internal static readonly object UnexpectedFailureKey = new();

    public static void UseGatewayProblems(this WebApplication app)
    {
        app.UseExceptionHandler(error => error.Run(async context =>
        {
            var failure = context.Features.Get<IExceptionHandlerFeature>()?.Error;
            if (failure is BadHttpRequestException badRequest)
                context.Response.StatusCode = badRequest.StatusCode;
            else
            {
                context.Items[UnexpectedFailureKey] = true;
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
            }
            await Write(context);
        }));
        app.UseStatusCodePages(context => Write(context.HttpContext));
    }

    // YARP 2.3 can handle the linked cancellation internally as HTTP 400.
    // Let the native timeout middleware distinguish deadline expiry from client disconnect.
    public static async Task PropagateProxyTimeout(HttpContext context, RequestDelegate next)
    {
        await next(context);

        if (context.Response.HasStarted || context.Response.StatusCode != StatusCodes.Status400BadRequest)
            return;

        var error = context.Features.Get<IForwarderErrorFeature>()?.Error;
        if (error is not (ForwarderError.RequestCanceled or ForwarderError.RequestBodyCanceled))
            return;

        var timeout = context.Features.Get<IHttpRequestTimeoutFeature>();
        if (timeout?.RequestTimeoutToken.IsCancellationRequested == true)
            context.RequestAborted.ThrowIfCancellationRequested();
    }

    public static async Task EnforceDeclaredLength(HttpContext context, RequestDelegate next)
    {
        var route = context.GetEndpoint()?.Metadata.GetMetadata<RouteModel>();
        if (route?.Config.MaxRequestBodySize is long max && context.Request.ContentLength > max)
        {
            context.Response.StatusCode = StatusCodes.Status413PayloadTooLarge;
            return;
        }
        await next(context);
    }

    private static Task Write(HttpContext context)
    {
        int status = context.Response.StatusCode;
        string code = status switch
        {
            400 => "GATEWAY_BAD_REQUEST",
            401 => "GATEWAY_UNAUTHORIZED",
            403 => "GATEWAY_FORBIDDEN",
            404 => "GATEWAY_ROUTE_NOT_FOUND",
            405 => "GATEWAY_METHOD_NOT_ALLOWED",
            413 => "GATEWAY_PAYLOAD_TOO_LARGE",
            429 => "GATEWAY_RATE_LIMITED",
            502 => "GATEWAY_BAD_GATEWAY",
            503 => "GATEWAY_UNAVAILABLE",
            504 => "GATEWAY_TIMEOUT",
            _ => "GATEWAY_REQUEST_FAILED"
        };
        return Results.Problem(statusCode: status, title: "Gateway request failed",
            type: "urn:vital:gateway:" + code.ToLowerInvariant(),
            extensions: new Dictionary<string, object?>
            {
                ["code"] = code,
                ["traceId"] = Activity.Current?.TraceId.ToString() ?? context.TraceIdentifier
            }).ExecuteAsync(context);
    }
}
