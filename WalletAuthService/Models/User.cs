

namespace WalletAuthService.Models
{
    public class User
    {
        public string WalletAddress { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime? LastLoginUtc { get; set; }
    }
}
