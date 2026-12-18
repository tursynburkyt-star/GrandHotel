namespace GrandHotel.Services;
public static class HotelClock {
    private static readonly TimeZoneInfo Zone=GetZone();
    private static TimeZoneInfo GetZone() {
        try{return TimeZoneInfo.FindSystemTimeZoneById("Asia/Almaty");}
        catch(TimeZoneNotFoundException){return TimeZoneInfo.Utc;}
    }
    public static DateTime Today=>TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow,Zone).Date;
    public static DateTime LocalToUtc(DateTime localDate)=>TimeZoneInfo.ConvertTimeToUtc(
        DateTime.SpecifyKind(localDate,DateTimeKind.Unspecified),Zone);
    public static DateTime LocalTime(DateTime utcDate)=>TimeZoneInfo.ConvertTimeFromUtc(
        DateTime.SpecifyKind(utcDate,DateTimeKind.Utc),Zone);
}
