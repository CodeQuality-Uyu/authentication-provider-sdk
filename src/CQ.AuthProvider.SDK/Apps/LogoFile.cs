namespace CQ.AuthProvider.SDK.Apps;

public sealed record LogoFile
{
    public required byte[] Content { get; init; }

    /// <summary>
    /// Media type of the image, e.g. <c>image/png</c>.
    /// </summary>
    public required string ContentType { get; init; }
}
