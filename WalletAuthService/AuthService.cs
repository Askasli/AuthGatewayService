using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using NSec.Cryptography;
using Microsoft.IdentityModel.Tokens;

using WalletAuthService.Dtos;

namespace WalletAuthService
{
    public class AuthService : IAuthService
    {
        private readonly IConfiguration _configuration;
        private readonly IUserAccountStore _userAccountStore;
        private readonly IChallengeStore _challengeStore;
        private readonly ILogger<AuthService> _logger;

        public AuthService(
            IConfiguration configuration,
            IUserAccountStore userAccountStore,
            IChallengeStore challengeStore,
            ILogger<AuthService> logger)
        {
            _configuration = configuration;
            _userAccountStore = userAccountStore;
            _challengeStore = challengeStore;
            _logger = logger;
        }

        public Task<ChallengeResponse> CreateChallengeAsync(string walletAddress, TimeSpan ttl, CancellationToken cancellationToken)
        {
            var challenge = _challengeStore.Create(walletAddress, ttl);
            _logger.LogInformation("Challenge created for wallet {WalletAddress} with id {ChallengeId}.", walletAddress, challenge.ChallengeId);

            var response = new ChallengeResponse
            {
                ChallengeId = challenge.ChallengeId,
                Nonce = challenge.NonceBase64,
                ExpiresAtUtc = challenge.ExpiresAtUtc
            };

            return Task.FromResult(response);
        }

        public async Task<AuthTokensResponse> AuthenticateUserAsync(
            string walletAddress,
            Guid challengeId,
            string signatureBase64,
            CancellationToken cancellationToken)
        {
            _logger.LogInformation("Authenticating wallet {WalletAddress} with challenge {ChallengeId}.", walletAddress, challengeId);

            var challengeStatus = _challengeStore.TryUse(challengeId, walletAddress, DateTime.UtcNow, out var challenge);
            if (challengeStatus != ChallengeUseStatus.Success)
            {
                throw new ChallengeValidationException(challengeStatus);
            }

            if (!VerifySignature(walletAddress, signatureBase64, challenge.NonceBase64))
            {
                _logger.LogWarning("Invalid signature for wallet {WalletAddress}.", walletAddress);
                throw new UnauthorizedAccessException("Invalid signature.");
            }

            var userAccount = await _userAccountStore.GetUserByWalletAddressAsync(walletAddress);
            if (userAccount == null)
            {
                userAccount = new UserAccount
                {
                    UserId = walletAddress,
                    WalletAddress = walletAddress,
                    CreatedAt = DateTime.UtcNow,
                    LastLoginUtc = DateTime.UtcNow
                };
                await _userAccountStore.AddUserAsync(userAccount);
                _logger.LogInformation("Created new UserAccount in Firebase for {WalletAddress}.", walletAddress);
            }
            else
            {
                await _userAccountStore.UpdateLastLoginAsync(userAccount.UserId, DateTime.UtcNow);
            }

            var accessToken = GenerateAccessToken(walletAddress);
            var (refreshToken, refreshExp, refreshHash) = GenerateRefreshToken();

            await _userAccountStore.UpdateRefreshTokenAsync(userAccount.UserId, refreshHash, refreshExp);

            return new AuthTokensResponse
            {
                AccessToken = accessToken,
                RefreshToken = refreshToken
            };
        }

        public async Task<AuthTokensResponse> RefreshTokensAsync(string walletAddress, string refreshToken, CancellationToken cancellationToken)
        {
            var userAccount = await _userAccountStore.GetUserByWalletAddressAsync(walletAddress);
            if (userAccount == null)
            {
                _logger.LogWarning("Refresh token attempt for missing wallet {WalletAddress}.", walletAddress);
                throw new UserNotFoundException(walletAddress);
            }

            if (userAccount.RefreshTokenExpiresAt <= DateTime.UtcNow || string.IsNullOrEmpty(userAccount.RefreshTokenHash))
            {
                _logger.LogWarning("Refresh token expired for wallet {WalletAddress}.", walletAddress);
                throw new UnauthorizedAccessException("Refresh token expired.");
            }

            var incomingHash = HashRefreshToken(refreshToken);
            if (!CryptographicOperations.FixedTimeEquals(
                    Convert.FromBase64String(incomingHash),
                    Convert.FromBase64String(userAccount.RefreshTokenHash)))
            {
                _logger.LogWarning("Refresh token mismatch for wallet {WalletAddress}.", walletAddress);
                throw new UnauthorizedAccessException("Invalid refresh token.");
            }

            var accessToken = GenerateAccessToken(walletAddress);
            var (newRefresh, newRefreshExp, newRefreshHash) = GenerateRefreshToken();

            await _userAccountStore.UpdateRefreshTokenAsync(userAccount.UserId, newRefreshHash, newRefreshExp);

            return new AuthTokensResponse
            {
                AccessToken = accessToken,
                RefreshToken = newRefresh
            };
        }

        private bool VerifySignature(string walletAddress, string signatureBase64, string nonceBase64)
        {
            try
            {
                var msgBytes = Convert.FromBase64String(nonceBase64);
                var sigBytes = Convert.FromBase64String(signatureBase64);
                var pubKeyBytes = HexToBytes(walletAddress);

                if (pubKeyBytes.Length != 32 || sigBytes.Length != 64)
                    return false;

                var alg = SignatureAlgorithm.Ed25519;
                var publicKey = PublicKey.Import(alg, pubKeyBytes, KeyBlobFormat.RawPublicKey);
                return alg.Verify(publicKey, msgBytes, sigBytes);
            }
            catch
            {
                return false;
            }
        }

        private string GenerateAccessToken(string walletAddress)
        {
            var jwtSec = _configuration.GetSection("Jwt");
            var secret = jwtSec["Secret"];
            var issuer = jwtSec["Issuer"];
            var audience = jwtSec["Audience"];
            var lifeMin = int.Parse(jwtSec["AccessTokenLifetimeMinutes"] ?? "60");

            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, walletAddress),
                new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
            };

            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secret));
            var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

            var token = new JwtSecurityToken(
                issuer,
                audience,
                claims,
                expires: DateTime.UtcNow.AddMinutes(lifeMin),
                signingCredentials: creds
            );

            return new JwtSecurityTokenHandler().WriteToken(token);
        }

        private (string refreshToken, DateTime expiresAt, string refreshHash) GenerateRefreshToken()
        {
            var tokenBytes = RandomNumberGenerator.GetBytes(64);
            var token = Convert.ToBase64String(tokenBytes);
            var days = _configuration.GetSection("Jwt").GetValue<int>("RefreshTokenLifetimeDays", 7);
            var exp = DateTime.UtcNow.AddDays(days);
            var hash = HashRefreshToken(token);
            return (token, exp, hash);
        }

        public static string HashRefreshToken(string refreshToken)
        {
            var hashBytes = SHA256.HashData(Encoding.UTF8.GetBytes(refreshToken));
            return Convert.ToBase64String(hashBytes);
        }

        private static byte[] HexToBytes(string hex)
        {
            if (string.IsNullOrEmpty(hex))
            {
                return Array.Empty<byte>();
            }

            if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase))
            {
                hex = hex.Substring(2);
            }

            if (hex.Length % 2 != 0)
            {
                throw new ArgumentException("Invalid hex string length.");
            }

            var result = new byte[hex.Length / 2];
            for (var i = 0; i < hex.Length; i += 2)
            {
                result[i / 2] = Convert.ToByte(hex.Substring(i, 2), 16);
            }
            return result;
        }
    }
}
