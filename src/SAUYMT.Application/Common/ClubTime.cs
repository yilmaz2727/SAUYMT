using SAUYMT.Domain.Common;

namespace SAUYMT.Application.Common;

public static class ClubTime
{
    public static TimeZoneInfo Istanbul { get; } = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    public static DateTime Local(DateTimeOffset utc) => TimeZoneInfo.ConvertTime(utc, Istanbul).DateTime;
    public static DateTimeOffset ToUtc(DateTime local)
    {
        var unspecified = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        if (Istanbul.IsInvalidTime(unspecified)) throw new BusinessRuleException("Geçersiz yerel saat.");
        return new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(unspecified, Istanbul), TimeSpan.Zero);
    }
}
