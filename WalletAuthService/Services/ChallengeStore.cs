
using System.Collections.Concurrent;
using System.Security.Cryptography;
using WalletAuthService.Models;

namespace WalletAuthService
{
    public enum ChallengeUseStatus
    {
        Success,
        NotFound,
        Expired,
        WalletMismatch,
        AlreadyUsed
    }

    public interface IChallengeStore
    {
        AuthChallenge Create(string walletAddress, TimeSpan ttl);
        ChallengeUseStatus TryUse(Guid challengeId, string walletAddress, DateTime nowUtc, out AuthChallenge challenge);
        bool TryGet(Guid challengeId, out AuthChallenge challenge);
    }

    public class InMemoryChallengeStore : IChallengeStore
    {
        private readonly ConcurrentDictionary<Guid, AuthChallenge> _challenges = new();

        public AuthChallenge Create(string walletAddress, TimeSpan ttl)
        {
            var nonceBytes = RandomNumberGenerator.GetBytes(32);
            var challenge = new AuthChallenge
            {
                ChallengeId = Guid.NewGuid(),
                WalletAddress = walletAddress,
                NonceBase64 = Convert.ToBase64String(nonceBytes),
                ExpiresAtUtc = DateTime.UtcNow.Add(ttl)
            };

            _challenges[challenge.ChallengeId] = challenge;
            return challenge;
        }

        public ChallengeUseStatus TryUse(Guid challengeId, string walletAddress, DateTime nowUtc, out AuthChallenge challenge)
        {
            if (!_challenges.TryGetValue(challengeId, out challenge))
            {
                return ChallengeUseStatus.NotFound;
            }

            if (!string.Equals(challenge.WalletAddress, walletAddress, StringComparison.OrdinalIgnoreCase))
            {
                return ChallengeUseStatus.WalletMismatch;
            }

            if (challenge.ExpiresAtUtc <= nowUtc)
            {
                _challenges.TryRemove(challengeId, out _);
                return ChallengeUseStatus.Expired;
            }

            if (!challenge.TryMarkUsed())
            {
                return ChallengeUseStatus.AlreadyUsed;
            }

            return ChallengeUseStatus.Success;
        }

        public bool TryGet(Guid challengeId, out AuthChallenge challenge)
        {
            if (_challenges.TryGetValue(challengeId, out challenge))
            {
                if (challenge.ExpiresAtUtc <= DateTime.UtcNow)
                {
                    _challenges.TryRemove(challengeId, out _);
                    challenge = null;
                    return false;
                }

                return true;
            }

            return false;
        }
    }
}
