using Idtp.Entity.Common;

namespace Idtp.Service.Services;

public static class ConcurrencyGuard
{
    public static AppError? Check(IVersionedEntity entity, uint? expectedVersion)
    {
        ArgumentNullException.ThrowIfNull(entity);

        if (expectedVersion.HasValue && entity.Version != expectedVersion.Value)
        {
            return AppError.Conflict(
                "concurrency_conflict",
                "This record was modified by another request. Please refresh and try again.");
        }

        return null;
    }
}
