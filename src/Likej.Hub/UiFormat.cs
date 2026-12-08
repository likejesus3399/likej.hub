using System.Globalization;

namespace Likej.Hub;

public static class UiFormat
{
    public static string Speed(double mbps)
    {
        if (mbps <= 0) return "--";
        return mbps >= 1000
            ? (mbps / 1000).ToString("0.0", CultureInfo.InvariantCulture) + " Gbps"
            : mbps.ToString("0.0", CultureInfo.InvariantCulture) + " Mbps";
    }

    public static string Human(long bytes)
    {
        var n = (double)bytes;
        var units = new[] { "B", "KB", "MB", "GB", "TB" };
        var i = 0;
        while (n >= 1024 && i < units.Length - 1)
        {
            n /= 1024;
            i++;
        }
        return n >= 100
            ? n.ToString("0", CultureInfo.InvariantCulture) + " " + units[i]
            : n.ToString("0.0", CultureInfo.InvariantCulture) + " " + units[i];
    }

    public static string Short(TimeSpan span)
    {
        var seconds = (int)Math.Round(span.TotalSeconds);
        if (seconds < 60) return Math.Max(seconds, 0) + " 秒";
        return Duration((long)span.TotalMilliseconds);
    }

    public static string Duration(long ms)
    {
        var minutes = Math.Max(0, ms / 60_000L);
        if (minutes < 1) return "不到 1 分鐘";
        if (minutes < 60) return minutes + " 分鐘";
        if (minutes < 1440) return (minutes / 60) + " 小時 " + (minutes % 60) + " 分";
        return (minutes / 1440) + " 天 " + ((minutes % 1440) / 60) + " 小時";
    }

    public static string Time(long unixMs) =>
        DateTimeOffset.FromUnixTimeMilliseconds(unixMs).LocalDateTime.ToString("MM/dd HH:mm");
}
