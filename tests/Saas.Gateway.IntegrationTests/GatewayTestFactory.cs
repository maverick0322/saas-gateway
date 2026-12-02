using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace Saas.Gateway.IntegrationTests;

public sealed class GatewayTestFactory : WebApplicationFactory<Program>
{
    public const string ClinicId = "10000000-0000-0000-0000-000000000001";
    private readonly RSAParameters _privateKey;
    private readonly string _publicPem;

    public GatewayTestFactory()
    {
        using var rsa = RSA.Create(2048);
        _privateKey = rsa.ExportParameters(true);
        _publicPem = rsa.ExportSubjectPublicKeyInfoPem();
    }

    public string? Destination { get; init; }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("GatewayTests");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            var settings = new Dictionary<string, string?>
            {
                ["Jwt:PublicKeyPem"] = _publicPem,
                ["Jwt:PublicKeyPemPath"] = ""
            };
            if (Destination is not null)
            {
                settings["ReverseProxy:Clusters:test:Destinations:one:Address"] = Destination;
                AddRoute(settings, "authenticated", "Authenticated");
                AddRoute(settings, "platform", "PlatformAdmin");
                AddRoute(settings, "clinic", "ClinicAccount");
                AddRoute(settings, "anonymous", "anonymous");
            }
            configuration.AddInMemoryCollection(settings);
        });
    }

    private static void AddRoute(Dictionary<string, string?> settings, string name, string policy)
    {
        var prefix = $"ReverseProxy:Routes:{name}:";
        settings[prefix + "ClusterId"] = "test";
        settings[prefix + "Match:Path"] = $"/probe/{name}";
        settings[prefix + "Match:Methods:0"] = "GET";
        settings[prefix + "AuthorizationPolicy"] = policy;
    }

    public string MintToken(string role = "ADMIN_CLINICA", string? tenant = ClinicId, string fault = "")
    {
        var now = DateTime.UtcNow;
        var issued = fault switch
        {
            "expired" => now.AddMinutes(-30),
            "future" => now.AddMinutes(5),
            _ => now
        };
        var claims = BuildClaims(role, tenant, fault);
        var payload = new JwtPayload(
            fault == "issuer" ? "wrong-issuer" : "saas-identity",
            fault == "audience" ? "vital-saas/" : "vital-saas",
            claims, issued, issued.AddMinutes(15), issued);
        var token = new JwtSecurityToken(new JwtHeader(CreateCredentials(fault)), payload);
        var encoded = new JwtSecurityTokenHandler().WriteToken(token);
        return fault == "duplicate-role" ? AddDuplicateRole(encoded) : encoded;
    }

    private static IEnumerable<Claim> BuildClaims(string role, string? tenant, string fault)
    {
        if (fault != "missing-sub") yield return new Claim("sub", Guid.NewGuid().ToString());
        yield return new Claim("email", "synthetic@example.test");
        yield return new Claim("jti", Guid.NewGuid().ToString());
        yield return new Claim("role", role);
        yield return new Claim("full_name", "Synthetic Account");
        if (tenant is not null) yield return new Claim("tenant_id", tenant);
    }

    private SigningCredentials? CreateCredentials(string fault)
    {
        if (fault == "unsigned") return null;
        if (fault == "hs256")
        {
            return new SigningCredentials(new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(32)),
                SecurityAlgorithms.HmacSha256);
        }
        if (fault == "wrong-key")
        {
            using var other = RSA.Create(2048);
            return new SigningCredentials(new RsaSecurityKey(other.ExportParameters(true)),
                SecurityAlgorithms.RsaSha256);
        }
        return new SigningCredentials(new RsaSecurityKey(_privateKey), SecurityAlgorithms.RsaSha256);
    }

    private string AddDuplicateRole(string token)
    {
        var parts = token.Split('.');
        var payload = Encoding.UTF8.GetString(Base64UrlEncoder.DecodeBytes(parts[1]));
        var duplicate = payload[..^1] + ",\"role\":\"ADMIN_CLINICA\"}";
        var input = parts[0] + "." + Base64UrlEncoder.Encode(Encoding.UTF8.GetBytes(duplicate));
        using var rsa = RSA.Create();
        rsa.ImportParameters(_privateKey);
        var signature = rsa.SignData(Encoding.ASCII.GetBytes(input), HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);
        return input + "." + Base64UrlEncoder.Encode(signature);
    }
}
