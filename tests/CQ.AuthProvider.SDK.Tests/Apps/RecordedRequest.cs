namespace CQ.AuthProvider.SDK.Tests.Apps;

internal sealed record RecordedRequest(
    string Method,
    string Url,
    string? Authorization,
    string? ContentType,
    string? Encryption,
    string Body);
