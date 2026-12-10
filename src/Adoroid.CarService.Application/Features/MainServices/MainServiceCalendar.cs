namespace Adoroid.CarService.Application.Features.MainServices;

internal static class MainServiceCalendar
{
    private static readonly TimeZoneInfo BusinessTimeZone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Istanbul");

    public static DateOnly GetDay(DateTime value) => DateOnly.FromDateTime(value.Kind == DateTimeKind.Unspecified
        ? value
        : TimeZoneInfo.ConvertTimeFromUtc(value.ToUniversalTime(), BusinessTimeZone));

    public static DateTime StartOfDayUtc(DateOnly day) =>
        TimeZoneInfo.ConvertTimeToUtc(day.ToDateTime(TimeOnly.MinValue), BusinessTimeZone);
}
