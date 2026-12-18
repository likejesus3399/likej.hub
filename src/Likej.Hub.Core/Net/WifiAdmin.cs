using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Net;

/// <summary>
/// 無線電設定（SSID、廣播、頻道）的讀寫。
/// 密碼欄位只讀顯示（QR Code 用）：DIR-822 的 Key 是原廠自訂加密格式，寫入尚未開放。
/// </summary>
public static class WifiAdmin
{
    public static readonly int[] Channels24 = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11 };
    public static readonly int[] Channels5 = { 36, 40, 44, 48, 149, 153, 157, 161, 165 };

    public sealed record BandSettings(
        string Band,
        string RadioId,
        bool Enabled,
        string Ssid,
        bool Broadcast,
        string Mode,
        int Channel,
        int ChannelWidth,
        int TxPower,
        bool Qos,
        string Schedule,
        bool Coexistence,
        string Security,
        string Password = "")
    {
        public string ChannelText => Channel <= 0 ? "自動" : Channel.ToString();
    }

    public static int[] ChannelsFor(string band) => band == "5G" ? Channels5 : Channels24;

    public static async Task<IReadOnlyList<BandSettings>> ReadAsync(RouterConfig config, CancellationToken ct = default)
    {
        var baseUrl = BaseUrl(config);
        var session = await DlinkHnap.LoginAsync(baseUrl, User(config), config.Password, ct);
        var list = new List<BandSettings>();
        foreach (var band in new[] { "2.4G", "5G" })
        {
            var radioId = RadioId(band);
            var settings = await DlinkHnap.CallAsync(baseUrl, session, "GetWLanRadioSettings",
                "<RadioID>" + radioId + "</RadioID>", ct);
            var security = await DlinkHnap.CallAsync(baseUrl, session, "GetWLanRadioSecurity",
                "<RadioID>" + radioId + "</RadioID>", ct);
            list.Add(Parse(band, radioId, settings, security, session.PrivateKey));
        }
        return list;
    }

    /// <summary>套用後會讀回驗證；成功回傳 null，失敗回傳可以直接顯示的錯誤訊息。</summary>
    public static async Task<string?> ApplyAsync(RouterConfig config, BandSettings wanted, CancellationToken ct = default)
    {
        var ssid = (wanted.Ssid ?? "").Trim();
        if (ssid.Length is < 1 or > 32) return "SSID 長度必須是 1～32 個字元。";
        if (wanted.Channel != 0 && !ChannelsFor(wanted.Band).Contains(wanted.Channel))
            return "頻道 " + wanted.Channel + " 不適用於 " + wanted.Band + "。";

        var baseUrl = BaseUrl(config);
        var session = await DlinkHnap.LoginAsync(baseUrl, User(config), config.Password, ct);
        var radioId = RadioId(wanted.Band);

        var inner = "<RadioID>" + radioId + "</RadioID>" +
                    "<Enabled>" + Flag(wanted.Enabled) + "</Enabled>" +
                    "<RadioEnabled>" + Flag(wanted.Enabled) + "</RadioEnabled>" +
                    "<SSID>" + Xml(ssid) + "</SSID>" +
                    "<SSIDBroadcast>" + Flag(wanted.Broadcast) + "</SSIDBroadcast>" +
                    "<Mode>" + Xml(wanted.Mode) + "</Mode>" +
                    "<Channel>" + wanted.Channel + "</Channel>" +
                    "<ChannelWidth>" + wanted.ChannelWidth + "</ChannelWidth>" +
                    "<TXPower>" + wanted.TxPower + "</TXPower>" +
                    "<QoS>" + Flag(wanted.Qos) + "</QoS>" +
                    "<ScheduleName>" + Xml(wanted.Schedule) + "</ScheduleName>" +
                    "<Coexistence>" + Flag(wanted.Coexistence) + "</Coexistence>";

        var result = await DlinkHnap.CallAsync(baseUrl, session, "SetWLanRadioSettings", inner, ct);
        var status = (DlinkHnap.Tag(result, "SetWLanRadioSettingsResult") ?? "").Trim();
        if (!status.Equals("OK", StringComparison.OrdinalIgnoreCase))
            return "路由器拒絕設定：" + (status.Length > 0 ? status : "未知錯誤");

        // 設定可能不是立即生效；稍等一下再讀回來確認，避免顯示成功但其實沒套用。
        await Task.Delay(700, ct);
        var settings = await DlinkHnap.CallAsync(baseUrl, session, "GetWLanRadioSettings",
            "<RadioID>" + radioId + "</RadioID>", ct);
        var security = await DlinkHnap.CallAsync(baseUrl, session, "GetWLanRadioSecurity",
            "<RadioID>" + radioId + "</RadioID>", ct);
        var after = Parse(wanted.Band, radioId, settings, security, session.PrivateKey);

        if (after.Enabled != wanted.Enabled)
            return wanted.Band + " 的啟用狀態沒有成功寫入（目前：" + (after.Enabled ? "開啟" : "關閉") + "）。";
        if (!wanted.Enabled) return null;
        if (!string.Equals(after.Ssid, ssid, StringComparison.Ordinal))
            return wanted.Band + " 的 SSID 沒有成功寫入（目前：" + after.Ssid + "）。";
        if (after.Broadcast != wanted.Broadcast)
            return wanted.Band + " 的 SSID 廣播設定沒有成功寫入。";
        if (wanted.Channel != 0 && after.Channel != wanted.Channel)
            return wanted.Band + " 的頻道沒有成功寫入（目前：" + after.ChannelText + "）。";
        return null;
    }

    public static string RadioId(string band) => band == "5G" ? "5GHZ" : "2.4GHZ";

    private static BandSettings Parse(
        string band, string radioId, string settings, string security, string privateKey)
    {
        string Text(string tag) => (DlinkHnap.Tag(settings, tag) ?? "").Trim();
        int Number(string tag) => int.TryParse(DlinkHnap.Tag(settings, tag), out var value) ? value : 0;
        bool FlagOf(string tag) => string.Equals(DlinkHnap.Tag(settings, tag), "true", StringComparison.OrdinalIgnoreCase);

        var typeRaw = (DlinkHnap.Tag(security, "Type") ?? "").Trim();
        var encRaw = (DlinkHnap.Tag(security, "Encryption") ?? "").Trim();
        var type = typeRaw.Replace("OR", "/");
        var enc = encRaw.Replace("ORA", "/A");
        var secure = string.Join(" · ", new[] { type, enc }.Where(x => x.Length > 0));
        var securityEnabled = DlinkHnap.Tag(security, "Enabled") is { } secEnabled
            ? string.Equals(secEnabled, "true", StringComparison.OrdinalIgnoreCase)
            : true;
        var isOpen = !securityEnabled ||
                     typeRaw.Equals("OPEN", StringComparison.OrdinalIgnoreCase) ||
                     typeRaw.Equals("NONE", StringComparison.OrdinalIgnoreCase) ||
                     typeRaw.Length == 0;
        if (isOpen) secure = "OPEN";
        var schedule = Text("ScheduleName");

        var password = "";
        var keyRaw = (DlinkHnap.Tag(security, "Key") ?? "").Trim();
        if (!isOpen && keyRaw.Length > 0)
        {
            try { password = DlinkHnap.DecryptWifiKey(keyRaw, privateKey); }
            catch { password = ""; }
        }

        return new BandSettings(
            band, radioId,
            FlagOf("Enabled"), Text("SSID"), FlagOf("SSIDBroadcast"),
            Text("Mode"), Number("Channel"), Number("ChannelWidth"), Number("TXPower"),
            FlagOf("QoS"), schedule.Length > 0 ? schedule : "ALWAYS", FlagOf("Coexistence"),
            secure, password);
    }

    private static string BaseUrl(RouterConfig config) =>
        string.IsNullOrWhiteSpace(config.Url) ? "http://192.168.1.1" : config.Url.Trim().TrimEnd('/');

    private static string User(RouterConfig config) =>
        string.IsNullOrWhiteSpace(config.User) ? "Admin" : config.User.Trim();

    private static string Flag(bool value) => value ? "true" : "false";

    private static string Xml(string? value) =>
        (value ?? "").Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;").Replace("\"", "&quot;");
}
