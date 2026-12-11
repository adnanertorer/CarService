namespace Adoroid.CarService.Application.Common.Reporting;

public static class ReportingPeriod
{
    private static readonly TimeZoneInfo BusinessTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");
    private static readonly DateOnly EarliestDate = new(1900, 1, 1);
    public const int MaxPage = int.MaxValue / 25;

    public static DateOnly BusinessDate(DateTimeOffset timestamp) =>
        DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(timestamp, BusinessTimeZone).DateTime);

    public static bool IsValidPastDate(DateOnly date) =>
        date >= EarliestDate && date <= BusinessDate(DateTimeOffset.UtcNow);

    public static bool IsValid(DateOnly? from, DateOnly? to, int page) =>
        page >= 1 && page <= MaxPage && (from is null || from >= EarliestDate) &&
        (to is null || to >= EarliestDate) && to != DateOnly.MaxValue && !(from > to);

    public static DateTimeOffset? StartOfDay(DateOnly? day) => day is null ? null :
        new DateTimeOffset(TimeZoneInfo.ConvertTimeToUtc(day.Value.ToDateTime(TimeOnly.MinValue), BusinessTimeZone));
}
