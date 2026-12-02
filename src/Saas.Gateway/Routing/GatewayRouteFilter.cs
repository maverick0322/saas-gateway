using Saas.Gateway.Authorization;
using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Forwarder;

namespace Saas.Gateway.Routing;

// The reviewed external contract is an allowlist, not a catch-all prefix.
public sealed class GatewayRouteFilter(IHostEnvironment environment, IConfiguration configuration)
    : IProxyConfigFilter
{
    private static readonly Dictionary<string, (string Cluster, string Policy)> Allowed = new(StringComparer.Ordinal)
    {
        ["POST /v1/auth/login"] = ("identity", "anonymous"),
        ["POST /v1/auth/platform/login"] = ("identity", "anonymous"),
        ["POST /v1/auth/refresh"] = ("identity", "anonymous"),
        ["POST /v1/auth/logout"] = ("identity", "anonymous"),
        ["POST /v1/auth/change-password"] = ("identity", GatewayPolicies.Authenticated),
        ["GET /v1/auth/me"] = ("identity", GatewayPolicies.Authenticated),
        ["GET /v1/staff"] = ("identity", GatewayPolicies.ClinicAccount),
        ["POST /v1/staff"] = ("identity", GatewayPolicies.ClinicAccount),
        ["PUT /v1/staff/{accountId}/role"] = ("identity", GatewayPolicies.ClinicAccount),
        ["PATCH /v1/staff/{accountId}/status"] = ("identity", GatewayPolicies.ClinicAccount),
        ["PUT /v1/staff/{accountId}/links"] = ("identity", GatewayPolicies.ClinicAccount),
        ["POST /v1/tenants"] = ("platform", GatewayPolicies.PlatformAdmin),
        ["GET /v1/tenants"] = ("platform", GatewayPolicies.PlatformAdmin),
        ["GET /v1/tenants/{tenantId}"] = ("platform", GatewayPolicies.PlatformAdmin),
        ["PATCH /v1/tenants/{tenantId}"] = ("platform", GatewayPolicies.PlatformAdmin),
        ["PUT /v1/tenants/{tenantId}/quota"] = ("platform", GatewayPolicies.PlatformAdmin),
        ["POST /v1/tenants/{tenantId}/suspend"] = ("platform", GatewayPolicies.PlatformAdmin),
        ["POST /v1/tenants/{tenantId}/reactivate"] = ("platform", GatewayPolicies.PlatformAdmin),
        ["POST /v1/plans"] = ("platform", GatewayPolicies.PlatformAdmin),
        ["GET /v1/plans"] = ("platform", GatewayPolicies.PlatformAdmin),
        ["GET /v1/plans/{planId}"] = ("platform", GatewayPolicies.PlatformAdmin),
        ["GET /v1/tenants/{tenantId}/subscription"] = ("platform", GatewayPolicies.PlatformAdmin),
        ["PUT /v1/tenants/{tenantId}/subscription"] = ("platform", GatewayPolicies.PlatformAdmin)
    };

    public ValueTask<RouteConfig> ConfigureRouteAsync(RouteConfig route, ClusterConfig? cluster,
        CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        ValidateRoute(route);
        bool anonymous = route.AuthorizationPolicy == "anonymous";
        bool mutation = route.Match.Methods!.Any(method => method != "GET");
        return ValueTask.FromResult(route with
        {
            CorsPolicy = "GatewayFrontend",
            RateLimiterPolicy = anonymous ? "session" : "identity",
            Timeout = null,
            TimeoutPolicy = anonymous || !mutation ? "normal" : "mutation",
            MaxRequestBodySize = anonymous ? 32 * 1024 : 1024 * 1024,
            Transforms =
            [
                new Dictionary<string, string>
                {
                    ["RequestHeadersAllowed"] = "Authorization;X-Expected-Tenant-Version;Accept;Accept-Language;Content-Type;Content-Encoding;If-Match;If-None-Match;If-Modified-Since;If-Unmodified-Since;Range;If-Range"
                },
                new Dictionary<string, string> { ["X-Forwarded"] = "Off" }
            ]
        });
    }

    private void ValidateRoute(RouteConfig route)
    {
        if (route.Match.Methods is not { Count: > 0 } methods ||
            string.IsNullOrEmpty(route.Match.Path) || route.Transforms is { Count: > 0 })
        {
            throw new InvalidOperationException("Gateway route must declare exact methods, path and approved policy without custom transforms.");
        }
        foreach (var method in methods)
        {
            if (!IsAllowed(route, method))
                throw new InvalidOperationException("Gateway route is not in the approved exposure catalog.");
        }
    }

    private bool IsAllowed(RouteConfig route, string method)
    {
        if (environment.IsEnvironment("GatewayTests") && route.ClusterId == "test")
        {
            return IsTestRoute(route, method);
        }
        return Allowed.TryGetValue($"{method} {route.Match.Path}", out var entry)
            && route.ClusterId == entry.Cluster && route.AuthorizationPolicy == entry.Policy;
    }

    private static bool IsTestRoute(RouteConfig route, string method) =>
        (method is "GET" or "POST") && route.Match.Path is
            ("/probe/authenticated" or "/probe/platform" or "/probe/clinic" or "/probe/anonymous" or "/probe/slow")
        && route.AuthorizationPolicy is (GatewayPolicies.Authenticated or GatewayPolicies.PlatformAdmin
            or GatewayPolicies.ClinicAccount or "anonymous");

    public ValueTask<ClusterConfig> ConfigureClusterAsync(ClusterConfig cluster, CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        if (cluster.HttpClient?.DangerousAcceptAnyServerCertificate == true)
            throw new InvalidOperationException("Gateway cannot disable destination certificate validation.");
        if (cluster.Destinations is not { Count: > 0 } destinations ||
            destinations.Values.Any(destination => !IsOrigin(destination.Address)))
            throw new InvalidOperationException("Gateway destinations must be explicit HTTP(S) origins.");
        return ValueTask.FromResult(cluster with
        {
            HttpRequest = (cluster.HttpRequest ?? new ForwarderRequestConfig()) with
            {
                ActivityTimeout = TimeSpan.FromSeconds(configuration.GetValue("Traffic:IdleSeconds", 20))
            }
        });
    }

    private static bool IsOrigin(string address) => Uri.TryCreate(address, UriKind.Absolute, out var uri)
        && uri.Scheme is ("http" or "https") && uri.AbsolutePath == "/" && uri.UserInfo.Length == 0
        && uri.Query.Length == 0 && uri.Fragment.Length == 0;
}
