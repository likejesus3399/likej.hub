using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Likej.Hub.Core.Routers;

/// <summary>路由器支援的能力，畫面依這個決定顯示哪些區塊。</summary>
[Flags]
public enum RouterFeature
{
    None = 0,
    Wan = 1 << 0,
    Lan = 1 << 1,
    Wifi = 1 << 2,
    Clients = 1 << 3,
    Traffic = 1 << 4,
    ClientLinkStats = 1 << 5,
    ClientTraffic = 1 << 6,
    MacFilters = 1 << 7,
    Restart = 1 << 8,
    WanRenew = 1 << 9,
    MacFilterWrite = 1 << 10,
    WanRedial = 1 << 11,
    PortForwarding = 1 << 12,
    DhcpReservation = 1 << 13,
    WebFilter = 1 << 14,
    ScheduledReboot = 1 << 15,

    /// <summary>可以從程式修改 Wi-Fi（SSID／密碼／頻道）。</summary>
    WifiWrite = 1 << 16,

    /// <summary>可以從程式修改 LAN／DHCP 設定。</summary>
    LanWrite = 1 << 17,

    /// <summary>可以設定個別裝置的限速與優先權。</summary>
    Qos = 1 << 18,

    /// <summary>可以設定限時暫停上網（排程封鎖）。</summary>
    Pause = 1 << 19,

    /// <summary>可以啟動 WPS 按鈕配對（PBC）。</summary>
    Wps = 1 << 20,

    /// <summary>可以強制單一台 Wi-Fi 裝置斷線重連（hostapd deauth）。</summary>
    Reconnect = 1 << 21,

    /// <summary>可以切換路由器／橋接（AP）運作模式。</summary>
    ModeSwitch = 1 << 22,
}
