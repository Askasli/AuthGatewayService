using System.Collections.Concurrent;

namespace WalletAuthService
{
    public interface IInMemoryUserCache
    {
        void StoreUserSession(string userId, UserSession session);
        UserSession GetUserSession(string userId);
        void RemoveUserSession(string userId);
    }

    public class InMemoryUserCache : IInMemoryUserCache
    {
        private readonly ConcurrentDictionary<string, UserSession> _sessions = new ConcurrentDictionary<string, UserSession>();

        public void StoreUserSession(string userId, UserSession session)
        {
            _sessions[userId] = session;
        }

        public UserSession GetUserSession(string userId)
        {
            _sessions.TryGetValue(userId, out var session);
            return session;
        }

        public void RemoveUserSession(string userId)
        {
            _sessions.TryRemove(userId, out _);
        }
    }

    public class UserSession
    {
        public string UserId { get; set; }
        public string WalletAddress { get; set; }
        public DateTime LastActivity { get; set; } = DateTime.UtcNow;
    }
}
