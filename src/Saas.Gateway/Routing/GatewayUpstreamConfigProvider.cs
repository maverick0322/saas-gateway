using Microsoft.Extensions.Primitives;
using Yarp.ReverseProxy.Configuration;

namespace Saas.Gateway.Routing;

public sealed class GatewayUpstreamConfigProvider : IProxyConfigProvider, IDisposable
{
    private readonly CancellationTokenSource _cts = new();
    private readonly InMemoryProxyConfig _config;

    public GatewayUpstreamConfigProvider(IConfiguration configuration, IHostEnvironment environment)
    {
        var upstreamClusters = new HashSet<string>(StringComparer.Ordinal);
        var routes = new List<RouteConfig>();
        var clusters = new List<ClusterConfig>();

        foreach (var child in configuration.GetSection("Gateway:Upstreams").GetChildren())
        {
            if (string.IsNullOrWhiteSpace(child.Value))
            {
                continue;
            }

            if (!GatewayRouteCatalog.ApprovedClusters.Contains(child.Key))
            {
                throw new InvalidOperationException("Unknown gateway upstream cluster.");
            }

            if (!GatewayRouteFilter.IsOrigin(child.Value))
            {
                throw new InvalidOperationException("Gateway destinations must be explicit HTTP(S) origins.");
            }

            upstreamClusters.Add(child.Key);
            clusters.Add(CreateCluster(child.Key, child.Value));
            routes.AddRange(GatewayRouteCatalog.GetRoutesForCluster(child.Key).Select(CreateRoute));
        }

        ValidateNoResidualReverseProxyConfig(configuration, environment, upstreamClusters);
        _config = new InMemoryProxyConfig(routes, clusters, new CancellationChangeToken(_cts.Token));
    }

    private static void ValidateNoResidualReverseProxyConfig(
        IConfiguration configuration,
        IHostEnvironment environment,
        HashSet<string> upstreamClusters)
    {
        var legacyRoutes = configuration.GetSection("ReverseProxy:Routes").GetChildren().ToArray();
        var legacyClusters = configuration.GetSection("ReverseProxy:Clusters").GetChildren().ToArray();

        if (!environment.IsEnvironment("GatewayTests"))
        {
            if (legacyRoutes.Length > 0 || legacyClusters.Length > 0)
            {
                throw new InvalidOperationException(
                    "Direct ReverseProxy configuration is forbidden outside GatewayTests; configure Gateway:Upstreams instead.");
            }
            return;
        }

        if (legacyClusters.Any(c => upstreamClusters.Contains(c.Key)))
        {
            throw new InvalidOperationException(
                "Conflicting cluster configuration between Gateway:Upstreams and ReverseProxy.");
        }
    }

    public IProxyConfig GetConfig() => _config;

    public void Dispose() => _cts.Dispose();

    private static ClusterConfig CreateCluster(string clusterId, string address) =>
        new()
        {
            ClusterId = clusterId,
            Destinations = new Dictionary<string, DestinationConfig>(StringComparer.OrdinalIgnoreCase)
            {
                ["primary"] = new DestinationConfig { Address = address }
            }
        };

    private static RouteConfig CreateRoute(GatewayRouteSpec spec) =>
        new()
        {
            RouteId = spec.RouteId,
            ClusterId = spec.ClusterId,
            AuthorizationPolicy = spec.Policy,
            Match = new RouteMatch
            {
                Path = spec.Path,
                Methods = [spec.Method]
            }
        };

    private sealed class InMemoryProxyConfig(
        IReadOnlyList<RouteConfig> routes,
        IReadOnlyList<ClusterConfig> clusters,
        IChangeToken changeToken) : IProxyConfig
    {
        public IReadOnlyList<RouteConfig> Routes { get; } = routes;
        public IReadOnlyList<ClusterConfig> Clusters { get; } = clusters;
        public IChangeToken ChangeToken { get; } = changeToken;
    }
}
