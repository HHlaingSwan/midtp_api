namespace Idtp.Service.Common.Models;

/// <summary>
/// Lean mutation response returning only the affected record's identifier,
/// current status (when applicable), and optimistic-concurrency version.
/// Callers needing full hydrated state should invalidate queries and refetch GET.
/// </summary>
public sealed record MutationResultDto(
    Guid Id,
    string? Status = null,
    uint? Version = null);
