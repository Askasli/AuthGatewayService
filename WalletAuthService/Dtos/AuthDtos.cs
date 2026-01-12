using System.ComponentModel.DataAnnotations;

namespace WalletAuthService.Dtos
{
    public class ChallengeRequest
    {
        [Required]
        public string WalletAddress { get; set; }
    }

    public class ChallengeResponse
    {
        public Guid ChallengeId { get; set; }
        public string Nonce { get; set; }
        public DateTime ExpiresAtUtc { get; set; }
    }

    public class LoginRequest
    {
        [Required]
        public string WalletAddress { get; set; }

        [Required]
        public Guid ChallengeId { get; set; }

        [Required]
        public string SignatureBase64 { get; set; }
    }

    public class AuthTokensResponse
    {
        public string AccessToken { get; set; }
        public string RefreshToken { get; set; }
    }

    public class RefreshRequest
    {
        [Required]
        public string WalletAddress { get; set; }

        [Required]
        public string RefreshToken { get; set; }
    }

    public class MeResponse
    {
        public string WalletAddress { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? LastLoginUtc { get; set; }
    }
}
