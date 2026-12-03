namespace Saas.Gateway.Routing;

public enum GatewayTrafficProfile
{
    Session,
    StandardRead,
    StandardMutation,
    DocumentUpload,
    DocumentDownload
}

public sealed record GatewayRouteSpec(
    string RouteId,
    string ClusterId,
    string Method,
    string Path,
    string Policy,
    GatewayTrafficProfile Profile);
