using System.Runtime.InteropServices;
using System.Text;

namespace Likej.Hub.Core.Net;

/// <summary>
/// HCNetSDK 的最小封裝：只用來補 ISAPI 做不到的焦距與光圈。
/// ISAPI 的 /System/Video/inputs/channels/1/focus 與 /iris 在這台機器回 403，必須走 SDK。
/// </summary>
public sealed class CameraSdk : IDisposable
{
    private const uint FocusNear = 13;
    private const uint FocusFar = 14;
    private const uint IrisOpen = 15;
    private const uint IrisClose = 16;
    private const int MaxSpeed = 7;

    private static readonly object InitGate = new();
    private static bool _initialized;
    private static bool _initFailed;
    private static string _initError = "";
    private static IntPtr _library;
    private static LoginDelegate? _login;
    private static LogoutDelegate? _logout;
    private static PtzDelegate? _ptz;
    private static LastErrorDelegate? _lastError;

    private readonly int _userId;
    private readonly int _channel;
    private int _focusDirection;
    private int _irisDirection;
    private bool _disposed;

    private CameraSdk(int userId, int channel)
    {
        _userId = userId;
        _channel = channel;
    }

    public bool CanFocus { get; private set; }
    public bool CanIris { get; private set; }

    public static CameraSdk? TryOpen(string host, int port, string user, string password, out string error)
    {
        error = "";
        if (!EnsureInitialized(out error)) return null;

        var login = LoginInfo.Create(host, (ushort)Math.Clamp(port, 1, ushort.MaxValue), user, password);
        var info = DeviceInfo.Create();
        var userId = _login!(ref login, ref info);
        if (userId < 0)
        {
            error = $"HCNetSDK 登入失敗（錯誤碼 {LastError()}）。";
            return null;
        }

        var sdk = new CameraSdk(userId, 1);

        // 停止命令不會移動鏡頭，只用來確認這台機器接不接受 SDK 的焦距／光圈控制。
        sdk.CanFocus = sdk.Ptz(FocusNear, stop: true, speed: 1)
                       || sdk.Ptz(FocusFar, stop: true, speed: 1);
        sdk.CanIris = sdk.Ptz(IrisClose, stop: true, speed: 1)
                      || sdk.Ptz(IrisOpen, stop: true, speed: 1);

        if (!sdk.CanFocus && !sdk.CanIris)
        {
            error = "HCNetSDK 已登入，但這台不支援焦距／光圈控制。";
            sdk.Dispose();
            return null;
        }

        return sdk;
    }

    /// <summary>direction：-1 近、1 遠、0 停止。</summary>
    public bool Focus(int direction)
    {
        if (_disposed) return false;

        if (direction == 0)
        {
            var ok = true;
            if (_focusDirection > 0) ok &= Ptz(FocusFar, stop: true, speed: 1);
            if (_focusDirection < 0) ok &= Ptz(FocusNear, stop: true, speed: 1);
            _focusDirection = 0;
            return ok;
        }

        _focusDirection = Math.Sign(direction);
        return Ptz(direction > 0 ? FocusFar : FocusNear, stop: false, speed: 4);
    }

    /// <summary>direction：-1 關、1 開、0 停止。</summary>
    public bool Iris(int direction)
    {
        if (_disposed) return false;

        if (direction == 0)
        {
            var ok = true;
            if (_irisDirection > 0) ok &= Ptz(IrisOpen, stop: true, speed: 1);
            if (_irisDirection < 0) ok &= Ptz(IrisClose, stop: true, speed: 1);
            _irisDirection = 0;
            return ok;
        }

        _irisDirection = Math.Sign(direction);
        return Ptz(direction > 0 ? IrisOpen : IrisClose, stop: false, speed: 4);
    }

    public void StopAll()
    {
        if (_focusDirection != 0) Focus(0);
        if (_irisDirection != 0) Iris(0);
    }

    private bool Ptz(uint command, bool stop, int speed)
    {
        if (_ptz is null) return false;
        var deviceSpeed = (uint)Math.Clamp(Math.Abs(speed), 1, MaxSpeed);
        return _ptz(_userId, _channel, command, stop ? 1u : 0u, deviceSpeed);
    }

    public void Dispose()
    {
        if (_disposed) return;

        try { StopAll(); } catch { /* 登出前盡量停住 */ }
        _disposed = true;
        _logout?.Invoke(_userId);
    }

    private static bool EnsureInitialized(out string error)
    {
        lock (InitGate)
        {
            if (_initialized)
            {
                error = "";
                return true;
            }

            if (_initFailed)
            {
                error = _initError;
                return false;
            }

            var directory = Path.Combine(AppContext.BaseDirectory, "HCNetSDK");
            var path = Path.Combine(directory, "HCNetSDK.dll");
            if (!File.Exists(path))
            {
                _initFailed = true;
                _initError = $"找不到 HCNetSDK：{path}";
                error = _initError;
                return false;
            }

            try
            {
                // HCNetSDK 會載入同目錄的 HCCore.dll、HCNetSDKCom 等；先把資料夾放進 PATH。
                var current = Environment.GetEnvironmentVariable("PATH") ?? "";
                if (!current.Split(Path.PathSeparator).Any(
                        entry => string.Equals(entry.TrimEnd('\\'), directory.TrimEnd('\\'),
                            StringComparison.OrdinalIgnoreCase)))
                {
                    Environment.SetEnvironmentVariable("PATH", directory + Path.PathSeparator + current);
                }

                if (!NativeLibrary.TryLoad(path, out _library))
                    throw new InvalidOperationException("NativeLibrary.TryLoad 失敗。");

                _login = Export<LoginDelegate>(_library, "NET_DVR_Login_V40");
                _logout = Export<LogoutDelegate>(_library, "NET_DVR_Logout");
                _ptz = Export<PtzDelegate>(_library, "NET_DVR_PTZControlWithSpeed_Other");
                _lastError = TryExport<LastErrorDelegate>(_library, "NET_DVR_GetLastError");

                var init = Export<InitDelegate>(_library, "NET_DVR_Init");
                if (!init())
                    throw new InvalidOperationException("NET_DVR_Init 失敗。");

                var setConnectTime = TryExport<SetConnectTimeDelegate>(_library, "NET_DVR_SetConnectTime");
                setConnectTime?.Invoke(3000, 2);

                _initialized = true;
                error = "";
                return true;
            }
            catch (Exception ex)
            {
                _initFailed = true;
                _initError = "載入 HCNetSDK 失敗：" + ex.Message;
                error = _initError;
                return false;
            }
        }
    }

    private static uint LastError() => _lastError?.Invoke() ?? 0;

    private static T Export<T>(IntPtr library, string name) where T : Delegate =>
        Marshal.GetDelegateForFunctionPointer<T>(NativeLibrary.GetExport(library, name));

    private static T? TryExport<T>(IntPtr library, string name) where T : Delegate =>
        NativeLibrary.TryGetExport(library, name, out var address)
            ? Marshal.GetDelegateForFunctionPointer<T>(address)
            : null;

    private delegate bool InitDelegate();
    private delegate int LoginDelegate(ref LoginInfo loginInfo, ref DeviceInfo deviceInfo);
    private delegate bool LogoutDelegate(int userId);
    private delegate bool PtzDelegate(int userId, int channel, uint command, uint stop, uint speed);
    private delegate bool SetConnectTimeDelegate(uint waitTime, uint tryTimes);
    private delegate uint LastErrorDelegate();

    [StructLayout(LayoutKind.Sequential)]
    private struct LoginInfo
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 129, ArraySubType = UnmanagedType.I1)]
        public byte[] Address;

        public byte UseTransport;
        public ushort Port;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64, ArraySubType = UnmanagedType.I1)]
        public byte[] UserName;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 64, ArraySubType = UnmanagedType.I1)]
        public byte[] Password;

        public IntPtr LoginResult;
        public IntPtr User;

        [MarshalAs(UnmanagedType.Bool)]
        public bool UseAsyncLogin;

        public byte ProxyType;
        public byte UseUtcTime;
        public byte LoginMode;
        public byte Https;
        public int ProxyId;
        public byte VerifyMode;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 119, ArraySubType = UnmanagedType.I1)]
        public byte[] Reserved;

        public static LoginInfo Create(string host, ushort port, string user, string password) => new()
        {
            Address = Fixed(host, 129),
            UserName = Fixed(user, 64),
            Password = Fixed(password, 64),
            Port = port,
            Reserved = new byte[119],
        };

        private static byte[] Fixed(string value, int size)
        {
            var buffer = new byte[size];
            var bytes = Encoding.UTF8.GetBytes(value ?? "");
            Array.Copy(bytes, buffer, Math.Min(bytes.Length, size - 1));
            return buffer;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DeviceInfo
    {
        public DeviceInfoV30 V30;
        public byte SupportLock;
        public byte RetryLoginTime;
        public byte PasswordLevel;
        public byte ProxyType;
        public uint SurplusLockTime;
        public byte CharEncodeType;
        public byte SupportDev5;
        public byte Support;
        public byte LoginMode;
        public int OemCode;
        public int ResidualValidity;
        public byte ResidualValidityValid;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 243, ArraySubType = UnmanagedType.I1)]
        public byte[] Reserved;

        public static DeviceInfo Create() => new()
        {
            V30 = DeviceInfoV30.Create(),
            Reserved = new byte[243],
        };
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct DeviceInfoV30
    {
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 48, ArraySubType = UnmanagedType.I1)]
        public byte[] SerialNumber;

        public byte AlarmInPortCount;
        public byte AlarmOutPortCount;
        public byte DiskCount;
        public byte DeviceType;
        public byte AnalogChannelCount;
        public byte StartChannel;
        public byte AudioChannelCount;
        public byte IpChannelCount;
        public byte ZeroChannelCount;
        public byte MainProtocol;
        public byte SubProtocol;
        public byte Support;
        public byte Support1;
        public byte Support2;
        public ushort DeviceModel;
        public byte Support3;
        public byte MultiStreamProtocol;
        public byte StartDigitalChannel;
        public byte StartDigitalTalkChannel;
        public byte HighDigitalChannelCount;
        public byte Support4;
        public byte LanguageType;

        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 9, ArraySubType = UnmanagedType.I1)]
        public byte[] Reserved;

        public static DeviceInfoV30 Create() => new()
        {
            SerialNumber = new byte[48],
            Reserved = new byte[9],
        };
    }
}
