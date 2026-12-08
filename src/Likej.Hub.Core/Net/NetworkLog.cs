using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Likej.Hub.Core;

namespace Likej.Hub.Core.Net;

public enum NetEventKind
{
    Drop,
    Association,
    Dhcp,
    System,
    Other,
}

/// <summary>一行路由器紀錄整理後的結果。</summary>
public sealed record NetEvent(
    DateTimeOffset At,
    NetEventKind Kind,
    string Source,
    string Message,
    string SrcIp = "",
    string DstIp = "",
    string Proto = "",
    int SrcPort = 0,
    int DstPort = 0,
    string Mac = "",
    string Reason = "")
{
    public string KindText => Kind switch
    {
        NetEventKind.Drop => "攔截",
        NetEventKind.Association => "連線",
        NetEventKind.Dhcp => "配發",
        NetEventKind.System => "系統",
        _ => "其他",
    };

    public string Target => DstIp.Length == 0
        ? ""
        : DstPort > 0 ? DstIp + ":" + DstPort : DstIp;

    public string DeviceKey => Mac.Length > 0 ? Mac : SrcIp.Length > 0 ? SrcIp : DstIp.Length > 0 ? DstIp : "router";

    public string TimeText => At.ToLocalTime().ToString("HH:mm:ss");
}

/// <summary>單一裝置的累計統計（全部在記憶體中以 O(1) 維護，不掃檔案）。</summary>
public sealed class NetDeviceStat
{
    public string Key { get; set; } = "";
    public string Mac { get; set; } = "";
    public string Ip { get; set; } = "";
    public DateTimeOffset First { get; set; }
    public DateTimeOffset Last { get; set; }
    public int Drops { get; set; }
    public int Associates { get; set; }
    public int Dhcp { get; set; }
    public string TopDestination { get; set; } = "";
    public int TopDestinationCount { get; set; }
    /// <summary>最近一次 Wi-Fi 連上網路的時間。</summary>
    public DateTimeOffset? AssocAt { get; set; }
    /// <summary>最近一次斷線（deauth／disassoc）的時間。</summary>
    public DateTimeOffset? LeaveAt { get; set; }
    /// <summary>最近一次拿到 DHCP 租約的時間。</summary>
    public DateTimeOffset? DhcpAt { get; set; }
    /// <summary>最近一次被防火牆攔截的時間。</summary>
    public DateTimeOffset? DropAt { get; set; }
    /// <summary>最近一次連線事件的原始內容，用來顯示 SSID／頻段。</summary>
    public string AssocMessage { get; set; } = "";

    /// <summary>各目的地的攔截次數；存進 netlog-state.json，重開後才能接續累計。</summary>
    public Dictionary<string, int> Destinations { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

/// <summary>
/// 把 syslog 行解析成事件、累計統計，並以 JSONL 落地。
/// 只保留最近的少量事件在記憶體，其餘都在磁碟；統計是增量的。
/// </summary>
public sealed class NetworkLog : IDisposable
{
    private const int RecentLimit = 600;
    private const int MaxDestinationsPerDevice = 24;
    private const int MaxGlobalDestinations = 200;
    private const long MaxFileBytes = 8L * 1024 * 1024;
    private const int FlushEvery = 40;

    private static readonly Regex SrcPortNo = new(@"(?:sport|srcport)\s*[:=]\s*(\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex DstPortNo = new(@"(?:dport|dstport)\s*[:=]\s*(\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex PriPrefix = new(@"^<\d{1,3}>\s*", RegexOptions.Compiled);
    private static readonly Regex DropProto = new(@"^Drop\s+(\S+)\s+packet", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex SrcAddr = new(@"src:([0-9.]+)(?:/(\d+))?", RegexOptions.Compiled);
    private static readonly Regex DstAddr = new(@"dst:([0-9.]+)(?:/(\d+))?", RegexOptions.Compiled);
    private static readonly Regex MacAddr = new(@"[0-9A-Fa-f]{2}(?:[:-][0-9A-Fa-f]{2}){5}", RegexOptions.Compiled);
    private static readonly Regex ByReason = new(@"\bby\s+(.+?)\.?$", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex DhcpIp = new(@"to\s+([0-9.]+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);
    private static readonly Regex LeaseTime = new(@"Lease time\s*=\s*(\d+)", RegexOptions.Compiled | RegexOptions.IgnoreCase);

    private readonly object _gate = new();
    // 環狀緩衝：滿了直接覆寫最舊的一筆，不會每次搬動整個清單。
    private readonly NetEvent?[] _recent = new NetEvent?[RecentLimit];
    private int _recentStart;
    private int _recentCount;
    private readonly Dictionary<string, NetDeviceStat> _devices = new(StringComparer.OrdinalIgnoreCase);
    private readonly Dictionary<string, int> _globals = new(StringComparer.OrdinalIgnoreCase);

    private StreamWriter? _writer;
    private string _file = "";
    private int _pending;
    private bool _rotate;

    public long TotalEvents { get; private set; }
    public long ParseFailures { get; private set; }
    public DateTimeOffset? FirstEventAt { get; private set; }
    public DateTimeOffset? LastEventAt { get; private set; }
    public string CurrentFile => _file;

    /// <summary>目前檔案大小（由寫入端維護，畫面不必每次去問檔案系統）。</summary>
    public long CurrentFileSize { get; private set; }

    private readonly string _dir;
    private DateTimeOffset _lastStateSave = DateTimeOffset.Now;

    private string StatePath => Path.Combine(_dir, "netlog-state.json");

    /// <summary>檔案等到真的有事件才建立，關閉自動記錄時不會留下空檔。</summary>
    public NetworkLog(string? directory = null) => _dir = directory ?? AppPaths.NetworkLogDir;

    public static NetEvent? Parse(DateTimeOffset at, string raw, string source)
    {
        var text = PriPrefix.Replace(raw, "").Trim();
        if (text.Length == 0) return null;

        var kind = Classify(text);
        var mac = "";
        var macMatch = MacAddr.Match(text);
        if (macMatch.Success) mac = macMatch.Value.Replace('-', ':').ToLowerInvariant();

        if (kind == NetEventKind.Drop)
        {
            var proto = DropProto.Match(text);
            var src = SrcAddr.Match(text);
            var dst = DstAddr.Match(text);
            var reason = ByReason.Match(text);
            return new NetEvent(
                at, kind, source, text,
                src.Success ? src.Groups[1].Value.TrimEnd('.') : "",
                dst.Success ? dst.Groups[1].Value.TrimEnd('.') : "",
                proto.Success ? proto.Groups[1].Value.ToUpperInvariant() : "",
                src.Success && src.Groups[2].Success ? int.Parse(src.Groups[2].Value) : PortOf(SrcPortNo, text),
                dst.Success && dst.Groups[2].Success ? int.Parse(dst.Groups[2].Value) : PortOf(DstPortNo, text),
                mac,
                reason.Success ? reason.Groups[1].Value : "");
        }

        if (kind == NetEventKind.Dhcp)
        {
            var ip = DhcpIp.Match(text);
            var lease = LeaseTime.Match(text);
            var reason = lease.Success ? "租約 " + LeasePeriod(long.Parse(lease.Groups[1].Value)) : "";
            return new NetEvent(at, kind, source, text,
                "", ip.Success ? ip.Groups[1].Value.TrimEnd('.') : "", "", 0, 0, mac, reason);
        }

        return new NetEvent(at, kind, source, text, "", "", "", 0, 0, mac, "");
    }

    public static bool IsLeave(string message) =>
        message.Contains("deauthenticat", StringComparison.OrdinalIgnoreCase) ||
        message.Contains("disassociat", StringComparison.OrdinalIgnoreCase) ||
        message.Contains("disassociated", StringComparison.OrdinalIgnoreCase) ||
        message.Contains("deauth", StringComparison.OrdinalIgnoreCase);

    private static int PortOf(Regex regex, string text)
    {
        var match = regex.Match(text);
        return match.Success && int.TryParse(match.Groups[1].Value, out var value) ? value : 0;
    }

    private static string LeasePeriod(long seconds) =>
        seconds >= 86400 ? seconds / 86400 + " 天" : seconds >= 3600 ? seconds / 3600 + " 小時" : seconds + " 秒";

    private static NetEventKind Classify(string text)
    {
        if (text.StartsWith("Drop ", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("by MAC filtering", StringComparison.OrdinalIgnoreCase))
            return NetEventKind.Drop;

        if (text.Contains("associated", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("deauthenticat", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("disassociat", StringComparison.OrdinalIgnoreCase))
            return NetEventKind.Association;

        if (text.Contains("DHCP", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Server sending ACK", StringComparison.OrdinalIgnoreCase) ||
            text.Contains("Server receive REQUEST", StringComparison.OrdinalIgnoreCase))
            return NetEventKind.Dhcp;

        if (text.StartsWith("pppd", StringComparison.OrdinalIgnoreCase) ||
            text.StartsWith("PAP", StringComparison.OrdinalIgnoreCase) ||
            text.StartsWith("Time", StringComparison.OrdinalIgnoreCase))
            return NetEventKind.System;

        return NetEventKind.Other;
    }

    public void Append(NetEvent ev)
    {
        lock (_gate)
        {
            Apply(ev);
            Write(ev);
        }
    }

    /// <summary>更新統計與最近事件（不寫檔）；載入舊紀錄時也走同一條路。</summary>
    private void Apply(NetEvent ev)
    {
        if (TotalEvents == 0) FirstEventAt = ev.At;

        TotalEvents++;
        LastEventAt = ev.At;

        _recent[(_recentStart + _recentCount) % RecentLimit] = ev;
        if (_recentCount < RecentLimit) _recentCount++;
        else _recentStart = (_recentStart + 1) % RecentLimit;

        // 系統事件（pppd 等）不屬於任何裝置，只留在事件清單裡。
        if (string.Equals(ev.DeviceKey, "router", StringComparison.OrdinalIgnoreCase)) return;

        var stat = GetOrAdd(ev.DeviceKey);
        if (stat.First == default) stat.First = ev.At;
        stat.Last = ev.At;
        if (ev.Mac.Length > 0) stat.Mac = ev.Mac;
        if (ev.SrcIp.Length > 0) stat.Ip = ev.SrcIp;

        switch (ev.Kind)
        {
            case NetEventKind.Drop:
                stat.Drops++;
                stat.DropAt = ev.At;
                if (ev.Target.Length > 0)
                {
                    stat.Destinations.TryGetValue(ev.Target, out var count);
                    stat.Destinations[ev.Target] = ++count;
                    if (count > stat.TopDestinationCount)
                    {
                        stat.TopDestination = ev.Target;
                        stat.TopDestinationCount = count;
                    }

                    // 只在超出上限一段距離時才清一次，避免每筆封包都排序。
                    if (stat.Destinations.Count > MaxDestinationsPerDevice + 8)
                        EvictSmallest(stat.Destinations);

                    _globals.TryGetValue(ev.Target, out var total);
                    _globals[ev.Target] = ++total;
                    if (_globals.Count > MaxGlobalDestinations + 16)
                        EvictSmallest(_globals);
                }
                break;
            case NetEventKind.Association:
                stat.Associates++;
                if (IsLeave(ev.Message))
                {
                    stat.LeaveAt = ev.At;
                }
                else
                {
                    stat.AssocAt = ev.At;
                    stat.AssocMessage = ev.Message;
                }
                break;
            case NetEventKind.Dhcp:
                stat.Dhcp++;
                stat.DhcpAt = ev.At;
                break;
        }
    }

    /// <summary>移除出現次數最少的項目（單趟掃描，不排序）。</summary>
    private static void EvictSmallest(Dictionary<string, int> map)
    {
        string? victim = null;
        var least = int.MaxValue;
        foreach (var pair in map)
        {
            if (pair.Value >= least) continue;
            least = pair.Value;
            victim = pair.Key;
        }

        if (victim is not null) map.Remove(victim);
    }

    /// <summary>
    /// 路由器回報 IP 對應的 MAC 後，把先前只有 IP 的統計併進同一台裝置。
    /// 例如 DHCP／攔截比裝置清單先到時，重開後才不會出現兩筆同一台裝置。
    /// </summary>
    public void MergeByIp(IReadOnlyDictionary<string, string> ipToMac)
    {
        lock (_gate)
        {
            var merges = new List<(string From, string To)>();
            foreach (var stat in _devices.Values)
            {
                if (stat.Mac.Length > 0 || stat.Ip.Length == 0) continue;
                if (!ipToMac.TryGetValue(stat.Ip, out var mac) || mac.Length == 0) continue;
                merges.Add((stat.Key, mac));
            }

            foreach (var (from, to) in merges)
            {
                if (!_devices.TryGetValue(from, out var src)) continue;
                if (string.Equals(from, to, StringComparison.OrdinalIgnoreCase))
                {
                    src.Mac = to;
                    continue;
                }

                _devices.Remove(from);
                if (_devices.TryGetValue(to, out var dst))
                {
                    MergeStat(dst, src);
                }
                else
                {
                    src.Key = to;
                    src.Mac = to;
                    _devices[to] = src;
                }
            }
        }
    }

    private static void MergeStat(NetDeviceStat dst, NetDeviceStat src)
    {
        if (dst.First == default || (src.First != default && src.First < dst.First)) dst.First = src.First;
        if (src.Last > dst.Last) dst.Last = src.Last;
        if (dst.Ip.Length == 0) dst.Ip = src.Ip;
        if (dst.Mac.Length == 0) dst.Mac = src.Mac;

        dst.Drops += src.Drops;
        dst.Associates += src.Associates;
        dst.Dhcp += src.Dhcp;

        if (src.AssocAt is { } assoc && (dst.AssocAt is null || assoc > dst.AssocAt))
        {
            dst.AssocAt = assoc;
            dst.AssocMessage = src.AssocMessage;
        }

        if (src.LeaveAt is { } leave && (dst.LeaveAt is null || leave > dst.LeaveAt)) dst.LeaveAt = leave;
        if (src.DhcpAt is { } dhcp && (dst.DhcpAt is null || dhcp > dst.DhcpAt)) dst.DhcpAt = dhcp;
        if (src.DropAt is { } drop && (dst.DropAt is null || drop > dst.DropAt)) dst.DropAt = drop;

        foreach (var pair in src.Destinations)
        {
            dst.Destinations.TryGetValue(pair.Key, out var count);
            dst.Destinations[pair.Key] = count + pair.Value;
        }

        dst.TopDestination = "";
        dst.TopDestinationCount = 0;
        foreach (var pair in dst.Destinations)
        {
            if (pair.Value <= dst.TopDestinationCount) continue;
            dst.TopDestination = pair.Key;
            dst.TopDestinationCount = pair.Value;
        }
    }

    private NetDeviceStat GetOrAdd(string key)
    {
        if (_devices.TryGetValue(key, out var stat)) return stat;
        stat = new NetDeviceStat { Key = key };
        _devices[key] = stat;
        return stat;
    }

    public List<NetEvent> Recent(int count)
    {
        lock (_gate)
        {
            var take = Math.Min(count, _recentCount);
            var start = (_recentStart + _recentCount - take) % RecentLimit;
            var list = new List<NetEvent>(take);
            for (var i = 0; i < take; i++) list.Add(_recent[(start + i) % RecentLimit]!);
            return list;
        }
    }

    public List<NetDeviceStat> Devices(int count)
    {
        lock (_gate)
        {
            return _devices.Values
                .OrderByDescending(d => d.Last)
                .Take(count)
                .Select(Copy)
                .ToList();
        }
    }

    /// <summary>依 MAC 或 IP 找單一裝置的統計（給其他畫面補充「最近連線」用）。</summary>
    public NetDeviceStat? Find(string key)
    {
        if (string.IsNullOrWhiteSpace(key)) return null;
        lock (_gate)
        {
            return _devices.TryGetValue(key, out var stat) ? Copy(stat) : null;
        }
    }

    private static NetDeviceStat Copy(NetDeviceStat d) => new()
    {
        Key = d.Key, Mac = d.Mac, Ip = d.Ip, First = d.First, Last = d.Last,
        Drops = d.Drops, Associates = d.Associates, Dhcp = d.Dhcp,
        TopDestination = d.TopDestination, TopDestinationCount = d.TopDestinationCount,
        AssocAt = d.AssocAt, LeaveAt = d.LeaveAt, DhcpAt = d.DhcpAt, DropAt = d.DropAt,
        AssocMessage = d.AssocMessage,
    };

    private static NetDeviceStat CopyForState(NetDeviceStat d)
    {
        var copy = Copy(d);
        copy.Destinations = new Dictionary<string, int>(d.Destinations, StringComparer.OrdinalIgnoreCase);
        return copy;
    }

    public List<(string Target, int Count)> TopDestinations(int count)
    {
        lock (_gate)
        {
            return _globals.OrderByDescending(p => p.Value)
                .Take(count)
                .Select(p => (p.Key, p.Value))
                .ToList();
        }
    }

    /// <summary>
    /// 啟動時載回上次的統計與最近事件。有 netlog-state.json 就用它；
    /// 舊版沒有統計檔時，用最新的紀錄檔重建（單檔上限 8 MB，成本有限）。
    /// </summary>
    public void Restore()
    {
        lock (_gate)
        {
            if (TotalEvents > 0) return;

            try
            {
                Directory.CreateDirectory(_dir);
                var files = Directory.GetFiles(_dir, "netlog-*.jsonl")
                    .Select(p => new FileInfo(p))
                    .OrderByDescending(f => f.LastWriteTimeUtc)
                    .ToList();

                var state = LoadState();
                if (state is { Version: 1 })
                {
                    TotalEvents = state.TotalEvents;
                    FirstEventAt = state.FirstEventAt;
                    LastEventAt = state.LastEventAt;
                    foreach (var device in state.Devices)
                    {
                        if (device.Key.Length == 0) continue;
                        device.Destinations = new Dictionary<string, int>(device.Destinations, StringComparer.OrdinalIgnoreCase);
                        // 舊版統計檔沒有目的地明細，至少用「最常被擋」把最大的一筆接回來。
                        if (device.Destinations.Count == 0 &&
                            device.TopDestination.Length > 0 && device.TopDestinationCount > 0)
                            device.Destinations[device.TopDestination] = device.TopDestinationCount;
                        _devices[device.Key] = device;
                    }
                    foreach (var pair in state.Destinations)
                        _globals[pair.Key] = pair.Value;
                }
                else if (files.Count > 0)
                {
                    foreach (var ev in ReadFile(files[0].FullName, int.MaxValue)) Apply(ev);
                }

                // 最近事件從最新的檔案往回補，最多 RecentLimit 筆。
                var recent = new List<NetEvent>(RecentLimit);
                foreach (var file in files)
                {
                    var part = ReadFile(file.FullName, RecentLimit);
                    if (part.Count == 0) continue;
                    recent.InsertRange(0, part);
                    if (recent.Count >= RecentLimit) break;
                }

                if (recent.Count > RecentLimit) recent.RemoveRange(0, recent.Count - RecentLimit);
                for (var i = 0; i < recent.Count; i++) _recent[i] = recent[i];
                _recentStart = 0;
                _recentCount = recent.Count;

                // 續寫原本的檔案，重開後紀錄不會斷成兩截。
                if (files.Count > 0)
                {
                    _file = files[0].FullName;
                    CurrentFileSize = files[0].Length;
                }
            }
            catch
            {
                // 讀不到舊紀錄時就從空白開始，不影響即時接收。
            }
        }
    }

    private static List<NetEvent> ReadFile(string path, int limit)
    {
        var list = new List<NetEvent>();
        try
        {
            foreach (var line in File.ReadLines(path))
            {
                if (line.Length == 0) continue;
                try
                {
                    var ev = JsonSerializer.Deserialize<NetEvent>(line);
                    if (ev is null) continue;
                    list.Add(ev);
                    if (list.Count > limit) list.RemoveAt(0);
                }
                catch
                {
                    // 單行壞掉就跳過，不讓整個檔案讀不起來。
                }
            }
        }
        catch { }
        return list;
    }

    private LogState? LoadState()
    {
        try
        {
            if (!File.Exists(StatePath)) return null;
            return JsonSerializer.Deserialize<LogState>(File.ReadAllText(StatePath));
        }
        catch
        {
            return null;
        }
    }

    private void SaveState()
    {
        try
        {
            Directory.CreateDirectory(_dir);
            var state = new LogState
            {
                TotalEvents = TotalEvents,
                FirstEventAt = FirstEventAt,
                LastEventAt = LastEventAt,
                SavedAt = DateTimeOffset.Now,
                Devices = _devices.Values.Select(CopyForState).ToList(),
                Destinations = new Dictionary<string, int>(_globals, StringComparer.OrdinalIgnoreCase),
            };
            var tmp = StatePath + ".tmp";
            File.WriteAllText(tmp, JsonSerializer.Serialize(state));
            File.Move(tmp, StatePath, overwrite: true);
            _lastStateSave = DateTimeOffset.Now;
        }
        catch
        {
            // 統計檔寫不進去時，事件本身仍在 jsonl 裡。
        }
    }

    private void EnsureWriter()
    {
        try
        {
            Directory.CreateDirectory(_dir);
            if (_file.Length > 0 && File.Exists(_file) && new FileInfo(_file).Length < MaxFileBytes)
            {
                _writer = new StreamWriter(_file, append: true, Encoding.UTF8) { AutoFlush = false };
                CurrentFileSize = _writer.BaseStream.Length;
                return;
            }

            OpenFile();
        }
        catch
        {
            // 開檔失敗時放棄寫入，不影響畫面。
        }
    }

    private void Write(NetEvent ev)
    {
        if (_writer is null) EnsureWriter();

        var writer = _writer;
        if (writer is null) return;

        try
        {
            writer.WriteLine(JsonSerializer.Serialize(ev));
            if (++_pending >= FlushEvery)
            {
                writer.Flush();
                _pending = 0;
            }

            CurrentFileSize = writer.BaseStream.Length;
            if (CurrentFileSize >= MaxFileBytes) _rotate = true;
        }
        catch
        {
            // 寫檔失敗不影響即時顯示
        }
    }

    /// <summary>由外層計時器呼叫：需要時換檔並把緩衝寫出。</summary>
    public void Maintenance()
    {
        lock (_gate)
        {
            try
            {
                if (_rotate)
                {
                    _rotate = false;
                    _writer?.Flush();
                    _writer?.Dispose();
                    _writer = null;
                    OpenFile();
                }
                else if (_pending > 0)
                {
                    _writer?.Flush();
                    _pending = 0;
                    if (_writer is not null) CurrentFileSize = _writer.BaseStream.Length;
                }
            }
            catch
            {
                // 換檔失敗就繼續用舊檔
            }

            // 統計每 30 秒落地一次，程式被強制關掉也不會整段消失。
            if (TotalEvents > 0 && DateTimeOffset.Now - _lastStateSave > TimeSpan.FromSeconds(30))
                SaveState();
        }
    }

    private void OpenFile()
    {
        _file = Path.Combine(_dir,
            "netlog-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".jsonl");
        _writer = new StreamWriter(_file, append: true, Encoding.UTF8) { AutoFlush = false };
        CurrentFileSize = 0;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            try
            {
                _writer?.Flush();
                _writer?.Dispose();
            }
            catch { }
            _writer = null;

            if (TotalEvents > 0) SaveState();
        }
    }

    /// <summary>netlog-state.json 的內容；只存統計，事件本身在 jsonl。</summary>
    private sealed class LogState
    {
        public LogState() { }
        public int Version { get; set; } = 1;
        public long TotalEvents { get; set; }
        public DateTimeOffset? FirstEventAt { get; set; }
        public DateTimeOffset? LastEventAt { get; set; }
        public DateTimeOffset SavedAt { get; set; }
        public List<NetDeviceStat> Devices { get; set; } = new();
        public Dictionary<string, int> Destinations { get; set; } = new(StringComparer.OrdinalIgnoreCase);
    }
}
