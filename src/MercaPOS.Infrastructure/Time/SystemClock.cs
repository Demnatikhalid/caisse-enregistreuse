using MercaPOS.Domain.Interfaces;

namespace MercaPOS.Infrastructure.Time;

public sealed class SystemClock : IClock
{
    public DateTime UtcNow => DateTime.UtcNow;
}
