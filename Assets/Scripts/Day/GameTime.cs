public static class GameTime
{
    public static int Day => DayManager.Instance != null ? DayManager.Instance.Day : 1;
    public static float Hour => DayManager.Instance != null ? DayManager.Instance.Hour : 0f;
    public static float TotalHours => (Day - 1) * 24f + Hour;
    public static float HoursPerRealSecond => DayManager.Instance != null ? DayManager.Instance.HoursPerRealSecond : 0f;
}
