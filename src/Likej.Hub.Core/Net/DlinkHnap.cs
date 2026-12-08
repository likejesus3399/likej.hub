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
