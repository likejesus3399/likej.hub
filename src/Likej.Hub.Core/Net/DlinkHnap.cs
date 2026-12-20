using System.Net.Http;
using System.Security;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Likej.Hub.Core.Net;

/// <summary>D-Link 的本機 HNAP（SOAP）用戶端，流程和 Android 版相同。</summary>
public static class DlinkHnap
{
    private const string Ns = "http://purenetworks.com/HNAP1/";

    private static readonly HttpClient Client = new()
    {
        Timeout = TimeSpan.FromSeconds(10),
    };

    public sealed record Session(string Cookie, string PrivateKey);

    public static async Task<Session> LoginAsync(string baseUrl, string user, string pass, CancellationToken ct = default)
    {
        var url = Normalize(baseUrl);
        var who = string.IsNullOrWhiteSpace(user) ? "Admin" : user.Trim();
        var first = await PostAsync(url, "Login",
            "<Action>request</Action><Username>" + SecurityElement.Escape(who) + "</Username>" +
            "<LoginPassword></LoginPassword><Captcha></Captcha>", null, ct);

        var challenge = Tag(first, "Challenge") ?? throw new InvalidOperationException("不是 HNAP 裝置（找不到 Challenge）");
        var cookie = Tag(first, "Cookie") ?? throw new InvalidOperationException("路由器沒有回應 Cookie");
        var publicKey = Tag(first, "PublicKey") ?? throw new InvalidOperationException("路由器沒有回應 PublicKey");
        var privateKey = HmacHex(publicKey + pass, challenge);
        var loginPassword = HmacHex(privateKey, challenge);

        var second = await PostAsync(url, "Login",
            "<Action>login</Action><Username>" + SecurityElement.Escape(who) + "</Username>" +
            "<LoginPassword>" + loginPassword + "</LoginPassword><Captcha></Captcha>",
            new Session(cookie, privateKey), ct);

        var result = Tag(second, "LoginResult") ?? "";
        if (!result.Equals("OK", StringComparison.OrdinalIgnoreCase) &&
            !result.Equals("success", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("路由器登入失敗（帳號或密碼錯誤）");
        }

        return new Session(cookie, privateKey);
    }

    public static async Task<string> CallAsync(string baseUrl, Session session, string action, string inner = "", CancellationToken ct = default)
    {
        var url = Normalize(baseUrl);
        var xml = await PostAsync(url, action, inner, session, ct);
        var result = Tag(xml, action + "Result");
        if (result != null && result.Equals("ERROR", StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("路由器拒絕 " + action);
        return xml;
    }

    /// <summary>
    /// 呼叫 LikeJ 韌體網頁 API（<c>/likej/api.php?query</c>）。使用 HNAP 登入後的
    /// Cookie／PrivateKey，以 HMAC-MD5(PrivateKey, ts + uid) 產生 HNAP_AUTH。
    /// </summary>
    public static async Task<string> LikeJApiGetAsync(
        string baseUrl, Session session, string query, CancellationToken ct = default)
    {
        var url = Normalize(baseUrl);
        var stamp = (DateTimeOffset.UtcNow.ToUnixTimeSeconds() % 2000000000).ToString();
        var auth = HmacHex(session.PrivateKey, stamp + session.Cookie) + " " + stamp;

        using var req = new HttpRequestMessage(HttpMethod.Get, url + "/likej/api.php?" + query);
        req.Headers.TryAddWithoutValidation("HNAP_AUTH", auth);
        req.Headers.TryAddWithoutValidation("Cookie", "uid=" + session.Cookie);

        using var resp = await Client.SendAsync(req, HttpCompletionOption.ResponseContentRead, ct);
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException("路由器 HTTP " + (int)resp.StatusCode);
        return await resp.Content.ReadAsStringAsync(ct);
    }

    private static async Task<string> PostAsync(string baseUrl, string action, string inner, Session? session, CancellationToken ct)
    {
        var soapAction = "\"" + Ns + action + "\"";
        var stamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString();
        var authKey = session?.PrivateKey ?? "withoutloginkey";
        var auth = HmacHex(authKey, stamp + soapAction) + " " + stamp;
        var envelope = "<?xml version=\"1.0\" encoding=\"utf-8\"?>" +
            "<soap:Envelope xmlns:xsi=\"http://www.w3.org/2001/XMLSchema-instance\" " +
            "xmlns:xsd=\"http://www.w3.org/2001/XMLSchema\" " +
            "xmlns:soap=\"http://schemas.xmlsoap.org/soap/envelope/\"><soap:Body>" +
            "<" + action + " xmlns=\"" + Ns + "\">" + inner + "</" + action + ">" +
            "</soap:Body></soap:Envelope>";

        using var req = new HttpRequestMessage(HttpMethod.Post, baseUrl + "/HNAP1/")
        {
            Content = new StringContent(envelope, Encoding.UTF8, "text/xml"),
        };
        req.Headers.TryAddWithoutValidation("SOAPAction", soapAction);
        req.Headers.TryAddWithoutValidation("HNAP_AUTH", auth);
        if (session != null) req.Headers.TryAddWithoutValidation("Cookie", "uid=" + session.Cookie);

        using var resp = await Client.SendAsync(req, HttpCompletionOption.ResponseContentRead, ct);
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException("路由器 HTTP " + (int)resp.StatusCode);
        return await resp.Content.ReadAsStringAsync(ct);
    }

    public static string? Tag(string xml, string name)
    {
        var m = Regex.Match(xml, "<" + name + ">(.*?)</" + name + ">", RegexOptions.Singleline);
        if (!m.Success) return null;
        var value = m.Groups[1].Value.Trim();
        return value.Length == 0 ? null : value;
    }

    public static List<string> Blocks(string xml, string name) =>
        Regex.Matches(xml, "<" + name + ">(.*?)</" + name + ">", RegexOptions.Singleline)
            .Select(m => m.Groups[1].Value)
            .ToList();

    public static string? Pick(string xml, params string[] names)
    {
        foreach (var name in names)
        {
            var value = Tag(xml, name);
            if (value != null) return value;
        }
        return null;
    }

    // DIR-822 的 Wi-Fi Key 不是標準 AES：原廠 AES.js 把 32 hex 字元的 PrivateKey
    // 讀成 32 bytes（後 16 bytes 為 0），每塊只做一輪
    // AddRoundKey（零）→ ShiftRows(Inv) → SubBytes(Inv) → AddRoundKey（前 16 bytes key）。
    // 這裡照原廠行為解密，僅用來顯示／產生 QR Code，不寫回路由器。
    private static readonly byte[] AesSbox =
    {
        99,124,119,123,242,107,111,197,48,1,103,43,254,215,171,118,
        202,130,201,125,250,89,71,240,173,212,162,175,156,164,114,192,
        183,253,147,38,54,63,247,204,52,165,229,241,113,216,49,21,4,199,
        35,195,24,150,5,154,7,18,128,226,235,39,178,117,9,131,44,26,27,
        110,90,160,82,59,214,179,41,227,47,132,83,209,0,237,32,252,177,
        91,106,203,190,57,74,76,88,207,208,239,170,251,67,77,51,133,69,
        249,2,127,80,60,159,168,81,163,64,143,146,157,56,245,188,182,
        218,33,16,255,243,210,205,12,19,236,95,151,68,23,196,167,126,
        61,100,93,25,115,96,129,79,220,34,42,144,136,70,238,184,20,222,
        94,11,219,224,50,58,10,73,6,36,92,194,211,172,98,145,149,228,
        121,231,200,55,109,141,213,78,169,108,86,244,234,101,122,174,8,
        186,120,37,46,28,166,180,198,232,221,116,31,75,189,139,138,112,
        62,181,102,72,3,246,14,97,53,87,185,134,193,29,158,225,248,152,
        17,105,217,142,148,155,30,135,233,206,85,40,223,140,161,137,13,
        191,230,66,104,65,153,45,15,176,84,187,22
    };

    private static readonly byte[] AesSboxInv = BuildInvSbox();
    private static readonly int[] ShiftRows = { 0, 5, 10, 15, 4, 9, 14, 3, 8, 13, 2, 7, 12, 1, 6, 11 };
    private static readonly int[] ShiftRowsInv = BuildInvShiftRows();

    private static byte[] BuildInvSbox()
    {
        var inv = new byte[256];
        for (var i = 0; i < 256; i++) inv[AesSbox[i]] = (byte)i;
        return inv;
    }

    private static int[] BuildInvShiftRows()
    {
        var inv = new int[16];
        for (var i = 0; i < 16; i++) inv[ShiftRows[i]] = i;
        return inv;
    }

    public static string DecryptWifiKey(string cipherHex, string privateKey)
    {
        var key = ParseFixedHex(privateKey, 32);
        var cipher = ParseFixedHex(cipherHex, 64);
        var plain = new byte[64];
        for (var block = 0; block < 4; block++)
        {
            var state = new byte[16];
            Array.Copy(cipher, block * 16, state, 0, 16);
            for (var i = 0; i < 16; i++) state[i] ^= key[16 + i];
            var copy = (byte[])state.Clone();
            for (var i = 0; i < 16; i++) state[i] = copy[ShiftRowsInv[i]];
            for (var i = 0; i < 16; i++) state[i] = AesSboxInv[state[i]];
            for (var i = 0; i < 16; i++) state[i] ^= key[i];
            Array.Copy(state, 0, plain, block * 16, 16);
        }
        var chars = new List<char>(64);
        foreach (var b in plain)
        {
            if (b == 0) break;
            chars.Add((char)b);
        }
        return new string(chars.ToArray());
    }

    private static byte[] ParseFixedHex(string? hex, int count)
    {
        var bytes = new byte[count];
        if (string.IsNullOrWhiteSpace(hex)) return bytes;
        var text = hex.Trim();
        var available = Math.Min(count, text.Length / 2);
        for (var i = 0; i < available; i++)
        {
            if (byte.TryParse(text.AsSpan(i * 2, 2), System.Globalization.NumberStyles.HexNumber,
                    System.Globalization.CultureInfo.InvariantCulture, out var value))
                bytes[i] = value;
        }
        return bytes;
    }

    private static string HmacHex(string key, string msg)
    {
        using var hmac = new HMACMD5(Encoding.UTF8.GetBytes(key));
        return Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(msg)));
    }

    private static string Normalize(string baseUrl)
    {
        var url = string.IsNullOrWhiteSpace(baseUrl) ? "http://192.168.1.1" : baseUrl.Trim().TrimEnd('/');
        return url;
    }
}
