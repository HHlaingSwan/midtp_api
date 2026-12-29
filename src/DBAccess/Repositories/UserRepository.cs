using Idtp.DBAccess.Context;
using Idtp.Entity.Entities;
using Idtp.Entity.Enums;
using Idtp.Service.Interfaces.Repositories;
using Microsoft.EntityFrameworkCore;

namespace Idtp.DBAccess.Repositories;

internal sealed class UserRepository(AppDbContext dbContext) : IUserRepository
{
    private IQueryable<User> UsersWithRoles() =>
        dbContext.Users
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role!)
                    .ThenInclude(r => r.RolePermissions);

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        UsersWithRoles().FirstOrDefaultAsync(u => u.Id == id, cancellationToken);

    public Task<User?> GetByEmailAsync(string normalizedEmail, CancellationToken cancellationToken = default) =>
        UsersWithRoles().FirstOrDefaultAsync(u => u.Email == normalizedEmail, cancellationToken);

    public async Task<IReadOnlyDictionary<string, User>> GetByEmailsAsync(
        IReadOnlyCollection<string> normalizedEmails,
        CancellationToken cancellationToken = default)
    {
        if (normalizedEmails.Count == 0)
        {
            return new Dictionary<string, User>(StringComparer.OrdinalIgnoreCase);
        }

        var matches = await dbContext.Users
            .Where(u => u.Email != null && normalizedEmails.Contains(u.Email))
            .ToListAsync(cancellationToken);

        var dict = new Dictionary<string, User>(matches.Count, StringComparer.OrdinalIgnoreCase);
        foreach (var user in matches)
        {
            if (user.Email is not null)
            {
                dict[user.Email] = user;
            }
        }

        return dict;
    }

    public Task<User?> GetByPhoneAsync(string normalizedPhone, CancellationToken cancellationToken = default) =>
        UsersWithRoles().FirstOrDefaultAsync(u => u.Phone == normalizedPhone, cancellationToken);

    public Task<User?> GetByGoogleIdAsync(string googleId, CancellationToken cancellationToken = default) =>
        UsersWithRoles().FirstOrDefaultAsync(u => u.GoogleId == googleId, cancellationToken);

    public Task<bool> EmailExistsAsync(
        string normalizedEmail,
        Guid? excludeUserId = null,
        CancellationToken cancellationToken = default) =>
        dbContext.Users.AnyAsync(
            u => u.Email == normalizedEmail && (excludeUserId == null || u.Id != excludeUserId.Value),
            cancellationToken);

    public Task<bool> PhoneExistsAsync(
        string normalizedPhone,
        Guid? excludeUserId = null,
        CancellationToken cancellationToken = default) =>
        dbContext.Users.AnyAsync(
            u => u.Phone == normalizedPhone && (excludeUserId == null || u.Id != excludeUserId.Value),
            cancellationToken);

    public async Task<(IReadOnlyList<User> Items, int TotalCount)> ListAsync(
        UserAudience? audience,
        UserStatus? status,
        string? search,
        int offset,
        int limit,
        CancellationToken cancellationToken = default)
    {
        var query = dbContext.Users.AsQueryable();

        if (audience.HasValue)
        {
            query = query.Where(u => u.Audience == audience.Value);
        }

        if (status.HasValue)
        {
            query = query.Where(u => u.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var pattern = $"%{search}%";
            query = query.Where(u =>
                (u.Email != null && EF.Functions.ILike(u.Email, pattern)) ||
                (u.Phone != null && EF.Functions.ILike(u.Phone, pattern)) ||
                (u.DisplayName != null && EF.Functions.ILike(u.DisplayName, pattern)));
        }

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .Include(u => u.UserRoles)
                .ThenInclude(ur => ur.Role!)
                    .ThenInclude(r => r.RolePermissions)
            .OrderByDescending(u => u.CreatedAt)
            .ThenByDescending(u => u.Id)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public void Add(User user) => dbContext.Users.Add(user);

    public void AddRange(IEnumerable<User> users) => dbContext.Users.AddRange(users);

    public void Update(User user) => dbContext.Users.Update(user);

    public void UpdateRange(IEnumerable<User> users) => dbContext.Users.UpdateRange(users);
}
