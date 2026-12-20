namespace SaiMoryaCaterers.Application.Common.Interfaces;

public interface IDateTimeService
{
    DateTime UtcNow { get; }
    DateTime IstNow { get; }
    DateTime ToIst(DateTime utcDateTime);
    DateTime ToUtc(DateTime istDateTime);
}
