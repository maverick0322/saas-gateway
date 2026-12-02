using System.Diagnostics;

namespace Saas.Gateway.Observability;

public sealed class GatewayTraceContext(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context)
    {
        if (Activity.Current is { IdFormat: ActivityIdFormat.W3C })
        {
            await next(context);
            return;
        }

        using var activity = new Activity("Saas.Gateway.Request")
            .SetIdFormat(ActivityIdFormat.W3C);

        var values = context.Request.Headers["traceparent"];

        if (values.Count == 1 &&
            ActivityContext.TryParse(values[0], null, out _))
        {
            activity.SetParentId(values[0]!);
        }

        activity.Start();

        await next(context);
    }
}
