using Microsoft.AspNetCore.Diagnostics;
using Yarp.ReverseProxy.Transforms;
using Yarp.ReverseProxy.Transforms.Builder;

namespace Saas.Gateway.Routing;

public static class GatewayResponseTransforms
{
    public static void Apply(TransformBuilderContext builder)
    {
        builder.AddResponseTransform(context =>
        {
            if (context.ProxyResponse is null) return ValueTask.CompletedTask;
            var response = context.HttpContext.Response;
            // Do not let StatusCodePages rewrite even an empty upstream error.
            var pages = context.HttpContext.Features.Get<IStatusCodePagesFeature>();
            if (pages is not null) pages.Enabled = false;
            foreach (var name in response.Headers.Keys.Where(IsForbiddenResponseHeader).ToArray())
                response.Headers.Remove(name);
            NormalizeLocation(context);
            return ValueTask.CompletedTask;
        });
    }

    private static bool IsForbiddenResponseHeader(string name) =>
        name.StartsWith("Access-Control-", StringComparison.OrdinalIgnoreCase)
        || name.Equals("Set-Cookie", StringComparison.OrdinalIgnoreCase);

    private static void NormalizeLocation(ResponseTransformContext context)
    {
        var headers = context.HttpContext.Response.Headers;
        if (!headers.TryGetValue("Location", out var values)) return;
        if (values.Count == 1 && IsSafeRelative(values[0])) return;

        var location = context.ProxyResponse?.Headers.Location;
        var destination = context.ProxyResponse?.RequestMessage?.RequestUri;
        if (location is { IsAbsoluteUri: true } && destination is not null &&
            location.Scheme == destination.Scheme && location.Authority == destination.Authority &&
            IsSafeRelative(location.PathAndQuery + location.Fragment))
        {
            headers["Location"] = location.PathAndQuery + location.Fragment;
            return;
        }
        // There is no approved external redirect contract in this increment.
        headers.Remove("Location");
    }

    private static bool IsSafeRelative(string? value) => !string.IsNullOrEmpty(value)
        && value.StartsWith('/') && !value.StartsWith("//", StringComparison.Ordinal)
        && !value.Contains('\\');
}
