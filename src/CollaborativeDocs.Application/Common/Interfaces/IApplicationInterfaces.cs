using CollaborativeDocs.Contracts.Documents;
using CollaborativeDocs.Domain.Entities;

namespace CollaborativeDocs.Application.Common.Interfaces;

public interface IJwtTokenGenerator
{
    string GenerateAccessToken(User user);
    string GenerateRefreshToken();
    int AccessTokenExpirationSeconds { get; }
}

public interface IPasswordHasher
{
    string HashPassword(string password);
    bool VerifyPassword(string password, string passwordHash);
}

public interface ICurrentUserService
{
    Guid? UserId { get; }
    string? Email { get; }
    bool IsAuthenticated { get; }
}

public interface ICacheService
{
    Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default);
    Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default);
    Task RemoveAsync(string key, CancellationToken cancellationToken = default);
    Task RemoveByPrefixAsync(string prefixKey, CancellationToken cancellationToken = default);
}

public interface IRealtimeNotifier
{
    Task BroadcastYjsUpdateAsync(Guid documentId, byte[] updateDelta, string senderConnectionId, CancellationToken cancellationToken = default);
    Task BroadcastPresenceAsync(Guid documentId, string username, bool isJoining, CancellationToken cancellationToken = default);
    Task BroadcastCursorAsync(Guid documentId, CursorPositionDto cursor, string senderConnectionId, CancellationToken cancellationToken = default);
}
