using Idtp.Service.Common.Interfaces;

namespace Idtp.DBAccess.Time;

internal sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
