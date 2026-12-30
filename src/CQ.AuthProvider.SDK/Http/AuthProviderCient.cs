using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using CQ.Utility;
using Microsoft.Extensions.Options;

namespace CQ.AuthProvider.SDK.Http;

internal sealed class AuthProviderClient : ConcreteHttpClient<CqAuthErrorApi>
{
    private readonly HttpClient _httpClient;

    public AuthProviderClient(IOptions<AuthProviderSection> section)
        : this(new HttpClient { BaseAddress = new Uri(section.Value.Server) })
    {
    }

    internal AuthProviderClient(HttpClient httpClient)
        : base(httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// The base client has no PATCH.
    /// </summary>
    public async Task PatchAsync(string uri, object value, List<Header> headers)
    {
        using var request = new HttpRequestMessage(HttpMethod.Patch, uri)
        {
            Content = JsonContent.Create(value),
        };
        headers.ForEach(h => request.Headers.TryAddWithoutValidation(h.Name, h.Value));

        using var response = await _httpClient
            .SendAsync(request)
            .ConfigureAwait(false);

        if (response.IsSuccessStatusCode)
        {
            return;
        }

        var error = await ReadErrorAsync(response).ConfigureAwait(false);
        if (error is not null)
        {
            throw new CqAuthException(error);
        }

        response.EnsureSuccessStatusCode();
    }

    /// <summary>
    /// Uploads a file to the presigned url of a reserved blob. The content type and the
    /// encryption are part of the signature: with other values S3 answers 403.
    /// </summary>
    public async Task UploadAsync(string writeUrl, byte[] content, string contentType)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, new Uri(writeUrl))
        {
            Content = new ByteArrayContent(content),
        };
        request.Content.Headers.ContentType = MediaTypeHeaderValue.Parse(contentType);
        request.Headers.Add("x-amz-server-side-encryption", "AES256");

        using var response = await _httpClient
            .SendAsync(request)
            .ConfigureAwait(false);

        response.EnsureSuccessStatusCode();
    }

    protected override Exception? ProcessConcreteError(CqAuthErrorApi error) => new CqAuthException(error);

    private static async Task<CqAuthErrorApi?> ReadErrorAsync(HttpResponseMessage response)
    {
        try
        {
            return await response.Content
                .ReadFromJsonAsync<CqAuthErrorApi>()
                .ConfigureAwait(false);
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            // The body is not an error of the api, e.g. an html page of the load balancer.
            return null;
        }
    }
}
