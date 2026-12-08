using System.Text;
using System.Text.Json;
using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 路由器內建的定時重啟。寫在路由器裡，程式沒開也會執行。
/// ScheduleDate：0 = 每天、1～7 = 週一到週日、空字串 = 不啟用。
/// </summary>
public static class RebootScheduleAdmin
{
    public sealed record State(bool Enabled, int Day, int Hour, int Minute)
    {
        public string Describe => !Enabled
            ? "未啟用"
            : (Day == 0 ? "每天" : "週" + new[] { "", "一", "二", "三", "四", "五", "六", "日" }[Day]) +
              " " + Hour.ToString("00") + ":" + Minute.ToString("00");
    }

    private static readonly JsonSerializerOptions Json = new() { WriteIndented = true };

    private sealed record BackupFile(int Version, long At, bool Enabled, int Day, int Hour, int Minute);

    public static async Task<State> ReadAsync(RouterConfig config, CancellationToken ct = default)
    {
        var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
        return await ReadAsync(config.Url, session, ct);
    }

    internal static async Task<State> ReadAsync(string baseUrl, DlinkHnap.Session session, CancellationToken ct)
    {
        var xml = await DlinkHnap.CallAsync(baseUrl, session, "GetScheduleReboot", "", ct);
        var date = (DlinkHnap.Tag(xml, "ScheduleDate") ?? "").Trim();
        var hour = Number(DlinkHnap.Tag(xml, "TimeHourValue"));
        var minute = Number(DlinkHnap.Tag(xml, "TimeMinuteValue"));

        var day = int.TryParse(date, out var parsed) && parsed is >= 0 and <= 7 ? parsed : -1;
        return new State(day >= 0, Math.Clamp(day, 0, 7), Math.Clamp(hour, 0, 23), Math.Clamp(minute, 0, 59));
    }

    /// <summary>day：0 = 每天、1～7 = 週一到週日；成功回傳 null。</summary>
    public static async Task<string?> SetAsync(
        RouterConfig config, int day, int hour, int minute, CancellationToken ct = default)
    {
        if (day is < 0 or > 7) return "請選擇重啟的頻率。";
        if (hour is < 0 or > 23 || minute is < 0 or > 59) return "時間格式不正確。";

        try
        {
            var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
            var before = await ReadAsync(config.Url, session, ct);
            Backup(config, before);

            await WriteAsync(config.Url, session, day, hour, minute, ct);

            var after = await ReadAsync(config.Url, session, ct);
            if (!after.Enabled || after.Day != day || after.Hour != hour || after.Minute != minute)
            {
                if (before.Enabled)
                    await WriteAsync(config.Url, session, before.Day, before.Hour, before.Minute, ct);
                else
                    await WriteAsync(config.Url, session, -1, before.Hour, before.Minute, ct);

                return "路由器沒有接受這個排程，已還原成原本的設定。";
            }

            return null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return "設定定時重啟失敗：" + ex.Message;
        }
    }

    /// <summary>取消定時重啟。</summary>
    public static async Task<string?> ClearAsync(RouterConfig config, CancellationToken ct = default)
    {
        try
        {
            var session = await DlinkHnap.LoginAsync(config.Url, config.User, config.Password, ct);
            var before = await ReadAsync(config.Url, session, ct);
            Backup(config, before);

            await WriteAsync(config.Url, session, -1, before.Hour, before.Minute, ct);

            var after = await ReadAsync(config.Url, session, ct);
            return after.Enabled ? "路由器沒有取消這個排程，請稍後再試。" : null;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return "取消失敗：" + ex.Message;
        }
    }

    private static async Task WriteAsync(
        string baseUrl, DlinkHnap.Session session, int day, int hour, int minute, CancellationToken ct)
    {
        var endMinute = minute + 1;
        var endHour = hour;
        if (endMinute > 59)
        {
            endMinute = 0;
            endHour = (hour + 1) % 24;
        }

        var inner = new StringBuilder();
        inner.Append("<Schedule><ScheduleName></ScheduleName><ScheduleInfo>");
        inner.Append("<ScheduleDate>").Append(day >= 0 ? day.ToString() : "").Append("</ScheduleDate>");
        inner.Append("<ScheduleAllDay>false</ScheduleAllDay>");
        inner.Append("<ScheduleTimeFormat>true</ScheduleTimeFormat>");
        inner.Append("<ScheduleStartTimeInfo>");
        inner.Append("<TimeHourValue>").Append(hour).Append("</TimeHourValue>");
        inner.Append("<TimeMinuteValue>").Append(minute).Append("</TimeMinuteValue>");
        inner.Append("<TimeMidDateValue>false</TimeMidDateValue>");
        inner.Append("</ScheduleStartTimeInfo>");
        inner.Append("<ScheduleEndTimeInfo>");
        inner.Append("<TimeHourValue>").Append(endHour).Append("</TimeHourValue>");
        inner.Append("<TimeMinuteValue>").Append(endMinute).Append("</TimeMinuteValue>");
        inner.Append("<TimeMidDateValue>false</TimeMidDateValue>");
        inner.Append("</ScheduleEndTimeInfo>");
        inner.Append("</ScheduleInfo></Schedule>");

        var xml = await DlinkHnap.CallAsync(baseUrl, session, "SetScheduleReboot", inner.ToString(), ct);
        var result = DlinkHnap.Tag(xml, "SetScheduleRebootResult") ?? "";
        if (result.StartsWith("ERROR", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(result);
    }

    private static int Number(string? value) => int.TryParse(value, out var n) ? n : 0;

    private static void Backup(RouterConfig config, State state)
    {
        try
        {
            RouterPaths.Ensure(config.Id);
            var file = new BackupFile(1, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
                state.Enabled, state.Day, state.Hour, state.Minute);
            File.WriteAllText(RouterPaths.RebootBackupFile(config.Id), JsonSerializer.Serialize(file, Json));
        }
        catch
        {
            // 備份失敗不影響主要流程
        }
    }
}
