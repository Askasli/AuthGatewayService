

namespace WalletAuthService
{
    public interface IUserAccountStore
    {
        Task AddUserAsync(UserAccount userAccount);
        Task<UserAccount> GetUserByWalletAddressAsync(string walletAddress);
        Task<UserAccount> GetUserByIdAsync(string userId);
        Task UpdateRefreshTokenAsync(string userId, string refreshTokenHash, DateTime refreshTokenExpiresAt);
        Task UpdateLastLoginAsync(string userId, DateTime lastLoginUtc);
    }
}
