using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.IO;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Likej.Hub.Core;
using Likej.Hub.Core.Net;

namespace Likej.Hub.ViewModels;

/// <summary>
/// 一台攝影機的模組：開啟時才拉 RTSP，切走就停。
/// 控制面版涵蓋 PTZ、變焦、預置點、亮度／對比；焦距／光圈由 HCNetSDK 補上。
/// </summary>
public sealed class CameraViewModel : INotifyPropertyChanged
{
    private const int MaxPresetSlots = 150;

    private readonly bool _controlsEnabled;
    private readonly Dictionary<int, string> _presetNames;
    private readonly HashSet<int> _disabledPresets;
    private readonly SemaphoreSlim _controlGate = new(1, 1);
    private readonly DispatcherTimer _fpsTimer;
    private readonly DispatcherTimer _retryTimer;

    private CameraClient? _client;
    private string _clientKey = "";
    private CameraSdk? _sdk;
    private CameraLiveStream? _live;
    private bool _liveWanted;
    private bool _busy;
    private bool _controlsLoaded;
    private bool _loadingControls;
    private int _maxPresets = MaxPresetSlots;

    private ImageSource? _snapshot;
    private string _status = "尚未連線";
    private Brush _statusBrush = UiTheme.TextDim;
    private string _errorText = "";
    private string _deviceText = "";
    private string _streamText = "";
    private string _controlStatus = "尚未連線";
    private string _driverText = "ISAPI";
    private string _zoomRangeText = "";
    private DateTime _infoLoaded = DateTime.MinValue;
    private int _frames;
    private ImageSource? _pendingSnapshot;
    private int _snapshotQueued;

    private bool _canFocus;
    private bool _canIris;
    private bool _canImage;
    private bool _canLdc;
    private string _deviceTimeText = "尚未讀取";
    private string _deviceTimeZoneText = "--";
    private string _deviceTimeOffsetText = "--";
    private string _timeSyncStatus = "";
    private bool _timeBusy;
    private int _speedLevel = 4;
    private int _brightness = 50;
    private int _contrast = 50;
    private int _saturation = 50;

    public CameraViewModel(CameraProfile profile, bool enableControls = true)
    {
        Profile = profile;
        _controlsEnabled = enableControls;

        Name = profile.Name;
        Host = profile.Host;
        User = profile.User;
        Password = profile.Password;

        _presetNames = new Dictionary<int, string>(profile.PresetNames ?? new Dictionary<int, string>());
        _disabledPresets = new HashSet<int>(profile.DisabledPresets ?? new List<int>());

        _fpsTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        _fpsTimer.Tick += (_, _) =>
        {
            var count = Interlocked.Exchange(ref _frames, 0);
            StreamText = _liveWanted ? $"{count} fps · RTSP" : "";
        };

        _retryTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(3) };
        _retryTimer.Tick += (_, _) =>
        {
            _retryTimer.Stop();
            if (_liveWanted) StartPipeline();
        };
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    public CameraProfile Profile { get; }

    public string Name { get; set; }
    public string Host { get; set; }
    public string User { get; set; }
    public string Password { get; set; }

    public ImageSource? Snapshot
    {
        get => _snapshot;
        private set
        {
            _snapshot = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(HasSnapshot));
        }
    }

    public bool HasSnapshot => _snapshot is not null;

    public string Status
    {
        get => _status;
        private set
        {
            _status = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(PlaceholderText));
            OnPropertyChanged(nameof(IsConnecting));
        }
    }

    /// <summary>還沒收到第一張畫格時的提示；連線中要講清楚，免得被誤認為畫面卡住。</summary>
    public string PlaceholderText => Status == "連線中" ? "正在連線攝影機…" : "尚無畫面";

    /// <summary>只有連線中才顯示轉圈圈；失敗或停止就不要再轉。</summary>
    public bool IsConnecting => Status == "連線中";

    public Brush StatusBrush
    {
        get => _statusBrush;
        private set { _statusBrush = value; OnPropertyChanged(); }
    }

    public string ErrorText
    {
        get => _errorText;
        private set { _errorText = value; OnPropertyChanged(); }
    }

    public string DeviceText
    {
        get => _deviceText;
        private set { _deviceText = value; OnPropertyChanged(); }
    }

    public string StreamText
    {
        get => _streamText;
        private set { _streamText = value; OnPropertyChanged(); }
    }

    public string ControlStatus
    {
        get => _controlStatus;
        private set { _controlStatus = value; OnPropertyChanged(); }
    }

    public string DriverText
    {
        get => _driverText;
        private set { _driverText = value; OnPropertyChanged(); }
    }

    public string ZoomRangeText
    {
        get => _zoomRangeText;
        private set { _zoomRangeText = value; OnPropertyChanged(); }
    }

    public bool ControlsAvailable => _canFocus || _canIris || _canImage || Presets.Count > 0;
    public bool CanFocus { get => _canFocus; private set { _canFocus = value; OnPropertyChanged(); OnPropertyChanged(nameof(ControlsAvailable)); } }
    public bool CanIris { get => _canIris; private set { _canIris = value; OnPropertyChanged(); OnPropertyChanged(nameof(ControlsAvailable)); } }
    public bool CanImage { get => _canImage; private set { _canImage = value; OnPropertyChanged(); OnPropertyChanged(nameof(ControlsAvailable)); } }
    public bool CanLdc { get => _canLdc; private set { _canLdc = value; OnPropertyChanged(); } }

    public int SpeedLevel
    {
        get => _speedLevel;
        set
        {
            var level = Math.Clamp(value, 1, 8);
            if (_speedLevel == level) return;
            _speedLevel = level;
            OnPropertyChanged();
            OnPropertyChanged(nameof(SpeedText));
        }
    }

    public string SpeedText => $"{SpeedLevel} / 8";

    public int Brightness
    {
        get => _brightness;
        set { _brightness = Math.Clamp(value, 0, 100); OnPropertyChanged(); }
    }

    public int Contrast
    {
        get => _contrast;
        set { _contrast = Math.Clamp(value, 0, 100); OnPropertyChanged(); }
    }

    public int Saturation
    {
        get => _saturation;
        set { _saturation = Math.Clamp(value, 0, 100); OnPropertyChanged(); }
    }

    public string DeviceTimeText
    {
        get => _deviceTimeText;
        private set { _deviceTimeText = value; OnPropertyChanged(); }
    }

    public string DeviceTimeZoneText
    {
        get => _deviceTimeZoneText;
        private set { _deviceTimeZoneText = value; OnPropertyChanged(); }
    }

    public string DeviceTimeOffsetText
    {
        get => _deviceTimeOffsetText;
        private set { _deviceTimeOffsetText = value; OnPropertyChanged(); }
    }

    public string TimeSyncStatus
    {
        get => _timeSyncStatus;
        private set { _timeSyncStatus = value; OnPropertyChanged(); }
    }

    public bool TimeBusy
    {
        get => _timeBusy;
        private set
        {
            _timeBusy = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(CanSyncTime));
        }
    }

    /// <summary>讀取或同步時間進行中就停用按鈕，避免連點重複送出。</summary>
    public bool CanSyncTime => !_timeBusy;

    public ObservableCollection<CameraPresetItem> Presets { get; } = new();

    /// <summary>切到攝影機模組時呼叫：先清掉上一輪的畫面，再開 RTSP 即時串流。</summary>
    public async Task ActivateAsync()
    {
        // 舊影格留著會讓人以為畫面卡住，其實只是還沒連上；寧可先顯示「尚無畫面」。
        Snapshot = null;
        _pendingSnapshot = null;
        _snapshotQueued = 0;

        StartLive();
        if (_controlsEnabled) await LoadControlsAsync();

        if ((DateTime.UtcNow - _infoLoaded).TotalMinutes >= 5)
            _ = LoadDeviceInfoAsync();
    }

    /// <summary>
    /// 切走或縮到系統匣時呼叫，會直接結束 ffmpeg，不再佔用頻寬。
    /// keepControls：影像改由獨立視窗顯示時，只停影片、保留雲台／預置點控制。
    /// </summary>
    public void Deactivate(bool keepControls = false)
    {
        _liveWanted = false;
        _retryTimer.Stop();
        _fpsTimer.Stop();
        StopPipeline();
        _pendingSnapshot = null;
        _snapshotQueued = 0;
        StreamText = "";
        Status = keepControls ? "獨立視窗顯示中" : "已停止";
        StatusBrush = UiTheme.TextDim;

        _ = StopMoveAsync();

        if (keepControls) return;

        var sdk = _sdk;
        _sdk = null;
        if (sdk is not null)
        {
            _ = Task.Run(() =>
            {
                try { sdk.StopAll(); } catch { /* 盡量停住 */ }
                sdk.Dispose();
            });
        }

        _controlsLoaded = false;
        CanFocus = false;
        CanIris = false;
        ControlStatus = "已停止";
    }

    public void StartLive()
    {
        if (_liveWanted) return;
        _liveWanted = true;
        _fpsTimer.Start();
        StartPipeline();
    }

    public void RestartLive()
    {
        if (!_liveWanted)
        {
            StartLive();
            return;
        }

        _retryTimer.Stop();
        StartPipeline();
    }

    private async Task LoadDeviceInfoAsync()
    {
        try
        {
            var info = await EnsureClient().GetDeviceInfoAsync();
            DeviceText = info.Summary;
            _infoLoaded = DateTime.UtcNow;
        }
        catch
        {
            // 型號讀不到不影響畫面
        }
    }

    /// <summary>抓一張靜態快照；即時串流開著時通常用不到，只當診斷用。</summary>
    public async Task RefreshAsync()
    {
        if (_busy) return;
        _busy = true;

        try
        {
            var client = EnsureClient();
            var bytes = await client.GetSnapshotAsync();
            Snapshot = Decode(bytes);
            Status = "連線中";
            StatusBrush = UiTheme.Amber;
            ErrorText = "";

            if ((DateTime.UtcNow - _infoLoaded).TotalMinutes >= 5)
            {
                try
                {
                    var info = await client.GetDeviceInfoAsync();
                    DeviceText = info.Summary;
                    _infoLoaded = DateTime.UtcNow;
                }
                catch
                {
                    // 型號讀不到不影響畫面
                }
            }
        }
        catch (Exception ex)
        {
            Status = "離線";
            StatusBrush = UiTheme.Red;
            ErrorText = Friendly(ex);
        }
        finally
        {
            _busy = false;
        }
    }

    // ── 控制 ────────────────────────────────────────────────────────────

    private async Task LoadControlsAsync()
    {
        if (_loadingControls || _controlsLoaded) return;
        _loadingControls = true;
        ControlStatus = "讀取控制能力…";

        try
        {
            var client = EnsureClient();

            var caps = await client.GetPtzCapabilitiesAsync();
            _maxPresets = Math.Clamp(caps.MaxPresets <= 0 ? MaxPresetSlots : caps.MaxPresets, 1, MaxPresetSlots);
            ZoomRangeText = caps.RangeText;

            try
            {
                var imageCaps = await client.GetImageCapabilitiesAsync();
                CanImage = imageCaps.Supported;
                if (imageCaps.Supported)
                {
                    var image = await client.GetImageAsync();
                    Brightness = image.Brightness;
                    Contrast = image.Contrast;
                    Saturation = image.Saturation;
                }
            }
            catch
            {
                CanImage = false;
            }

            try
            {
                CanLdc = await client.ProbeLensDistortionAsync();
            }
            catch
            {
                CanLdc = false;
            }

            try
            {
                ApplyTimeInfo(await client.GetTimeAsync());
            }
            catch
            {
                // 時間讀不到不影響雲台控制；時間分頁的「重新讀取」可以再試一次。
                DeviceTimeText = "讀取失敗";
                DeviceTimeOffsetText = "--";
            }

            await RefreshPresetsAsync(quiet: true);
            await ProbeSdkAsync();

            DriverText = _sdk is null ? "ISAPI" : "ISAPI + HCNetSDK";
            ControlStatus = "控制就緒";
            _controlsLoaded = true;
            OnPropertyChanged(nameof(ControlsAvailable));
        }
        catch (Exception ex)
        {
            ControlStatus = "控制無法載入：" + Friendly(ex);
            _controlsLoaded = false;
        }
        finally
        {
            _loadingControls = false;
        }
    }

    private async Task ProbeSdkAsync()
    {
        if (_sdk is not null) return;

        var result = await Task.Run(() =>
        {
            var sdk = CameraSdk.TryOpen(Host, 8000, User, Password, out var error);
            return (Sdk: sdk, Error: error);
        });

        if (result.Sdk is not null)
        {
            _sdk = result.Sdk;
            CanFocus = result.Sdk.CanFocus;
            CanIris = result.Sdk.CanIris;
        }
        else
        {
            CanFocus = false;
            CanIris = false;
            if (!string.IsNullOrWhiteSpace(result.Error))
                ErrorText = "SDK：" + result.Error;
        }
    }

    public async Task RefreshPresetsAsync(bool quiet = false)
    {
        try
        {
            var presets = await EnsureClient().GetPresetsAsync();
            var byId = presets.ToDictionary(p => p.Id);

            Presets.Clear();
            for (var id = 1; id <= _maxPresets; id++)
            {
                var item = new CameraPresetItem(id);
                if (byId.TryGetValue(id, out var preset))
                {
                    item.HasPreset = true;
                    item.DeviceName = preset.Name;
                }

                item.LocalName = _presetNames.TryGetValue(id, out var local) ? local : "";
                item.Enabled = !_disabledPresets.Contains(id);
                Presets.Add(item);
            }

            if (!quiet) ControlStatus = $"預置點已更新（{presets.Count} 個）";
            OnPropertyChanged(nameof(ControlsAvailable));
        }
        catch (Exception ex)
        {
            if (!quiet) ControlStatus = "預置點讀取失敗：" + Friendly(ex);
        }
    }

    public async Task GotoPresetAsync(CameraPresetItem item)
    {
        if (!item.Enabled) return;

        await RunControlAsync(async client =>
        {
            await client.SetPresetSpeedAsync(SpeedLevel);
            await client.GotoPresetAsync(item.Id);
        }, $"前往預置點 {item.Id}");
    }

    public async Task RecordPresetAsync(int id, string name)
    {
        name = string.IsNullOrWhiteSpace(name) ? $"預置點 {id}" : name.Trim();

        await RunControlAsync(async client =>
        {
            await client.SetPresetAsync(id, name);
            _presetNames[id] = name;
            _disabledPresets.Remove(id);
            SavePresetPreferences();
            await RefreshPresetsAsync(quiet: true);
        }, $"記錄預置點 {id}");
    }

    public void RenamePresetAsync(int id, string name)
    {
        if (string.IsNullOrWhiteSpace(name)) _presetNames.Remove(id);
        else _presetNames[id] = name.Trim();

        SavePresetPreferences();

        var item = Presets.FirstOrDefault(p => p.Id == id);
        if (item is not null) item.LocalName = _presetNames.TryGetValue(id, out var value) ? value : "";
        ControlStatus = $"預置點 {id} 已改名";
    }

    public async Task DeletePresetAsync(int id)
    {
        await RunControlAsync(async client =>
        {
            await client.DeletePresetAsync(id);
            _presetNames.Remove(id);
            _disabledPresets.Remove(id);
            SavePresetPreferences();
            await RefreshPresetsAsync(quiet: true);
        }, $"刪除預置點 {id}");
    }

    public void TogglePreset(int id)
    {
        var item = Presets.FirstOrDefault(p => p.Id == id);
        if (item is null) return;

        item.Enabled = !item.Enabled;
        if (item.Enabled) _disabledPresets.Remove(id);
        else _disabledPresets.Add(id);

        SavePresetPreferences();
        ControlStatus = item.Enabled ? $"預置點 {id} 已啟用" : $"預置點 {id} 已停用（只影響本機）";
    }

    public async Task ApplyImageAsync(CameraImageKind kind)
    {
        var value = kind switch
        {
            CameraImageKind.Brightness => Brightness,
            CameraImageKind.Contrast => Contrast,
            CameraImageKind.Saturation => Saturation,
            _ => 50,
        };

        await RunControlAsync(async client =>
        {
            await client.SetImageAsync(kind, value);
            var actual = await client.GetImageAsync();
            Brightness = actual.Brightness;
            Contrast = actual.Contrast;
            Saturation = actual.Saturation;
        }, "套用影像參數");
    }

    // ── 時間 ────────────────────────────────────────────────────────────

    /// <summary>重新讀取攝影機時間與時區，順便算出和這台電腦差多少。</summary>
    public async Task RefreshTimeAsync()
    {
        if (TimeBusy) return;
        TimeBusy = true;
        TimeSyncStatus = "讀取攝影機時間…";

        try
        {
            ApplyTimeInfo(await EnsureClient().GetTimeAsync());
            TimeSyncStatus = "已讀取攝影機時間。";
        }
        catch (Exception ex)
        {
            DeviceTimeText = "讀取失敗";
            DeviceTimeOffsetText = "--";
            TimeSyncStatus = "讀取失敗：" + Friendly(ex);
        }
        finally
        {
            TimeBusy = false;
        }
    }

    /// <summary>把攝影機時間重設為這台電腦現在的時間（寫入後已在用戶端重讀驗證）。</summary>
    public async Task SyncTimeAsync()
    {
        if (TimeBusy) return;
        TimeBusy = true;
        TimeSyncStatus = "同步中…";

        try
        {
            var info = await EnsureClient().SyncTimeAsync(DateTimeOffset.Now);
            ApplyTimeInfo(info);

            var drift = info.LocalTime is { } time ? Math.Abs((time - DateTimeOffset.Now).TotalSeconds) : double.MaxValue;
            TimeSyncStatus = drift <= 5
                ? "已同步為電腦時間。"
                : "已寫入電腦時間，但讀回的攝影機時間仍有差異，請稍後按「重新讀取」確認。";
        }
        catch (Exception ex)
        {
            TimeSyncStatus = "同步失敗：" + Friendly(ex);
        }
        finally
        {
            TimeBusy = false;
        }
    }

    private void ApplyTimeInfo(CameraTimeInfo info)
    {
        DeviceTimeText = info.LocalTime?.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)
                         ?? (string.IsNullOrWhiteSpace(info.LocalTimeText) ? "--" : info.LocalTimeText);

        var mode = string.IsNullOrWhiteSpace(info.Mode) ? "模式未回報" : info.Mode;
        var zone = string.IsNullOrWhiteSpace(info.TimeZone) ? "時區未回報" : info.TimeZone;
        DeviceTimeZoneText = $"{mode} · {zone}";

        if (info.LocalTime is not { } time)
        {
            DeviceTimeOffsetText = "無法解析攝影機回報的時間";
            return;
        }

        var drift = time - DateTimeOffset.Now;
        DeviceTimeOffsetText = drift.TotalSeconds > 5
            ? $"攝影機快 {FormatDrift(drift)}"
            : drift.TotalSeconds < -5
                ? $"攝影機慢 {FormatDrift(drift)}"
                : "與電腦時間幾乎一致";
    }

    private static string FormatDrift(TimeSpan drift)
    {
        var abs = drift.Duration();
        if (abs.TotalDays >= 1) return $"{(int)abs.TotalDays} 天 {(int)abs.Hours} 小時";
        if (abs.TotalHours >= 1) return $"{(int)abs.TotalHours} 小時 {(int)abs.Minutes} 分";
        if (abs.TotalMinutes >= 1) return $"{(int)abs.TotalMinutes} 分 {(int)abs.Seconds} 秒";
        return $"{(int)Math.Round(abs.TotalSeconds)} 秒";
    }

    private async Task RunControlAsync(Func<CameraClient, Task> action, string label)
    {
        try
        {
            ControlStatus = label + "…";
            await action(EnsureClient());
            ControlStatus = "控制就緒";
        }
        catch (Exception ex)
        {
            ControlStatus = label + "失敗：" + Friendly(ex);
        }
    }

    /// <summary>按住方向鍵時呼叫；每次心跳重送同一個方向。</summary>
    public async Task StartMoveAsync(int pan, int tilt, int zoom)
    {
        if (!_controlsEnabled || !_controlsLoaded) return;

        // 心跳比 HTTP 還快時就跳過這次，不要排隊。
        if (!await _controlGate.WaitAsync(0)) return;
        try
        {
            var speed = SpeedLevel * 100 / 8;
            await EnsureClient().MoveAsync(
                Math.Sign(pan) * speed,
                Math.Sign(tilt) * speed,
                Math.Sign(zoom) * speed);
            ControlStatus = "移動中";
        }
        catch (Exception ex)
        {
            ControlStatus = "PTZ 失敗：" + Friendly(ex);
        }
        finally
        {
            _controlGate.Release();
        }
    }

    public async Task StopMoveAsync()
    {
        try
        {
            if (!await _controlGate.WaitAsync(500)) return;
            try
            {
                await EnsureClient().StopAsync();
            }
            finally
            {
                _controlGate.Release();
            }
        }
        catch
        {
            // 停止失敗不影響後續操作
        }
    }

    public async Task StartFocusAsync(int direction)
    {
        var sdk = _sdk;
        if (sdk is null || !CanFocus) return;

        try
        {
            await Task.Run(() => sdk.Focus(direction));
            ControlStatus = "對焦中";
        }
        catch (Exception ex)
        {
            ControlStatus = "對焦失敗：" + ex.Message;
        }
    }

    public async Task StopFocusAsync()
    {
        var sdk = _sdk;
        if (sdk is null) return;
        try { await Task.Run(() => sdk.Focus(0)); } catch { /* 已停止 */ }
    }

    public async Task StartIrisAsync(int direction)
    {
        var sdk = _sdk;
        if (sdk is null || !CanIris) return;

        try
        {
            await Task.Run(() => sdk.Iris(direction));
            ControlStatus = "光圈調整中";
        }
        catch (Exception ex)
        {
            ControlStatus = "光圈失敗：" + ex.Message;
        }
    }

    public async Task StopIrisAsync()
    {
        var sdk = _sdk;
        if (sdk is null) return;
        try { await Task.Run(() => sdk.Iris(0)); } catch { /* 已停止 */ }
    }

    public void SaveSettings()
    {
        Profile.Name = string.IsNullOrWhiteSpace(Name) ? "攝影機" : Name.Trim();
        Profile.Host = (Host ?? "").Trim();
        Profile.User = (User ?? "").Trim();
        Profile.Password = Password ?? "";

        if (!App.Settings.Cameras.Contains(Profile)) App.Settings.Cameras.Add(Profile);
        App.Settings.CameraHost = Profile.Host;
        App.Settings.CameraUser = Profile.User;
        App.Settings.CameraPassword = Profile.Password;
        App.SaveSettings();

        ResetClient();
        ResetSdk();
        _infoLoaded = DateTime.MinValue;
        _controlsLoaded = false;
        Status = "設定已儲存";
        StatusBrush = UiTheme.Cyan;
        ErrorText = "";
        ControlStatus = "重新讀取控制能力…";

        if (_liveWanted) RestartLive();
        if (_controlsEnabled) _ = LoadControlsAsync();
    }

    private void SavePresetPreferences()
    {
        Profile.PresetNames = new Dictionary<int, string>(_presetNames);
        Profile.DisabledPresets = _disabledPresets.ToList();
        App.SaveSettings();
    }

    public void Dispose()
    {
        Deactivate();
        ResetClient();
        ResetSdk();
        _fpsTimer.Stop();
        _retryTimer.Stop();
    }

    private void ResetSdk()
    {
        var sdk = _sdk;
        _sdk = null;
        if (sdk is null) return;

        try { sdk.Dispose(); } catch { /* 登出失敗不影響關閉 */ }
        CanFocus = false;
        CanIris = false;
    }

    private void StartPipeline()
    {
        StopPipeline();

        try
        {
            _live = new CameraLiveStream(Host, User, Password);
            _live.Frame += OnFrame;
            _live.Failed += OnLiveFailed;
            _live.Start();

            Status = "連線中";
            StatusBrush = UiTheme.Amber;
            ErrorText = "";
        }
        catch (Exception ex)
        {
            Status = "無法連線";
            StatusBrush = UiTheme.Red;
            ErrorText = "無法啟動即時影像（需要 ffmpeg）：" + ex.Message;
            _liveWanted = false;
            _fpsTimer.Stop();
        }
    }

    private void StopPipeline()
    {
        var live = _live;
        _live = null;
        if (live is null) return;

        live.Frame -= OnFrame;
        live.Failed -= OnLiveFailed;
        live.Dispose();
    }

    private void OnFrame(byte[] bytes)
    {
        if (!_liveWanted) return;
        Interlocked.Increment(ref _frames);

        // UI 還來不及畫上一張時，直接丟掉這一張，避免佇列越積越長、畫面越看越延遲。
        if (Volatile.Read(ref _snapshotQueued) != 0) return;

        try
        {
            var image = Decode(bytes);
            var dispatcher = Application.Current?.Dispatcher;
            if (dispatcher is null) return;

            _pendingSnapshot = image;
            if (Interlocked.Exchange(ref _snapshotQueued, 1) != 0) return;

            dispatcher.BeginInvoke(() =>
            {
                Interlocked.Exchange(ref _snapshotQueued, 0);
                var next = _pendingSnapshot;
                if (!_liveWanted || next is null) return;

                Snapshot = next;
                Status = "即時";
                StatusBrush = UiTheme.Green;
                ErrorText = "";
            });
        }
        catch
        {
            // 單一壞掉的畫格直接跳過
        }
    }

    private void OnLiveFailed(string message)
    {
        if (!_liveWanted) return;

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher is null) return;

        dispatcher.BeginInvoke(() =>
        {
            if (!_liveWanted) return;

            Status = "中斷";
            StatusBrush = UiTheme.Red;

            // 帳密被拒時不要每 3 秒重試，否則會一直累計失敗次數，讓攝影機的鎖定時間延長。
            if (message.Contains("401", StringComparison.Ordinal) ||
                message.Contains("Unauthorized", StringComparison.OrdinalIgnoreCase))
            {
                Status = "帳密被拒";
                ErrorText = "RTSP：帳號或密碼被拒絕。請到「連線」分頁確認；若帳號被鎖定，等攝影機解鎖或重新開機後再試。";
                _retryTimer.Stop();
                return;
            }

            ErrorText = "RTSP：" + Truncate(message, 260);
            _retryTimer.Stop();
            _retryTimer.Start();
        });
    }

    private CameraClient EnsureClient()
    {
        var key = Host + "\u0001" + User + "\u0001" + Password;
        if (_client is not null && _clientKey == key) return _client;

        _client?.Dispose();
        _client = new CameraClient(Host, User, Password);
        _clientKey = key;
        return _client;
    }

    private void ResetClient()
    {
        _client?.Dispose();
        _client = null;
        _clientKey = "";
    }

    private static ImageSource Decode(byte[] bytes)
    {
        using var stream = new MemoryStream(bytes);
        var image = new BitmapImage();
        image.BeginInit();
        image.CacheOption = BitmapCacheOption.OnLoad;
        image.StreamSource = stream;
        image.EndInit();
        image.Freeze();
        return image;
    }

    private static string Truncate(string value, int length) =>
        value.Length <= length ? value : value[..length] + "…";

    private static string Friendly(Exception ex) => ex switch
    {
        UnauthorizedAccessException => "帳號或密碼錯誤",
        TaskCanceledException => "連線逾時，攝影機沒有回應",
        HttpRequestException { StatusCode: System.Net.HttpStatusCode.Unauthorized } => "帳號或密碼錯誤",
        HttpRequestException http => "連線失敗：" + http.Message,
        _ => ex.Message,
    };

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}
