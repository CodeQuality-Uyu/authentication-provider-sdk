using CQ.AuthProvider.SDK.Accounts;
using CQ.AuthProvider.SDK.Http;
using Microsoft.Extensions.Options;
namespace CQ.AuthProvider.SDK.Apps;

internal sealed class AppService(
    AuthProviderClient authProviderWebApi,
    IOptions<AuthProviderSection> authProviderOptions)
    : IAppService
{
    private readonly string _subscriptionKey = authProviderOptions.Value.SubscriptionKey ?? string.Empty;

    public async Task<AppCreated> CreateClientAsync(CreateAppChildArgs args, AccountLogged accountLogged)
    {
        var response = await authProviderWebApi
           .PostAsync<AppCreated>("apps/client", args, [new("Authorization", accountLogged.Token)])
           .ConfigureAwait(false);

        return response;
    }

    public async Task<AppCreated> CreateClientWithSubscriptionAsync(CreateAppChildArgs args)
    {
        var response = await authProviderWebApi
           .PostAsync<AppCreated>("apps/client", args, [new("Authorization", $"Subscription {_subscriptionKey}")])
           .ConfigureAwait(false);

        return response;
    }

    public async Task<AppDetailedInfo> GetByIdAsync(Guid id, AccountLogged accountLogged)
    {
        var response = await authProviderWebApi
           .GetAsync<AppDetailedInfo>($"apps/{id}", [new("Authorization", accountLogged.Token)])
           .ConfigureAwait(false);

        return response;
    }

    public async Task<AppDetailedInfo> GetByIdWithSubscriptionAsync(Guid id)
    {
        var response = await authProviderWebApi
           .GetAsync<AppDetailedInfo>($"apps/{id}", [new("Subscription", _subscriptionKey)])
           .ConfigureAwait(false);

        return response;
    }

    public async Task UpdateLogoAsync(Guid id, UpdateAppLogoArgs args, AccountLogged accountLogged)
    {
        var colorKey = await UploadAsync(id, args.Color, accountLogged).ConfigureAwait(false);
        var lightKey = await UploadAsync(id, args.Light, accountLogged).ConfigureAwait(false);
        var darkKey = await UploadAsync(id, args.Dark, accountLogged).ConfigureAwait(false);

        await authProviderWebApi
            .PatchAsync(
                $"apps/{id}/logo",
                new { colorKey, lightKey, darkKey },
                [new("Authorization", accountLogged.Token)])
            .ConfigureAwait(false);
    }

    private async Task<string?> UploadAsync(Guid appId, LogoFile? file, AccountLogged accountLogged)
    {
        if (file is null)
        {
            return null;
        }

        var blob = await authProviderWebApi
            .PostAsync<BlobUploadReserved>(
                "blobs",
                new { appId, contentType = file.ContentType },
                [new("Authorization", accountLogged.Token)])
            .ConfigureAwait(false);

        await authProviderWebApi
            .UploadAsync(blob.WriteUrl, file.Content, file.ContentType)
            .ConfigureAwait(false);

        return blob.Key;
    }
}
