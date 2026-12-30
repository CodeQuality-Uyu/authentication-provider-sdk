using CQ.AuthProvider.SDK.Accounts;

namespace CQ.AuthProvider.SDK.Apps;

public interface IAppService
{
    Task<AppCreated> CreateClientAsync(CreateAppChildArgs args, AccountLogged accountLogged);

    Task<AppCreated> CreateClientWithSubscriptionAsync(CreateAppChildArgs args);

    Task<AppDetailedInfo> GetByIdAsync(Guid id, AccountLogged accountLogged);

    Task<AppDetailedInfo> GetByIdWithSubscriptionAsync(Guid id);

    /// <summary>
    /// Uploads the logos of <paramref name="args"/> and sets them in the app. The account must
    /// belong to the app and have the <c>update-app</c> permission.
    /// </summary>
    Task UpdateLogoAsync(Guid id, UpdateAppLogoArgs args, AccountLogged accountLogged);
}
