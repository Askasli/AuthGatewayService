

namespace WalletAuthService.Models
{
    public class AuthChallenge
    {
        private int _isUsed;

        public Guid ChallengeId { get; init; }
        public string WalletAddress { get; init; }
        public string NonceBase64 { get; init; }
        public DateTime ExpiresAtUtc { get; init; }
        public bool IsUsed => _isUsed == 1;

        public bool TryMarkUsed()
        {
            return Interlocked.CompareExchange(ref _isUsed, 1, 0) == 0;
        }
    }
}
