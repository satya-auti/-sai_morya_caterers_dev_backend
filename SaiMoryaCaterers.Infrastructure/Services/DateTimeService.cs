using SaiMoryaCaterers.Application.Common.Interfaces;

namespace SaiMoryaCaterers.Infrastructure.Services;

public sealed class DateTimeService : IDateTimeService
{
    private static readonly TimeZoneInfo IstTimeZone = ResolveIstTimeZone();

    public DateTime UtcNow => DateTime.UtcNow;

    public DateTime IstNow => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, IstTimeZone);

    public DateTime ToIst(DateTime utcDateTime)
    {
        var utc = utcDateTime.Kind == DateTimeKind.Utc
            ? utcDateTime
            : DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, IstTimeZone);
    }

    public DateTime ToUtc(DateTime istDateTime)
    {
        var unspecified = DateTime.SpecifyKind(istDateTime, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(unspecified, IstTimeZone);
    }

    private static TimeZoneInfo ResolveIstTimeZone()
    {
        try
        {
            return TimeZoneInfo.FindSystemTimeZoneById("Asia/Kolkata");
        }
        catch (TimeZoneNotFoundException)
        {
            return TimeZoneInfo.FindSystemTimeZoneById("India Standard Time");
        }
    }
}
