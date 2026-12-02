using System.Text.Json;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Saas.Gateway.Authentication;

internal static class JwtClaimsValidator
{
    private static readonly string[] RequiredStrings =
    ["sub", "email", "jti", "iss", "aud", "role", "full_name"];

    // Inspect the signed JSON, not only the materialized ClaimsPrincipal.
    // Duplicate JSON properties or incorrect JSON types must not be normalized away.
    public static bool IsValid(SecurityToken securityToken)
    {
        if (securityToken is not JsonWebToken token)
        {
            return false;
        }

        try
        {
            using var header = JsonDocument.Parse(Base64UrlEncoder.DecodeBytes(token.EncodedHeader));
            using var payload = JsonDocument.Parse(Base64UrlEncoder.DecodeBytes(token.EncodedPayload));
            return HasUniqueProperties(header.RootElement)
                && HasUniqueProperties(payload.RootElement)
                && HasValidHeader(header.RootElement)
                && HasValidPayload(payload.RootElement);
        }
        catch (JsonException)
        {
            return false;
        }
        catch (FormatException)
        {
            return false;
        }
        catch (ArgumentException)
        {
            return false;
        }
    }

    private static bool HasUniqueProperties(JsonElement element)
    {
        if (element.ValueKind != JsonValueKind.Object)
        {
            return false;
        }

        var names = new HashSet<string>(StringComparer.Ordinal);
        return element.EnumerateObject().All(property => names.Add(property.Name));
    }

    private static bool HasValidHeader(JsonElement header) =>
        ReadString(header, "alg") == "RS256" && ReadString(header, "typ") == "JWT";

    private static bool HasValidPayload(JsonElement payload) =>
        RequiredStrings.All(name => !string.IsNullOrWhiteSpace(ReadString(payload, name)))
        && ReadString(payload, "iss") == "saas-identity"
        && ReadString(payload, "aud") == "vital-saas"
        && Guid.TryParse(ReadString(payload, "jti"), out var jti)
        && jti != Guid.Empty
        && HasValidTenantType(payload)
        && HasValidTimes(payload);

    private static bool HasValidTenantType(JsonElement payload) =>
        !payload.TryGetProperty("tenant_id", out var tenant)
        || tenant.ValueKind == JsonValueKind.String;

    private static bool HasValidTimes(JsonElement payload) =>
        TryReadNumber(payload, "iat", out var issuedAt)
        && TryReadNumber(payload, "nbf", out var notBefore)
        && TryReadNumber(payload, "exp", out var expires)
        && issuedAt >= 0 && issuedAt == notBefore && expires > issuedAt;

    private static string? ReadString(JsonElement element, string name) =>
        element.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()
            : null;

    private static bool TryReadNumber(JsonElement element, string name, out long number)
    {
        number = 0;
        return element.TryGetProperty(name, out var value)
            && value.ValueKind == JsonValueKind.Number
            && value.TryGetInt64(out number);
    }
}
