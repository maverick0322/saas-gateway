using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Saas.Gateway.IntegrationTests;

public sealed class GatewayStartupTests
{
    [Theory]
    [InlineData("missing", "Configure exactly one JWT public key source.")]
    [InlineData("ambiguous", "Configure exactly one JWT public key source.")]
    [InlineData("private", "Expected a single RSA SubjectPublicKeyInfo PEM public key.")]
    [InlineData("weak", "RSA public key must be at least 2048 bits.")]
    [InlineData("forbidden-setting", "Gateway must not receive private JWT material or signing secrets.")]
    public void UnsafeKeyConfiguration_PreventsStartup(string fault, string expected)
    {
        using var original = new GatewayTestFactory();
        using var rsa = RSA.Create(fault == "weak" ? 1024 : 2048);
        var settings = new Dictionary<string, string?>
        {
            ["Jwt:PublicKeyPem"] = fault switch
            {
                "missing" => "",
                "private" => rsa.ExportPkcs8PrivateKeyPem(),
                _ => rsa.ExportSubjectPublicKeyInfoPem()
            },
            ["Jwt:PublicKeyPemPath"] = fault == "ambiguous" ? "unused-public-key.pem" : "",
            ["Jwt:SigningKey"] = fault == "forbidden-setting" ? "synthetic-test-value" : ""
        };

        using var factory = original.WithWebHostBuilder(builder =>
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(settings)));

        var failure = Record.Exception(() =>
        {
            using var client = factory.CreateClient();
        });
        Assert.NotNull(failure);
        Assert.Contains(expected, failure.ToString());
    }
}
