using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace Saas.Gateway.IntegrationTests;

public sealed class GatewayDocumentsTests : IAsyncLifetime
{
    private WebApplication _upstream = null!;
    private GatewayTestFactory _factory = null!;
    private int _forwarded;
    private TaskCompletionSource? _cancelStarted;
    private TaskCompletionSource? _cancelObserved;

    public async Task InitializeAsync()
    {
        var builder = WebApplication.CreateSlimBuilder();
        builder.WebHost.UseUrls("http://127.0.0.1:0");
        builder.WebHost.ConfigureKestrel(k => k.Limits.MaxRequestBodySize = 20 * 1024 * 1024);
        _upstream = builder.Build();

        _upstream.MapPost("/v1/documents", async Task<IResult> (HttpContext context) =>
        {
            var form = await context.Request.ReadFormAsync(context.RequestAborted);
            var file = form.Files.GetFile("file");
            if (file is null) return Results.BadRequest();
            await using var ms = new MemoryStream();
            await file.CopyToAsync(ms, context.RequestAborted);
            Interlocked.Increment(ref _forwarded);
            return Results.Created("/v1/documents/11111111-1111-1111-1111-111111111111", new
            {
                patientId = form["patientId"].ToString(),
                title = form["title"].ToString(),
                size = ms.Length
            });
        });

        _upstream.MapGet("/v1/documents/{documentId:guid}/content", async Task<IResult> (HttpContext context) =>
        {
            Interlocked.Increment(ref _forwarded);
            if (context.Request.Query.ContainsKey("waitCancel"))
            {
                _cancelStarted?.TrySetResult();
                try
                {
                    await Task.Delay(TimeSpan.FromSeconds(15), context.RequestAborted);
                }
                catch (OperationCanceledException)
                {
                    _cancelObserved?.TrySetResult();
                    throw;
                }
            }
            if (context.Request.Query.ContainsKey("slow"))
            {
                await Task.Delay(TimeSpan.FromSeconds(5), context.RequestAborted);
            }
            if (context.Request.Query.ContainsKey("auxForbidden"))
            {
                return Results.Problem(statusCode: 403, title: "Forbidden",
                    extensions: new Dictionary<string, object?> { ["code"] = "FORBIDDEN_DOCUMENT_READ" });
            }

            var pdf = "%PDF-1.4\n%synthetic\n"u8.ToArray();
            context.Response.Headers["Content-Disposition"] = "inline; filename=\"estudio.pdf\"";
            context.Response.Headers["Cache-Control"] = "private, no-store";
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            context.Response.Headers["ETag"] = "\"synthetic-sha256\"";
            return Results.Bytes(pdf, "application/pdf");
        });

        _upstream.MapPost("/v1/patients", async Task<IResult> (HttpContext context) =>
        {
            using var reader = new StreamReader(context.Request.Body);
            _ = await reader.ReadToEndAsync(context.RequestAborted);
            Interlocked.Increment(ref _forwarded);
            return Results.Created("/v1/patients/11111111-1111-1111-1111-111111111111", new { ok = true });
        });

        await _upstream.StartAsync();
        _factory = new GatewayTestFactory();
    }

    private WebApplicationFactory<Program> CreateKestrelGateway(params (string Key, string Value)[] extra)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Gateway:Upstreams:documents"] = _upstream.Urls.Single() + "/",
            ["Gateway:Upstreams:clinical"] = _upstream.Urls.Single() + "/"
        };
        foreach (var (k, v) in extra)
        {
            settings[k] = v;
        }

        var kestrelFactory = _factory.WithWebHostBuilder(b =>
        {
            b.UseUrls("http://127.0.0.1:0");
            b.ConfigureAppConfiguration((_, cfg) => cfg.AddInMemoryCollection(settings));
        });
        kestrelFactory.UseKestrel(0);
        return kestrelFactory;
    }

    private static MultipartFormDataContent CreatePdfMultipart(int payloadBytes)
    {
        var content = new MultipartFormDataContent();
        content.Add(new StringContent(Guid.NewGuid().ToString("D")), "patientId");
        content.Add(new StringContent("Estudio sintetico"), "title");

        var bytes = new byte[payloadBytes];
        "%PDF-1.4\n"u8.CopyTo(bytes);
        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/pdf");
        content.Add(fileContent, "file", "estudio.pdf");
        return content;
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MultipartUpload_Within12MiB_Exceeding1MiBGlobalLimit_Succeeds(bool chunked)
    {
        using var gateway = CreateKestrelGateway();
        using var client = gateway.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("ESPECIALISTA"));

        using var multipart = CreatePdfMultipart(2 * 1024 * 1024);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/v1/documents") { Content = multipart };
        if (chunked)
        {
            request.Headers.TransferEncodingChunked = true;
        }

        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(1, Volatile.Read(ref _forwarded));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MultipartUpload_Exceeding12MiB_IsRejectedWith413(bool chunked)
    {
        using var gateway = CreateKestrelGateway();
        using var client = gateway.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("ESPECIALISTA"));

        using var multipart = CreatePdfMultipart(12 * 1024 * 1024 + 4096);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/v1/documents") { Content = multipart };
        if (chunked)
        {
            request.Headers.TransferEncodingChunked = true;
        }
        else
        {
            request.Headers.ExpectContinue = true;
        }

        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal(0, Volatile.Read(ref _forwarded));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task OrdinaryJsonRoute_Exceeding1MiB_RemainsRejectedWith413(bool chunked)
    {
        using var gateway = CreateKestrelGateway();
        using var client = gateway.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("ESPECIALISTA"));

        var largeJson = "{\"name\":\"" + new string('a', 1024 * 1024 + 128) + "\"}";
        using var request = new HttpRequestMessage(HttpMethod.Post, "/v1/patients")
        {
            Content = new StringContent(largeJson, Encoding.UTF8, "application/json")
        };
        if (chunked)
        {
            request.Headers.TransferEncodingChunked = true;
        }
        else
        {
            request.Headers.ExpectContinue = true;
        }

        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
        Assert.Equal(0, Volatile.Read(ref _forwarded));
    }

    [Fact]
    public async Task PdfDownload_PreservesBinaryAndSecurityHeaders()
    {
        using var gateway = CreateKestrelGateway();
        using var client = gateway.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("ESPECIALISTA"));

        using var response = await client.GetAsync($"/v1/documents/{Guid.NewGuid():D}/content");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("inline", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.True(response.Headers.CacheControl?.Private);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("\"synthetic-sha256\"", response.Headers.ETag?.Tag);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.StartsWith("%PDF-1.4", Encoding.ASCII.GetString(bytes), StringComparison.Ordinal);
    }

    [Fact]
    public async Task AuxiliaryRole_BlockedOnUploadAtPerimeter_AndPropagatesDownstream403OnDownload()
    {
        using var gateway = CreateKestrelGateway();
        using var client = gateway.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("AUXILIAR"));

        using var multipart = CreatePdfMultipart(256);
        using var uploadRes = await client.PostAsync("/v1/documents", multipart);
        Assert.Equal(HttpStatusCode.Forbidden, uploadRes.StatusCode);
        Assert.Equal(0, Volatile.Read(ref _forwarded));

        using var downloadRes = await client.GetAsync($"/v1/documents/{Guid.NewGuid():D}/content?auxForbidden=1");
        Assert.Equal(HttpStatusCode.Forbidden, downloadRes.StatusCode);
        Assert.Equal(1, Volatile.Read(ref _forwarded));
    }

    [Fact]
    public async Task DocumentUploadRateLimit_AndTimeout_AreEnforced()
    {
        using var gateway = CreateKestrelGateway(
            ("Traffic:DocumentUploadPerMinute", "1"),
            ("Traffic:DocumentSeconds", "1"));
        using var client = gateway.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("ESPECIALISTA"));

        using var first = CreatePdfMultipart(256);
        using var firstRes = await client.PostAsync("/v1/documents", first);
        Assert.Equal(HttpStatusCode.Created, firstRes.StatusCode);

        using var second = CreatePdfMultipart(256);
        using var secondRes = await client.PostAsync("/v1/documents", second);
        Assert.Equal(HttpStatusCode.TooManyRequests, secondRes.StatusCode);
        Assert.True(secondRes.Headers.Contains("Retry-After"));

        using var timeoutRes = await client.GetAsync($"/v1/documents/{Guid.NewGuid():D}/content?slow=1");
        Assert.Equal(HttpStatusCode.GatewayTimeout, timeoutRes.StatusCode);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task MultipartUpload_AtExact10MiBFileLimit_Succeeds(bool chunked)
    {
        using var gateway = CreateKestrelGateway();
        using var client = gateway.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("ESPECIALISTA"));

        const int exactTenMiB = 10 * 1024 * 1024;
        using var multipart = CreatePdfMultipart(exactTenMiB);
        using var request = new HttpRequestMessage(HttpMethod.Post, "/v1/documents") { Content = multipart };
        if (chunked)
        {
            request.Headers.TransferEncodingChunked = true;
        }

        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(1, Volatile.Read(ref _forwarded));
        var body = await response.Content.ReadAsStringAsync();
        Assert.Contains($"\"size\":{exactTenMiB}", body, StringComparison.Ordinal);
    }

    [Fact]
    public async Task ClientCancellation_DuringTransfer_PropagatesToUpstreamWithoutRetry()
    {
        _cancelStarted = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _cancelObserved = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);

        using var gateway = CreateKestrelGateway();
        using var client = gateway.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("ESPECIALISTA"));

        using var cts = new CancellationTokenSource();
        var pending = client.GetAsync($"/v1/documents/{Guid.NewGuid():D}/content?waitCancel=1", cts.Token);

        await _cancelStarted.Task.WaitAsync(TimeSpan.FromSeconds(5));
        cts.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(async () => await pending);
        await _cancelObserved.Task.WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Equal(1, Volatile.Read(ref _forwarded));
    }

    [Fact]
    public async Task AuxiliaryRole_WhenDownstreamAuthorizesDownload_ReceivesPdfAndSecurityHeaders()
    {
        using var gateway = CreateKestrelGateway();
        using var client = gateway.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _factory.MintToken("AUXILIAR"));

        using var response = await client.GetAsync($"/v1/documents/{Guid.NewGuid():D}/content");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("inline", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.True(response.Headers.CacheControl?.Private);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("nosniff", response.Headers.GetValues("X-Content-Type-Options").Single());
        Assert.Equal("\"synthetic-sha256\"", response.Headers.ETag?.Tag);
        var bytes = await response.Content.ReadAsByteArrayAsync();
        Assert.StartsWith("%PDF-1.4", Encoding.ASCII.GetString(bytes), StringComparison.Ordinal);
        Assert.Equal(1, Volatile.Read(ref _forwarded));
    }

    public async Task DisposeAsync()
    {
        _factory?.Dispose();
        if (_upstream is not null) await _upstream.DisposeAsync();
    }
}
