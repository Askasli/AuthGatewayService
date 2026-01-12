
using FirebaseAdmin;
using Google.Apis.Auth.OAuth2;
using Google.Cloud.Firestore;

namespace WalletAuthService
{
    public class FirebaseService : IUserAccountStore
    {
        private readonly FirestoreDb _firestoreDb;
        private readonly string _collectionName;
        private readonly ILogger<FirebaseService> _logger;

        public FirebaseService(IConfiguration configuration, ILogger<FirebaseService> logger)
        {
            _logger = logger;
            var firebaseConfig = configuration.GetSection("Firebase");
            var projectId = firebaseConfig.GetValue<string>("ProjectId");
            var credentialsPath = firebaseConfig.GetValue<string>("CredentialsPath");
            _collectionName = firebaseConfig.GetValue<string>("CollectionName");

            if (string.IsNullOrEmpty(projectId) || string.IsNullOrEmpty(credentialsPath) || string.IsNullOrEmpty(_collectionName))
            {
                throw new ArgumentException("Firebase settings missing in appsettings.json");
            }

            try
            {
                var credential = GoogleCredential.FromFile(credentialsPath);
                FirebaseApp app;
                try
                {
                    app = FirebaseApp.DefaultInstance;
                }
                catch (InvalidOperationException)
                {
                    app = FirebaseApp.Create(new AppOptions
                    {
                        Credential = credential
                    }, "WalletAuthService");
                }

                _firestoreDb = FirestoreDb.Create(projectId);
                _logger.LogInformation("Firestore connected to project {ProjectId} with app {AppName}.", projectId, app.Name);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error connecting to Firestore");
                throw;
            }
        }

        public async Task AddUserAsync(UserAccount userAccount)
        {
            var docRef = _firestoreDb.Collection(_collectionName).Document(userAccount.UserId);
            await docRef.SetAsync(userAccount);
            _logger.LogInformation("User {UserId} added to Firestore.", userAccount.UserId);
        }

        public async Task<UserAccount> GetUserByWalletAddressAsync(string walletAddress)
        {
            var col = _firestoreDb.Collection(_collectionName);
            var query = col.WhereEqualTo("WalletAddress", walletAddress);
            var snapshot = await query.GetSnapshotAsync();
            if (snapshot.Count > 0)
            {
                return snapshot.Documents[0].ConvertTo<UserAccount>();
            }
            return null;
        }

        public async Task<UserAccount> GetUserByIdAsync(string userId)
        {
            var docRef = _firestoreDb.Collection(_collectionName).Document(userId);
            var snapshot = await docRef.GetSnapshotAsync();
            if (snapshot.Exists)
            {
                return snapshot.ConvertTo<UserAccount>();
            }
            return null;
        }

        public async Task UpdateRefreshTokenAsync(string userId, string refreshTokenHash, DateTime refreshTokenExpiresAt)
        {
            var docRef = _firestoreDb.Collection(_collectionName).Document(userId);
            await docRef.UpdateAsync(new Dictionary<string, object>
            {
                { "RefreshTokenHash", refreshTokenHash },
                { "RefreshTokenExpiresAt", refreshTokenExpiresAt }
            });

            _logger.LogInformation("Refresh token rotated for User {UserId} in Firestore.", userId);
        }

        public async Task UpdateLastLoginAsync(string userId, DateTime lastLoginUtc)
        {
            var docRef = _firestoreDb.Collection(_collectionName).Document(userId);
            await docRef.UpdateAsync(new Dictionary<string, object>
            {
                { "LastLoginUtc", lastLoginUtc }
            });
        }
    }
}
