namespace Idtp.Service.Common.Interfaces;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
