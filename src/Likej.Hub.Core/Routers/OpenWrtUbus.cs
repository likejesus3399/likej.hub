using System.Collections.Concurrent;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Likej.Hub.Core.Models;

namespace Likej.Hub.Core.Routers;

/// <summary>
/// OpenWrt 的 ubus JSON-RPC 用戶端，走 LuCI 的 /ubus 端點。
/// 不用開 SSH，只需要 root 密碼；session token 會快取到過期前。
/// </summary>
internal sealed class OpenWrtUbus
{
    private const string Anonymous = "00000000000000000000000000000000";

    private static readonly HttpClient Http = new()
    {
        Timeout = TimeSpan.FromSeconds(20),
    };

    private static readonly ConcurrentDictionary<string, (string Token, DateTimeOffset Expires)> Tokens = new();

    // 同一個路由器只讓一個執行緒去登入：輪詢、完整刷新與附屬查詢會同時打進來，
    // 沒有這道鎖時它們會各自送一次 login，在路由器上留下一堆用不到的 session。
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> LoginLocks = new();

    private readonly string _endpoint;
    private readonly string _user;
    private readonly string _password;
    private readonly string _key;

    public OpenWrtUbus(RouterConfig config)
    {
        _endpoint = Normalize(config.Url);
        var user = (config.User ?? "").Trim();
        // D-Link 的預設帳號是 Admin，OpenWrt 一律用 root。
        _user = user.Length == 0 || user.Equals("Admin", StringComparison.OrdinalIgnoreCase) ? "root" : user;
        _password = config.Password ?? "";
        _key = _endpoint + "|" + _user + "|" + _password;
    }

    /// <summary>這台路由器的位址（不含帳密），可以當快取的鍵。</summary>
    public string Endpoint => _endpoint;

    public static string Normalize(string? url)
    {
        var text = string.IsNullOrWhiteSpace(url) ? "http://192.168.1.1" : url.Trim();
        if (!text.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
            !text.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            text = "http://" + text;
        return text.TrimEnd('/');
    }

    /// <summary>呼叫 ubus 物件方法，回傳 result[1]；token 失效時自動重新登入一次。</summary>
    public async Task<JsonNode?> CallAsync(
        string obj, string method, IDictionary<string, object?>? args = null, CancellationToken ct = default)
    {
        var token = await TokenAsync(false, ct);
        try
        {
            return await RpcAsync(token, obj, method, args, ct);
        }
        catch (UbusException ex) when (ex.Code is -32002 or -32001)
        {
            // 只有「session 過期／不存在」才值得重新登入。
            // 6（PERMISSION_DENIED）是 ACL 沒授權，重登入也不會成功，
            // 若也重試，3 秒輪詢會變成每輪都多送一次 login、並在路由器上堆積 session。
            //
            // 只移除「剛剛失敗的那一個」token，而且不要用 force：
            // 一批並行呼叫會同時收到 -32002，若每個都強制登入就會在路由器上
            // 留下 N 個 session；這裡讓它們排隊、共用第一個人的新 token。
            if (Tokens.TryGetValue(_key, out var stale) && stale.Token == token)
                Tokens.TryRemove(_key, out _);
            token = await TokenAsync(false, ct);
            return await RpcAsync(token, obj, method, args, ct);
        }
    }

    private async Task<string> TokenAsync(bool force, CancellationToken ct)
    {
        if (!force && Tokens.TryGetValue(_key, out var cached) && cached.Expires > DateTimeOffset.UtcNow)
            return cached.Token;

        var gate = LoginLocks.GetOrAdd(_key, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(ct);
        try
        {
            // 排隊期間別的執行緒可能已經登入完成，先看一次快取再送 login。
            if (!force && Tokens.TryGetValue(_key, out cached) && cached.Expires > DateTimeOffset.UtcNow)
                return cached.Token;

            JsonNode? node;
            try
            {
                node = await RpcAsync(Anonymous, "session", "login",
                    new Dictionary<string, object?>
                    {
                        ["username"] = _user,
                        ["password"] = _password,
                    }, ct);
            }
            catch (UbusException ex)
            {
                throw new InvalidOperationException("路由器登入失敗（帳號或密碼錯誤）：" + ex.Message, ex);
            }
            catch (HttpRequestException ex)
            {
                throw new InvalidOperationException("連不上路由器：" + ex.Message, ex);
            }

            var token = Str(node?["ubus_rpc_session"]);
            if (token.Length == 0)
                throw new InvalidOperationException("路由器登入失敗（帳號或密碼錯誤）");

            Tokens[_key] = (token, DateTimeOffset.UtcNow.AddSeconds(240));
            return token;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<JsonNode?> RpcAsync(
        string session, string obj, string method, IDictionary<string, object?>? args, CancellationToken ct)
    {
        var payload = new Dictionary<string, object?>
        {
            ["jsonrpc"] = "2.0",
            ["id"] = 1,
            ["method"] = "call",
            ["params"] = new object?[] { session, obj, method, args ?? new Dictionary<string, object?>() },
        };

        using var content = new StringContent(JsonSerializer.Serialize(payload), Encoding.UTF8, "application/json");
        using var resp = await Http.PostAsync(_endpoint + "/ubus", content, ct);
        var text = await resp.Content.ReadAsStringAsync(ct);
        if (!resp.IsSuccessStatusCode)
            throw new InvalidOperationException("路由器 HTTP " + (int)resp.StatusCode + "（請確認網址是 OpenWrt 的位址）");

        JsonObject root;
        try
        {
            root = JsonNode.Parse(text)?.AsObject()
                   ?? throw new InvalidOperationException("路由器回應格式不正確");
        }
        catch (JsonException)
        {
            throw new InvalidOperationException("路由器回應不是 JSON（可能不是 OpenWrt，或網址錯誤）");
        }

        if (root["error"] is JsonObject error)
        {
            var code = Int(error["code"]);
            var message = Str(error["message"]);
            throw new UbusException(code, "路由器回報：" + (message.Length == 0 ? "未知錯誤" : message));
        }

        if (root["result"] is not JsonArray result || result.Count == 0)
            throw new InvalidOperationException("路由器回應格式不正確（沒有 result）");

        var status = Int(result[0]);
        if (status != 0)
            throw new UbusException(status,
                status == 6 ? "路由器拒絕這個操作（權限不足）" : "路由器回報錯誤碼 " + status);

        return result.Count > 1 ? result[1] : null;
    }

    public static string Str(JsonNode? node)
    {
        if (node is not JsonValue value) return "";
        if (value.TryGetValue<string>(out var text)) return text ?? "";
        return value.ToJsonString().Trim('"');
    }

    public static int Int(JsonNode? node)
    {
        if (node is not JsonValue value) return 0;
        if (value.TryGetValue<int>(out var i)) return i;
        if (value.TryGetValue<long>(out var l)) return (int)l;
        if (value.TryGetValue<double>(out var d)) return (int)d;
        if (value.TryGetValue<bool>(out var b)) return b ? 1 : 0;
        if (value.TryGetValue<string>(out var s) && int.TryParse(s, out var parsed)) return parsed;
        return 0;
    }

    public static long Long(JsonNode? node)
    {
        if (node is not JsonValue value) return 0;
        if (value.TryGetValue<long>(out var l)) return l;
        if (value.TryGetValue<int>(out var i)) return i;
        if (value.TryGetValue<double>(out var d)) return (long)d;
        if (value.TryGetValue<bool>(out var b)) return b ? 1 : 0;
        if (value.TryGetValue<string>(out var s) && long.TryParse(s, out var parsed)) return parsed;
        return 0;
    }

    public static bool Bool(JsonNode? node) => Int(node) != 0;

    /// <summary>ubus 的錯誤碼；不是 ubus 錯誤時回 0。</summary>
    public static int CodeOf(Exception ex) => (ex as UbusException)?.Code ?? 0;

    /// <summary>ubus 的「找不到」錯誤碼（file.stat 對不存在的檔案回 4）。</summary>
    public static bool IsNotFound(Exception ex) => CodeOf(ex) == 4;

    private sealed class UbusException : Exception
    {
        public int Code { get; }

        public UbusException(int code, string message) : base(message)
        {
            Code = code;
        }
    }
}
