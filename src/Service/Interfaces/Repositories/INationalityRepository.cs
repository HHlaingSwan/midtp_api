using Idtp.Entity.Entities;

namespace Idtp.Service.Interfaces.Repositories;

public interface INationalityRepository
{
    Task<IReadOnlyList<Nationality>> GetAllActiveCachedAsync(CancellationToken cancellationToken = default);
    Task<bool> ExistsActiveAsync(string countryCode, CancellationToken cancellationToken = default);
}
