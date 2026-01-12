// File: AuthService/IAuthService.cs
using System;
using System.Threading;
using System.Threading.Tasks;
using WalletAuthService.Dtos;

namespace WalletAuthService
{
    public interface IAuthService
    {
        Task<ChallengeResponse> CreateChallengeAsync(string walletAddress, TimeSpan ttl, CancellationToken cancellationToken);
        Task<AuthTokensResponse> AuthenticateUserAsync(string walletAddress, Guid challengeId, string signatureBase64, CancellationToken cancellationToken);
        Task<AuthTokensResponse> RefreshTokensAsync(string walletAddress, string refreshToken, CancellationToken cancellationToken);
    }
}
