using System.Net;
using System.Text;
using System.Text.Json;
using CQ.AuthProvider.SDK.Accounts;
using CQ.AuthProvider.SDK.Apps;
using CQ.AuthProvider.SDK.Http;
using Microsoft.Extensions.Options;

namespace CQ.AuthProvider.SDK.Tests.Apps;

[TestClass]
public sealed class AppServiceTests
{
    private const string Token = "Bearer token";

    private static readonly Guid AppId = Guid.NewGuid();

    private static readonly LogoFile Png = new()
    {
        Content = Encoding.UTF8.GetBytes("logo"),
        ContentType = "image/png",
    };

    [TestMethod]
    public async Task UpdateLogoAsync_WhenTwoVariants_UploadsBothAndPatchesTheirKeys()
    {
        var handler = new RecordingHandler(
            Reserved("temporary/color.png", "https://bucket.test/color?signature=1"),
            new HttpResponseMessage(HttpStatusCode.OK),
            Reserved("temporary/light.png", "https://bucket.test/light?signature=2"),
            new HttpResponseMessage(HttpStatusCode.OK),
            new HttpResponseMessage(HttpStatusCode.OK));

        await NewService(handler).UpdateLogoAsync(
            AppId,
            new UpdateAppLogoArgs { Color = Png, Light = Png },
            new AccountLogged { Token = Token });

        Assert.AreEqual(5, handler.Requests.Count);

        var reserve = handler.Requests[0];
        Assert.AreEqual("POST", reserve.Method);
        Assert.AreEqual("https://auth.test/blobs", reserve.Url);
        Assert.AreEqual(Token, reserve.Authorization);
        using var reserveBody = JsonDocument.Parse(reserve.Body);
        Assert.AreEqual(AppId, reserveBody.RootElement.GetProperty("appId").GetGuid());
        Assert.AreEqual("image/png", reserveBody.RootElement.GetProperty("contentType").GetString());

        // The token must not reach the bucket: S3 rejects a presigned url with Authorization.
        Assert.AreEqual(
            new RecordedRequest("PUT", "https://bucket.test/color?signature=1", null, "image/png", "AES256", "logo"),
            handler.Requests[1]);
        Assert.AreEqual("https://bucket.test/light?signature=2", handler.Requests[3].Url);

        var patch = handler.Requests[4];
        Assert.AreEqual("PATCH", patch.Method);
        Assert.AreEqual($"https://auth.test/apps/{AppId}/logo", patch.Url);
        Assert.AreEqual(Token, patch.Authorization);
        using var patchBody = JsonDocument.Parse(patch.Body);
        Assert.AreEqual("temporary/color.png", patchBody.RootElement.GetProperty("colorKey").GetString());
        Assert.AreEqual("temporary/light.png", patchBody.RootElement.GetProperty("lightKey").GetString());
        Assert.AreEqual(JsonValueKind.Null, patchBody.RootElement.GetProperty("darkKey").ValueKind);
    }

    [TestMethod]
    public async Task UpdateLogoAsync_WhenUploadFails_DoesNotPatchTheApp()
    {
        var handler = new RecordingHandler(
            Reserved("temporary/color.png", "https://bucket.test/color"),
            new HttpResponseMessage(HttpStatusCode.Forbidden));

        await Assert.ThrowsExceptionAsync<HttpRequestException>(() => NewService(handler).UpdateLogoAsync(
            AppId,
            new UpdateAppLogoArgs { Color = Png },
            new AccountLogged { Token = Token }));

        Assert.AreEqual(2, handler.Requests.Count);
    }

    [TestMethod]
    public async Task UpdateLogoAsync_WhenPatchIsRejected_ThrowsTheApiError()
    {
        var handler = new RecordingHandler(
            Reserved("temporary/color.png", "https://bucket.test/color"),
            new HttpResponseMessage(HttpStatusCode.OK),
            Json(HttpStatusCode.Forbidden, """{"statusCode":403,"code":"AccessDenied","message":"Missing permission"}"""));

        var error = await Assert.ThrowsExceptionAsync<CqAuthException>(() => NewService(handler).UpdateLogoAsync(
            AppId,
            new UpdateAppLogoArgs { Color = Png },
            new AccountLogged { Token = Token }));

        Assert.AreEqual("AccessDenied", error.Code);
        Assert.AreEqual(HttpStatusCode.Forbidden, error.StatusCode);
    }

    [TestMethod]
    public async Task UpdateLogoAsync_WhenPatchFailsWithoutJson_ThrowsHttpRequestException()
    {
        var handler = new RecordingHandler(
            Reserved("temporary/color.png", "https://bucket.test/color"),
            new HttpResponseMessage(HttpStatusCode.OK),
            new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = new StringContent("<html>", Encoding.UTF8, "text/html") });

        await Assert.ThrowsExceptionAsync<HttpRequestException>(() => NewService(handler).UpdateLogoAsync(
            AppId,
            new UpdateAppLogoArgs { Color = Png },
            new AccountLogged { Token = Token }));
    }

    private static AppService NewService(RecordingHandler handler)
        => new(
            new AuthProviderClient(new HttpClient(handler) { BaseAddress = new Uri("https://auth.test") }),
            Options.Create(new AuthProviderSection()));

    private static HttpResponseMessage Reserved(string key, string writeUrl)
        => Json(HttpStatusCode.OK, JsonSerializer.Serialize(new { key, readUrl = "https://cdn.test", writeUrl }));

    private static HttpResponseMessage Json(HttpStatusCode status, string body)
        => new(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") };
}
