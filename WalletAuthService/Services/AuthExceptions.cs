

namespace WalletAuthService
{
    public class ChallengeValidationException : Exception
    {
        public ChallengeUseStatus Status { get; }

        public ChallengeValidationException(ChallengeUseStatus status)
            : base($"Challenge validation failed: {status}.")
        {
            Status = status;
        }
    }

    public class UserNotFoundException : Exception
    {
        public string WalletAddress { get; }

        public UserNotFoundException(string walletAddress)
            : base($"User not found for wallet {walletAddress}.")
        {
            WalletAddress = walletAddress;
        }
    }
}
