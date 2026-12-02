using System.Diagnostics;
using Saas.Gateway.Observability;
using Xunit;

namespace Saas.Gateway.UnitTests;

public sealed class GatewayTracePropagatorTests
{
    [Fact]
    public void Inject_PropagatesOnlyW3CTraceparent()
    {
        using var activity = new Activity("synthetic").SetIdFormat(ActivityIdFormat.W3C);
        activity.Start();
        activity.AddBaggage("synthetic-sensitive", "must-not-forward");
        activity.TraceStateString = "vendor=synthetic";
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        new GatewayTracePropagator().Inject(activity, headers,
            (_, name, value) => headers[name] = value);
        Assert.Single(headers);
        Assert.Equal(activity.Id, headers["traceparent"]);
    }
}
