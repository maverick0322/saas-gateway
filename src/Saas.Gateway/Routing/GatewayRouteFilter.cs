using Saas.Gateway.Authorization;
using Yarp.ReverseProxy.Configuration;
using Yarp.ReverseProxy.Forwarder;

namespace Saas.Gateway.Routing;

// The reviewed external contract is an allowlist, not a catch-all prefix.
public sealed class GatewayRouteFilter(IHostEnvironment environment, IConfiguration configuration)
    : IProxyConfigFilter
{
    public ValueTask<RouteConfig> ConfigureRouteAsync(RouteConfig route, ClusterConfig? cluster,
        CancellationToken cancel)
    {
        cancel.ThrowIfCancellationRequested();
        var profile = ValidateAndResolveProfile(route);
        return ValueTask.FromResult(route with
        {
            CorsPolicy = "GatewayFrontend",
            RateLimiterPolicy = ResolveRateLimiterPolicy(profile),
            Timeout = null,
            TimeoutPolicy = ResolveTimeoutPolicy(profile),
            MaxRequestBodySize = ResolveMaxRequestBodySize(profile),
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

    private GatewayTrafficProfile ValidateAndResolveProfile(RouteConfig route)
    {
        if (route.Match.Methods is not { Count: > 0 } methods ||
            string.IsNullOrEmpty(route.Match.Path) || route.Transforms is { Count: > 0 })
        {
            throw new InvalidOperationException("Gateway route must declare exact methods, path and approved policy without custom transforms.");
        }

        GatewayTrafficProfile? resolved = null;
        foreach (var method in methods)
        {
            if (!TryResolveProfile(route, method, out var profile))
                throw new InvalidOperationException("Gateway route is not in the approved exposure catalog.");
            resolved ??= profile;
        }
        return resolved!.Value;
    }

    private bool TryResolveProfile(RouteConfig route, string method, out GatewayTrafficProfile profile)
    {
        if (environment.IsEnvironment("GatewayTests") && route.ClusterId == "test" && IsTestRoute(route, method))
        {
            profile = route.AuthorizationPolicy == "anonymous"
                ? GatewayTrafficProfile.Session
                : method == "GET" ? GatewayTrafficProfile.StandardRead : GatewayTrafficProfile.StandardMutation;
            return true;
        }

        if (GatewayRouteCatalog.TryFind(method, route.Match.Path!, out var spec)
            && route.ClusterId == spec!.ClusterId && route.AuthorizationPolicy == spec.Policy)
        {
            profile = spec.Profile;
            return true;
        }

        profile = default;
        return false;
    }

    private static string ResolveRateLimiterPolicy(GatewayTrafficProfile profile) => profile switch
    {
        GatewayTrafficProfile.Session => "session",
        GatewayTrafficProfile.DocumentUpload => "document-upload",
        _ => "identity"
    };

    private static string ResolveTimeoutPolicy(GatewayTrafficProfile profile) => profile switch
    {
        GatewayTrafficProfile.StandardMutation => "mutation",
        GatewayTrafficProfile.DocumentUpload or GatewayTrafficProfile.DocumentDownload => "document",
        _ => "normal"
    };

    private long ResolveMaxRequestBodySize(GatewayTrafficProfile profile) => profile switch
    {
        GatewayTrafficProfile.Session => 32 * 1024,
        GatewayTrafficProfile.DocumentUpload => configuration.GetValue("Traffic:DocumentUploadMaxBytes", 12L * 1024 * 1024),
        _ => 1024 * 1024
    };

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

        int idleSeconds = configuration.GetValue("Traffic:IdleSeconds", 20);
        if (cluster.ClusterId == "documents")
        {
            idleSeconds = Math.Max(idleSeconds, configuration.GetValue("Traffic:DocumentIdleSeconds", 60));
        }

        return ValueTask.FromResult(cluster with
        {
            HttpRequest = (cluster.HttpRequest ?? new ForwarderRequestConfig()) with
            {
                ActivityTimeout = TimeSpan.FromSeconds(idleSeconds)
            }
        });
    }

    internal static bool IsOrigin(string address) => Uri.TryCreate(address, UriKind.Absolute, out var uri)
        && uri.Scheme is ("http" or "https") && uri.AbsolutePath == "/" && uri.UserInfo.Length == 0
        && uri.Query.Length == 0 && uri.Fragment.Length == 0;
}
