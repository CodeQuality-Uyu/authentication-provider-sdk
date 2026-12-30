namespace CQ.AuthProvider.SDK.Tests.Apps;

/// <summary>
/// Answers with the given responses, in order, and keeps the requests it received.
/// </summary>
internal sealed class RecordingHandler(params HttpResponseMessage[] responses) : HttpMessageHandler
{
    private readonly Queue<HttpResponseMessage> _responses = new(responses);

    public List<RecordedRequest> Requests { get; } = [];

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        var body = request.Content is null
            ? string.Empty
            : await request.Content.ReadAsStringAsync(cancellationToken);

        Requests.Add(new RecordedRequest(
            request.Method.Method,
            request.RequestUri!.ToString(),
            Header(request, "Authorization"),
            request.Content?.Headers.ContentType?.MediaType,
            Header(request, "x-amz-server-side-encryption"),
            body));

        return _responses.Dequeue();
    }

    private static string? Header(HttpRequestMessage request, string name)
        => request.Headers.TryGetValues(name, out var values) ? string.Join(" ", values) : null;
}
