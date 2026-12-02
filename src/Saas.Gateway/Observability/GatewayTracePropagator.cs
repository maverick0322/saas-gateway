using System.Diagnostics;

namespace Saas.Gateway.Observability;

// The external caller can supply trace metadata. Forward only W3C traceparent,
// never arbitrary baggage or vendor state, across the service boundary.
public sealed class GatewayTracePropagator : DistributedContextPropagator
{
    private static readonly DistributedContextPropagator Default = CreateDefaultPropagator();

    public override IReadOnlyCollection<string> Fields => Default.Fields;

    public override void Inject(Activity? activity, object? carrier, PropagatorSetterCallback? setter)
    {
        if (activity?.IdFormat == ActivityIdFormat.W3C && activity.Id is string id)
            setter?.Invoke(carrier, "traceparent", id);
    }

    public override void ExtractTraceIdAndState(object? carrier, PropagatorGetterCallback? getter,
        out string? traceId, out string? traceState)
    {
        Default.ExtractTraceIdAndState(carrier, getter, out traceId, out _);
        traceState = null;
    }

    public override IEnumerable<KeyValuePair<string, string?>>? ExtractBaggage(
        object? carrier, PropagatorGetterCallback? getter) => null;
}
