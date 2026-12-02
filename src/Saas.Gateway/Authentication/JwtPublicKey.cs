using System.Security.Cryptography;
using Microsoft.IdentityModel.Tokens;

namespace Saas.Gateway.Authentication;

internal static class JwtPublicKey
{
    private static readonly string[] ForbiddenSettings =
    [
        "Jwt:PrivateKeyPem", "Jwt:PrivateKeyPemPath",
        "Jwt:RefreshTokenHmacKey", "Jwt:SigningKey",
        "JWT_PRIVATE_KEY_PEM", "JWT_PRIVATE_KEY_PEM_PATH",
        "JWT_REFRESH_TOKEN_HMAC_KEY"
    ];

    public static RsaSecurityKey Load(IConfiguration configuration)
    {
        if (ForbiddenSettings.Any(name =>
                !string.IsNullOrWhiteSpace(configuration[name])))
        {
            throw new InvalidOperationException(
                "Gateway must not receive private JWT material or signing secrets.");
        }

        var pem = ReadPublicPem(configuration);
        using var rsa = RSA.Create();
        ImportPublicKey(rsa, pem);

        if (rsa.KeySize < 2048)
        {
            throw new InvalidOperationException("RSA public key must be at least 2048 bits.");
        }

        return new RsaSecurityKey(rsa.ExportParameters(false));
    }

    private static string ReadPublicPem(IConfiguration configuration)
    {
        var inline = configuration["Jwt:PublicKeyPem"];
        var path = configuration["Jwt:PublicKeyPemPath"];
        var hasInline = !string.IsNullOrWhiteSpace(inline);
        var hasPath = !string.IsNullOrWhiteSpace(path);

        if (hasInline == hasPath)
        {
            throw new InvalidOperationException(
                "Configure exactly one JWT public key source.");
        }

        if (hasInline)
        {
            return inline!.Replace("\\n", "\n", StringComparison.Ordinal).Trim();
        }

        try
        {
            return File.ReadAllText(path!).Trim();
        }
        catch (UnauthorizedAccessException)
        {
            throw new InvalidOperationException("JWT public key file is not accessible.");
        }
        catch (IOException)
        {
            throw new InvalidOperationException("JWT public key file cannot be read.");
        }
    }

    private static void ImportPublicKey(RSA rsa, string pem)
    {
        if (!PemEncoding.TryFind(pem.AsSpan(), out var fields)
            || pem[fields.Label] != "PUBLIC KEY"
            || fields.Location.GetOffsetAndLength(pem.Length) != (0, pem.Length))
        {
            throw new InvalidOperationException(
                "Expected a single RSA SubjectPublicKeyInfo PEM public key.");
        }

        try
        {
            var der = Convert.FromBase64String(pem[fields.Base64Data]);
            rsa.ImportSubjectPublicKeyInfo(der, out var read);
            if (read != der.Length)
            {
                throw new InvalidOperationException("Unexpected public key data.");
            }
        }
        catch (FormatException)
        {
            throw new InvalidOperationException("Invalid JWT public key encoding.");
        }
        catch (CryptographicException)
        {
            throw new InvalidOperationException("Invalid RSA public key material.");
        }
    }
}
