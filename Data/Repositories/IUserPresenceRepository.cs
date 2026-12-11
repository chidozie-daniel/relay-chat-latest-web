using RelayChat.Web.Models;

namespace RelayChat.Web.Data.Repositories
{
    public interface IUserPresenceRepository
    {
        UserPresence GetByUserId(int userId);
        void Add(UserPresence presence);
        void Update(UserPresence presence);
        void Remove(int userId);
        System.Collections.Generic.List<UserPresence> GetOnlineUsers();
        void SetSessionStatus(int userId, string sessionId, string ipAddress, bool online);
        void RefreshExpiredSessions();
    }
}