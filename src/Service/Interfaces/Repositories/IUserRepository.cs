using Idtp.Entity.Entities;
using Idtp.Entity.Enums;

namespace Idtp.Service.Interfaces.Repositories;

public interface IUserRepository
{
    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default);
    Task<IReadOnlyDictionary<string, User>> GetByEmailsAsync(
        IReadOnlyCollection<string> normalizedEmails,
        CancellationToken cancellationToken = default);
    Task<User?> GetByPhoneAsync(string normalizedPhone, CancellationToken cancellationToken = default);
    Task<User?> GetByGoogleIdAsync(string googleId, CancellationToken cancellationToken = default);
    Task<bool> EmailExistsAsync(string normalizedEmail, Guid? excludeUserId = null, CancellationToken cancellationToken = default);
    Task<bool> PhoneExistsAsync(string normalizedPhone, Guid? excludeUserId = null, CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<User> Items, int TotalCount)> ListAsync(
        UserAudience? audience,
        UserStatus? status,
        string? search,
        int offset,
        int limit,
        CancellationToken cancellationToken = default);
    void Add(User user);
    void AddRange(IEnumerable<User> users);
    void Update(User user);
    void UpdateRange(IEnumerable<User> users);
}
