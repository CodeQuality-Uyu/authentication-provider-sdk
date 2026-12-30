namespace CQ.AuthProvider.SDK.Apps;

/// <summary>
/// Response of <c>POST /blobs</c>: a temporary key and the presigned url to upload its content.
/// </summary>
internal sealed record BlobUploadReserved
{
    public string Key { get; init; } = null!;

    public string WriteUrl { get; init; } = null!;
}
