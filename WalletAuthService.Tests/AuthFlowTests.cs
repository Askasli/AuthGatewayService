using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using WalletAuthService.Controllers;
using WalletAuthService.Dtos;
using Xunit;

namespace WalletAuthService.Tests
{
    public class AuthFlowTests
    {
        [Fact]
        public void ChallengeCreationSetsTtl()
        {
            var store = new InMemoryChallengeStore();
            var ttl = TimeSpan.FromMinutes(2);
            var before = DateTime.UtcNow;

            var challenge = store.Create("wallet123", ttl);

            Assert.Equal("wallet123", challenge.WalletAddress);
            Assert.True(challenge.ExpiresAtUtc > before);
            Assert.InRange(challenge.ExpiresAtUtc, before.AddSeconds(100), before.AddSeconds(130));
        }

        [Fact]
        public void ChallengeCannotBeUsedTwice()
        {
            var store = new InMemoryChallengeStore();
            var challenge = store.Create("wallet123", TimeSpan.FromMinutes(2));

            var first = store.TryUse(challenge.ChallengeId, "wallet123", DateTime.UtcNow, out _);
            var second = store.TryUse(challenge.ChallengeId, "wallet123", DateTime.UtcNow, out _);

            Assert.Equal(ChallengeUseStatus.Success, first);
            Assert.Equal(ChallengeUseStatus.AlreadyUsed, second);
        }

        [Fact]
        public async Task RefreshTokenHashingAndRotationWorks()
        {
            var userStore = new InMemoryUserAccountStore();
            var config = new ConfigurationBuilder()
                .AddInMemoryCollection(new Dictionary<string, string>
                {
                    { "Jwt:Secret", "JWT_SECRET" },
                    { "Jwt:Issuer", "WalletAuthService" },
                    { "Jwt:Audience", "PixelPlayers" },
                    { "Jwt:AccessTokenLifetimeMinutes", "30" },
                    { "Jwt:RefreshTokenLifetimeDays", "7" }
                })
                .Build();

            var authService = new AuthService(
                config,
                userStore,
                new InMemoryChallengeStore(),
                NullLogger<AuthService>.Instance);

            var initialToken = "initial-refresh-token";
            var user = new UserAccount
            {
                UserId = "wallet123",
                WalletAddress = "wallet123",
                CreatedAt = DateTime.UtcNow,
                RefreshTokenHash = AuthService.HashRefreshToken(initialToken),
                RefreshTokenExpiresAt = DateTime.UtcNow.AddMinutes(10)
            };
            await userStore.AddUserAsync(user);

            var result = await authService.RefreshTokensAsync(user.WalletAddress, initialToken, CancellationToken.None);

            Assert.NotNull(result.RefreshToken);
            Assert.NotEqual(initialToken, result.RefreshToken);
            Assert.Equal(AuthService.HashRefreshToken(result.RefreshToken), userStore.LatestRefreshTokenHash);
        }

        [Fact]
        public async Task LoginReturnsUnauthorizedForExpiredChallenge()
        {
            var fakeAuthService = new FakeAuthService(ChallengeUseStatus.Expired);
            var controller = new AuthController(fakeAuthService, NullLogger<AuthController>.Instance, new ConfigurationBuilder().Build());
            var request = new LoginRequest
            {
                WalletAddress = "wallet123",
                ChallengeId = Guid.NewGuid(),
                SignatureBase64 = "sig"
            };

            var result = await controller.Login(request, CancellationToken.None);

            var unauthorized = Assert.IsType<UnauthorizedObjectResult>(result);
            Assert.Equal(401, unauthorized.StatusCode);
        }

        private class InMemoryUserAccountStore : IUserAccountStore
        {
            private readonly Dictionary<string, UserAccount> _accounts = new();

            public string LatestRefreshTokenHash { get; private set; }

            public Task AddUserAsync(UserAccount userAccount)
            {
                _accounts[userAccount.UserId] = userAccount;
                return Task.CompletedTask;
            }

            public Task<UserAccount> GetUserByWalletAddressAsync(string walletAddress)
            {
                _accounts.TryGetValue(walletAddress, out var account);
                return Task.FromResult(account);
            }

            public Task<UserAccount> GetUserByIdAsync(string userId)
            {
                _accounts.TryGetValue(userId, out var account);
                return Task.FromResult(account);
            }

            public Task UpdateRefreshTokenAsync(string userId, string refreshTokenHash, DateTime refreshTokenExpiresAt)
            {
                if (_accounts.TryGetValue(userId, out var account))
                {
                    account.RefreshTokenHash = refreshTokenHash;
                    account.RefreshTokenExpiresAt = refreshTokenExpiresAt;
                    LatestRefreshTokenHash = refreshTokenHash;
                }

                return Task.CompletedTask;
            }

            public Task UpdateLastLoginAsync(string userId, DateTime lastLoginUtc)
            {
                if (_accounts.TryGetValue(userId, out var account))
                {
                    account.LastLoginUtc = lastLoginUtc;
                }

                return Task.CompletedTask;
            }
        }

        private class FakeAuthService : IAuthService
        {
            private readonly ChallengeUseStatus _status;

            public FakeAuthService(ChallengeUseStatus status)
            {
                _status = status;
            }

            public Task<ChallengeResponse> CreateChallengeAsync(string walletAddress, TimeSpan ttl, CancellationToken cancellationToken)
            {
                throw new NotImplementedException();
            }

            public Task<AuthTokensResponse> AuthenticateUserAsync(string walletAddress, Guid challengeId, string signatureBase64, CancellationToken cancellationToken)
            {
                throw new ChallengeValidationException(_status);
            }

            public Task<AuthTokensResponse> RefreshTokensAsync(string walletAddress, string refreshToken, CancellationToken cancellationToken)
            {
                throw new NotImplementedException();
            }
        }
    }
}
