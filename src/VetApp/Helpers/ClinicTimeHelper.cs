namespace VetApp.Helpers;

public static class ClinicTimeHelper
{
    private static readonly TimeZoneInfo ClinicTimeZone = ResolveIstanbulTimeZone();

    public static DateTime Now => TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ClinicTimeZone);
    public static DateOnly Today => DateOnly.FromDateTime(Now);
    public static TimeOnly CurrentTime => TimeOnly.FromDateTime(Now);

    public static DateTime FromUtc(DateTime utcDateTime) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utcDateTime, DateTimeKind.Utc), ClinicTimeZone);

    private static TimeZoneInfo ResolveIstanbulTimeZone()
    {
        string[] candidateIds = ["Europe/Istanbul", "Turkey Standard Time"];
        foreach (var id in candidateIds)
        {
            try
            {
                return TimeZoneInfo.FindSystemTimeZoneById(id);
            }
            catch (TimeZoneNotFoundException)
            {
            }
            catch (InvalidTimeZoneException)
            {
            }
        }

        // Konteyner veya eksik TZ verisi durumunda Türkiye'nin sabit UTC+3 saat dilimine düş.
        return TimeZoneInfo.CreateCustomTimeZone("Turkey", TimeSpan.FromHours(3), "Turkey Time", "Turkey Time");
    }
}
