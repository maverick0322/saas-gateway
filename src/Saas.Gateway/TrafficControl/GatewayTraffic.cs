using System.Globalization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Cors.Infrastructure;
using Microsoft.AspNetCore.Http.Timeouts;
using Microsoft.AspNetCore.RateLimiting;
using Saas.Gateway.Tenancy;

namespace Saas.Gateway.TrafficControl;

public static class GatewayTraffic
{
    public static void AddGatewayTraffic(this IServiceCollection services)
    {
        services.AddCors();
        services.AddRateLimiter(_ => { });
        services.AddRequestTimeouts();

        // Resolve the final configuration from DI when the options are constructed.
        services.AddOptions<CorsOptions>()
            .Configure<IConfiguration>(ConfigureCors)
            .ValidateOnStart();
        services.AddOptions<RateLimiterOptions>()
            .Configure<IConfiguration>(ConfigureRateLimiter)
            .ValidateOnStart();
        services.AddOptions<RequestTimeoutOptions>()
            .Configure<IConfiguration>(ConfigureTimeouts)
            .ValidateOnStart();
    }

    private static void ConfigureCors(CorsOptions options, IConfiguration config)
    {
        var origins = config.GetSection("Traffic:AllowedOrigins").Get<string[]>() ?? [];
        if (origins.Any(origin => !IsOrigin(origin)))
            throw new InvalidOperationException("CORS origins must be explicit HTTP(S) origins without a trailing slash.");

        options.AddPolicy("GatewayFrontend", policy => policy
            .WithOrigins(origins)
            .WithMethods("GET", "POST", "PUT", "PATCH", "DELETE")
            .WithHeaders("Authorization", "Content-Type", "X-Expected-Tenant-Version", "Accept")
            .WithExposedHeaders("X-Tenant-Version", "Location", "Retry-After", "WWW-Authenticate", "Content-Disposition", "ETag"));
    }

    private static void ConfigureRateLimiter(RateLimiterOptions options, IConfiguration config)
    {
        int session = Positive(config, "SessionPerMinute", 10);
        int identity = Positive(config, "IdentityPerMinute", 120);
        int documentUpload = Positive(config, "DocumentUploadPerMinute", 10);
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddPolicy<string>("session", context => Partition("ip:" + PeerIp(context), session));
        options.AddPolicy<string>("identity", context => Partition(IdentityKey(context), identity));
        options.AddPolicy<string>("document-upload", context => Partition(IdentityKey(context), documentUpload));
        options.OnRejected = (context, _) =>
        {
            if (context.Lease.TryGetMetadata(MetadataName.RetryAfter, out var retryAfter))
                context.HttpContext.Response.Headers["Retry-After"] =
                    Math.Max(1, Math.Ceiling(retryAfter.TotalSeconds)).ToString(CultureInfo.InvariantCulture);
            return ValueTask.CompletedTask;
        };
    }

    private static void ConfigureTimeouts(RequestTimeoutOptions options, IConfiguration config)
    {
        int normal = Positive(config, "NormalSeconds", 15);
        int mutation = Positive(config, "MutationSeconds", 30);
        int document = Positive(config, "DocumentSeconds", 60);
        _ = Positive(config, "IdleSeconds", 20);
        _ = Positive(config, "DocumentIdleSeconds", 60);
        _ = PositiveLong(config, "DocumentUploadMaxBytes", 12L * 1024 * 1024);
        options.AddPolicy("normal", TimeSpan.FromSeconds(normal));
        options.AddPolicy("mutation", TimeSpan.FromSeconds(mutation));
        options.AddPolicy("document", TimeSpan.FromSeconds(document));
    }

    private static RateLimitPartition<string> Partition(string key, int limit) =>
        RateLimitPartition.GetFixedWindowLimiter(key, _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = limit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        });

    private static string IdentityKey(HttpContext context) => TenantContext.TryResolve(context.User, out var tenant)
        ? $"account:{tenant!.TenantId:D}:{tenant.AccountId:D}"
        : "unauthenticated:" + PeerIp(context);

    // Do not trust forwarding headers until the infrastructure trust boundary is configured.
    private static string PeerIp(HttpContext context) => context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

    private static int Positive(IConfiguration config, string key, int fallback)
    {
        int value = config.GetValue("Traffic:" + key, fallback);
        if (value <= 0) throw new InvalidOperationException("Traffic limits must be positive.");
        return value;
    }

    private static long PositiveLong(IConfiguration config, string key, long fallback)
    {
        long value = config.GetValue("Traffic:" + key, fallback);
        if (value <= 0) throw new InvalidOperationException("Traffic limits must be positive.");
        return value;
    }

    private static bool IsOrigin(string value) => Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && uri.Scheme is ("http" or "https") && uri.GetLeftPart(UriPartial.Authority) == value
        && uri.UserInfo.Length == 0;
}
