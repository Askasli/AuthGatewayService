
using Google.Cloud.Firestore;

namespace WalletAuthService
{
    [FirestoreData]
    public class UserAccount
    {
        [FirestoreProperty]
        public string UserId { get; set; }

        [FirestoreProperty]
        public string WalletAddress { get; set; }

        [FirestoreProperty]
        public DateTime CreatedAt { get; set; }

        [FirestoreProperty]
        public string RefreshTokenHash { get; set; }
        [FirestoreProperty]
        public DateTime RefreshTokenExpiresAt { get; set; }

        [FirestoreProperty]
        public DateTime? LastLoginUtc { get; set; }

        [FirestoreProperty]
        public bool IsActive { get; set; } = true;
    }
}
