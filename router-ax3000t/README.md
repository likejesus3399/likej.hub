# Xiaomi AX3000T（RD23）路由器 — 資料、設定與操作指引

最後更新：2026-12-19

## 這個目錄是什麼

這裡保存 **Xiaomi AX3000T（RD23）** 從原廠韌體改刷 **OpenWrt 25.12.6** 的完整備份、韌體映像、目前設定匯出與操作說明。
用途：

1. 路由器壞掉時可以還原回原廠或重刷 OpenWrt。
2. 讓後續維護的人（或 AI）不用重新摸索刷機流程與網路設定。
3. 銜接 `likej.hub` 的網路監控功能（per-device 流量、裝置封鎖、埠轉發、DHCP 保留、定時重啟）。

> 這個目錄的文件、腳本與一般設定已納入 git；**備份、韌體映像、`full_info.txt`、`config\wan.txt`、`config\state.txt` 與憑證僅留本機**（見根目錄 `.gitignore`）。請勿任意刪除或覆寫 `backup\` 與 `openwrt-25.12.6\`。

## 硬體與韌體現況

| 項目 | 內容 |
| --- | --- |
| 型號 | Xiaomi Router AX3000T，硬體代號 **RD23** |
| SoC | MediaTek **MT7981**（arm64，aarch64_cortex-a53） |
| Flash | **GigaDevice SPI NAND 128 MiB**（不是 Winbond W25N01KV） |
| 原廠韌體 | MiWiFi **1.0.97**（build 2025-05-15，中國/國際版 RD23） |
| 目前韌體 | **OpenWrt 25.12.6** `r33311-981c978eff`，Linux **6.12.112** |
| 管理位址 | `http://192.168.1.1`（LuCI） |
| 序號 | `<REDACTED>`（備份與本機檔保留） |
| 無線 MAC | 2.4G `d4:53:2a:b0:86:2e`、5G `d4:53:2a:b0:86:2f` |
| 有線 MAC | LAN `d4:53:2a:b0:86:2c`、WAN `d4:53:2a:38:21:8b` |

## 目錄內容

```
router-ax3000t\
├─ README.md                  ← 本文件
├─ AGENTS.md                  ← 給後續 AI 的簡短規則
├─ full_info.txt              ← 刷機前抓的原廠裝置資訊（分割區、NVRAM、版本）
├─ backup\                    ← 原廠完整備份（刷機前，128 MiB）
│  ├─ mtd0_FULL_DUMP.bin      ← 整顆 Flash 完整映像（最重要）
│  ├─ mtd1_BL2.bin … mtd12_KF.bin
├─ openwrt-25.12.6\
│  ├─ openwrt-25.12.6-...-initramfs-factory.ubi   ← 第一次寫入用（已用過）
│  └─ openwrt-25.12.6-...-squashfs-sysupgrade.bin ← 正式系統（目前已安裝）
├─ qos\                       ← 流量整形腳本（內嵌進 Likej.Hub.Core 當資源）
│  ├─ likej-qos.sh            ← tc HTB（上傳 nft mark + fw；下載 LAN 橋接）實作（apply / clear / status / pairs）
│  └─ likej-qos.init          ← procd 開機套用 wrapper
└─ config\                    ← 2026-12-06 從路由器重新匯出的設定
   ├─ system.txt              ← uname、openwrt_release、/proc/mtd、時間
   ├─ network.txt             ← uci show network（ipaddr 已還原成 /24 而非 /32）
   ├─ wireless.txt            ← uci show wireless（SSID／key／channel／htmode）
   ├─ wan.txt                 ← ubus network.interface.wan status＋IPv4/IPv6 路由表
   ├─ firewall.txt            ← uci show firewall（含 likej_blocklist）
   ├─ dhcp.txt                ← uci show dhcp（發放範圍、租約、host 節區）
   ├─ likej_qos.txt           ← uci show likej_qos（限速設定）
   ├─ nlbwmon.txt             ← uci show nlbwmon（累計流量設定）
   ├─ acl-likej-hub.json      ← /usr/share/rpcd/acl.d/likej-hub.json（重刷後要放回並 rpcd restart）
   ├─ state.txt               ← 執行期狀態（介面、service、tc、crontab）
   └─ packages.txt            ← apk 已安裝套件清單
```

> 僅留本機、不進 git：`full_info.txt`、`backup\`、`openwrt-25.12.6\`、`config\wan.txt`、`config\state.txt`（以及任何 `*.local.md`）。

### 映像檔校驗值（SHA256）

- `initramfs-factory.ubi`：`4ec4eb9d5d9e03cf437c0942d9389343e3b70536fbe3a84827db04fcb8482c2f`
- `squashfs-sysupgrade.bin`：`286dbbaf16588c22daeaf6dbc8ca02573a1c30fbeb8592e3ba58b865c8726043`

## 目前設定（已套用到路由器）

### 網路

- LAN：`br-lan` = **192.168.1.1/24**（`lan2 lan3 lan4` 橋接；`lan1` 未使用）
- DHCP：`192.168.1.100`–`192.168.1.249`，租約 12 小時，dnsmasq + odhcpd
- WAN：device `wan`，**PPPoE**（中華電信），帳號 `<REDACTED>`，密碼 `<REDACTED>`，MTU 1492
- **WAN DNS 已固定成 Google**：`network.wan.peerdns='0'`、`network.wan.dns='8.8.8.8' '8.8.4.4'`（不再採用 ISP 配發的 DNS）
- **只有一個 WAN 介面**：`network.wan`（PPPoE，device `pppoe-wan`），已設定 `defaultroute='1'`。原本另外有一個也設成 PPPoE 的 `network.wan6`，等於用同一組帳密撥了第二條 session（`pppoe-wan6`）、還搶走 IPv4 預設路由；2026-12-06 已刪除，wan zone 也只剩 `wan`。
- 為什麼 OpenWrt 會分成 `wan`／`wan6`：這是「按位址族拆介面」的舊設計。IPv4 走 `wan`（pppoe/dhcp/static），IPv6 走 `wan6`；當 IPv6 是**不同來源**時才需要分開，例如 DHCPv6-PD、6rd、DS-Lite，或 ISP 在有線段直接發 DHCPv6。PPPoE 線路用 `option ipv6 'auto'` 就會在同一個 session 內跑 IPv6CP/PD，不需要 `wan6`；常見教學叫你建 `wan6`（proto `dhcpv6`）是給 DHCP 型線路用的，照抄到 PPPoE 就會變成撥兩次。
- 這條線路實測兩條 session 都沒拿到任何 global IPv6（沒有 PD），所以 `wan6` 完全沒作用，只是多佔一條撥號、讓預設路由跑在不預期的介面上。
- WAN 目前已撥號成功，對外 IP 由 ISP 動態配發（驗證當時為 `<ISP_PUBLIC_IP>/32`，gateway `<ISP_GATEWAY>`；實際值只留本機）。
- 時區：`system.@system[0].timezone='CST-8'`、`zonename='Asia/Taipei'`（2026-12-06 改，限時暫停排程用本地時間）

### 防火牆：攝影機 MAC 封鎖

擋住攝影機兩顆網卡對外的流量（保留原 DIR-822 的做法，改用 fw4 規則）：

```
config rule 'likej_blocklist'
        option name 'likej_blocklist'
        option src 'lan'
        option src_mac '54:c4:15:6c:0d:61 ac:83:f3:5f:64:48'
        option dest 'wan'
        option proto 'all'
        option target 'REJECT'
        option enabled '1'
```

- `54:c4:15:6c:0d:61` = 有線網卡，`ac:83:f3:5f:64:48` = Wi-Fi 網卡。
- 只擋 LAN → WAN；區網內（PC ↔ 攝影機）不受影響，不影響 likej.hub 看畫面。`dest 'wan'` 展開成 `jump reject_to_wan`，而該鏈只在 `oifname pppoe-wan` 時才 reject，所以 LAN↔LAN 不會被擋。
- **`src 'lan'` 不能省略**：少了 src，fw4 會把規則放進 `output_wan`（路由器自己發出的流量），LAN→WAN 的轉發根本不經過，規則看起來在、計數器卻永遠是 0（2026-12-06 實測：`forward_lan` 與 `output_wan` 都驗過）。這是先前封鎖「完全沒作用」的原因。
- 生效確認：`nft list ruleset | grep 54:c4:15` 會看到 `chain forward_lan` 內有 `ether saddr { 54:c4:15:6c:0d:61, ac:83:f3:5f:64:48 } ... jump reject_to_wan comment "!fw4: likej_blocklist"`。
- **這條規則由 likej.hub 管理**（`OpenWrtProvider.WriteBlocklistAsync`）。在 App 的「過濾」頁按暫停／恢復就會整份改寫 `src_mac`；清空時整條 section 會被刪除。原本手動建立的 `block_camera` 已整併成同一條。
- 移除：`uci delete firewall.likej_blocklist; uci commit firewall; /etc/init.d/firewall reload`

### 無線網路

| 頻段 | SSID | 模式 | 頻道 | 加密 | 發射功率 |
| --- | --- | --- | --- | --- | --- |
| 2.4G | `chen-2f` | 802.11ax (HE20) | 1 | WPA2-PSK / CCMP | 26 dBm |
| 5G | `chen-2f-5g` | 802.11ax (HE80) | 36 | WPA2-PSK / CCMP | 23 dBm |

- 國家代碼：TW
- Wi-Fi 密碼：**`<REDACTED>`**（兩頻段相同，使用者指定，方便輸入）

#### WPS 按鈕配對（PBC，2026-12-19）

- 套件：`wpad-basic-mbedtls` 已換成 `wpad-mbedtls`（r10），並安裝 `hostapd-utils`（提供 `/usr/sbin/hostapd_cli`）與 `hostapd-common` r10。
- UCI：`wireless.default_radio0.wps_pushbutton='1'`、`wireless.default_radio1.wps_pushbutton='1'`（已 commit；OpenWrt 25 的 `ap.uc` 會轉成 `config_methods=push_button`、`wps_state=2`）。改完必須 `wifi down; sleep 2; wifi up` 讓 hostapd 重建設定；單獨 `wifi reload` 不會重設已啟動的無線電。
- 操作（都需要在 `/usr/share/rpcd/acl.d/likej-hub.json` 白名單內）：`hostapd_cli -i phy0-ap0 wps_pbc`、`hostapd_cli -i phy0-ap0 wps_get_status`、`hostapd_cli -i phy0-ap0 wps_cancel`（5G 換 `phy1-ap0`）。
- 狀態：`wps_get_status` 的 `PBC Status: Active` 代表等待裝置；`Last WPS result: Success` 代表成功；`PBC Status: Timed-out`／`Disabled` 且 last 非 Success 代表停止或失敗。likej.hub 的 Wi-Fi 頁「WPS 快速配對」按鈕會倒數約 2 分鐘，關閉進度視窗會送出 `wps_cancel`。
- 注意：WPS 啟用後只在 hostapd 接受 `wps_pbc` 時開啟約 2 分鐘配對視窗；主 Wi-Fi 的 WPA2 密碼不變。

### 流量統計（即時 iw ＋ 累計 nlbwmon）

**目前流量（即時）**：無線裝置用 `iw dev <phy>-ap0 station dump` 的 `rx bytes`／`tx bytes`，
這是核心層的即時計數器，每隔幾秒取樣一次就得到真正的即時速率（likej.hub 的「目前流量」）。
方向已用實際流量比對過：**station 的 `tx bytes` = 用戶端下載量**、`rx bytes` = 用戶端上傳量。
`iw` 不在 ubus 的預設白名單，必須有一份 ACL：

現行 ACL（含 WPS 用的 hostapd_cli 指令）可參考 `config/acl-likej-hub.json`；除了 `iw ... station dump` 外，另含 `hostapd_cli -i phy0-ap0`／`phy1-ap0` 的 `wps_pbc`、`wps_get_status`、`wps_cancel` 完整指令字串。

放在 `/usr/share/rpcd/acl.d/likej-hub.json`（**UTF-8 無 BOM**），再 `/etc/init.d/rpcd restart`。
之後 `session.login` 的 ACL 會多一個 `likej-hub` 群組。換路由器重刷時要記得重建這個檔。

**累計流量**：有線裝置與長期總量靠 `nlbwmon`（已安裝 `nlbwmon` + `luci-app-nlbwmon`）：

```
netlink_buffer_size   524288      ← 一次讀太多連線時不會掉資料
commit_interval       1m          ← 預設 24h 太久，改成 1 分鐘
refresh_interval      30s
database_directory    /var/lib/nlbwmon
database_generations  10
local_network         '192.168.0.0/16' '172.16.0.0/12' '10.0.0.0/8' 'lan'
```

- **`/var` 是 tmpfs（`/var -> /tmp`）**，所以 nlbwmon 的 DB 重開機就消失。這是刻意的：每分鐘 commit 不會寫 NAND，也不會有磨損；likej.hub 只在乎「自從統計週期開始」的累計量，重開機歸零可以接受。
- 若之後要跨重開機保留，把 `database_directory` 指到 `/etc/nlbwmon` 之類的 overlay 路徑（會開始寫 NAND，請自行評估）。
- 手動查詢：`/usr/sbin/nlbw -c json -g mac`（欄位 `mac, conns, rx_bytes, rx_pkts, tx_bytes, tx_pkts`）。
- **有線裝置的「目前流量」是估算值**：`iw` 只有 Wi-Fi 站位計數器，所以 likej.hub 對有線裝置抓兩次完整讀取的 nlbwmon 累計量相減（查詢節流 2.5 秒、差分門檻 2.5 秒；nlbwmon 約 5 秒刷新，實際約 5～6 秒更新）。標示的速率是這段區間的平均，不是即時值；停止流量後沿用最後速率，連續 90 秒沒有新增流量才顯示「閒置」。
- **注意**：`nlbw -c json -s,` 會失敗（`Unknown option -s,`）；JSON 不要加 `-s`，只有 CSV 才需要自訂分隔符。

### 目前網路接法

```
中華電信 ONT/ADSL ── Xiaomi AX3000T WAN（PPPoE）
        │ LAN 192.168.1.1/24（DHCP 192.168.1.100–249）
        ├── PC 內建網卡 192.168.1.10
        ├── 攝影機（Hikvision）192.168.1.51
        └── Wi-Fi chen-2f / chen-2f-5g（手機、手錶等）

舊 D-Link DIR-822：已退役，請保持關機。
```

- 攝影機已改接到 AX3000T，所以 `likej_blocklist` 規則 **已經生效**。
- PC 另有 USB 網卡「乙太網路 2」（192.168.1.120）；兩張網卡在同 subnet 時路由會不確定，必要時用來源綁定或拔線。

## 憑證（敏感資訊）

| 用途 | 帳號 | 密碼 |
| --- | --- | --- |
| OpenWrt SSH / LuCI root | `root` | `<REDACTED>` |
| Wi-Fi（2.4G/5G） | — | `<REDACTED>` |
| PPPoE（中華電信） | `<REDACTED>` | `<REDACTED>` |

> root 密碼已於 2026-12-06 改為獨立的高強度密碼（16 碼，與 Wi-Fi 不同）。Wi-Fi 仍是使用者指定的 `<REDACTED>`；若之後要對外，建議 Wi-Fi 也換長一點。改 root 密碼後要同步更新 likej.hub `settings.json` 的 `Password` 與 SSH askpass。

## likej.hub 整合（OpenWrt provider）

`likej.hub` 現在有兩個 provider（`src\Likej.Hub.Core\Routers\`）：

| Provider | Id | 說明 |
| --- | --- | --- |
| D-Link DIR-822 | `dlink-dir822` | 舊機，HNAP/SOAP |
| **OpenWrt** | `openwrt` | **目前使用中**，走 ubus over HTTP |

### 連線方式

- **不需要 SSH**：直接用 `POST http://192.168.1.1/ubus` 的 JSON-RPC。
- 登入：`method=call`、`params=["00000000000000000000000000000000","session","login",{"username":"root","password":"<REDACTED>"}]`，取 `result[1].ubus_rpc_session`（預設 300 秒後過期，程式會自動重登）。
- `RouterConfig.User` 若是空的或 `"Admin"`（D-Link 的預設值），會自動換成 `root`。
- 實作：`src\Likej.Hub.Core\Routers\OpenWrtUbus.cs`（傳輸層）＋ `OpenWrtProvider.cs`（資料映射）。

### ubus 權限限制（重要）

root 的 session 只能執行 ACL 允許的東西：

- **可以**：`uci`（讀寫全部 config）、`rc`（`init` 重啟服務）、`hostapd.<phy>-ap0`（`del_client` 踢人、`list_bans`）、`iwinfo`（`assoclist`、`info`）、`luci-rpc`（`getDHCPLeases`、`getHostHints`、`getNetworkDevices`、`getWirelessDevices`、`getBoardJSON`）、`network.interface`（`dump`）、`network.device`（`status`）、`system`（`board`、`info`、`reboot`）、`file`（`read`、`write`、`exec`；`/proc` 路徑的 `read` 一律被拒，要用 exec 白名單，例如 `/bin/cat /proc/net/arp`）。
- **不行**：`network.interface.wan` 的 `status`/`dump`（`Access denied`，改用 `network.interface dump` 一次拿全部）、`file.read /proc/net/*`、`file.exec` 非 ACL 白名單的指令（預設只能跑 `/usr/libexec/nlbwmon-action` 等少數路徑；`iw` 要靠自訂的 `likej-hub.json` ACL 開放）。
- **即時裝置流量要用 `iw`**：`hostapd.<phy>-ap0 get_clients` 是 Access denied，nlbwmon 又只有約 1 分鐘的顆粒度，所以即時速率來自 `iw ... station dump`。
- 因為 `/sbin/uci` 不能透過 `file.exec` 執行，所有設定都走 `uci` ubus 物件，不要用 shell。

### 資料來源對照

| likej.hub 的需求 | OpenWrt 來源 |
| --- | --- |
| WAN/LAN IP、狀態、gateway、DNS | `network.interface dump` |
| 介面累計流量（WAN/LAN/2.4G/5G） | `luci-rpc getNetworkDevices` 的 `stats.rx_bytes/tx_bytes` |
| AP 介面的方向 | **要互換 rx/tx**：AP 的 `rx_bytes` 是「從裝置收到的」，等於用戶端下載量 |
| 無線電（SSID/頻道/功率/加密） | `luci-rpc getWirelessDevices` + `iwinfo info` |
| 用戶端名稱/IP | `luci-rpc getDHCPLeases` + `getHostHints` |
| 用戶端是否在線 | `file exec /bin/cat /proc/net/arp`：ARP 旗標 `0x2` 才算在線。`getHostHints` 會把 DHCP 租約也算成主機（手機關機後仍會出現），不能拿來判斷在線 |
| 用戶端類型／OS | DHCP vendor class（option 60）：dnsmasq 的 `dhcp-script` 寫到 `/var/run/dnsmasq/likej-dhcp-hints.tsv`，程式用 `file exec /bin/cat` 讀取。Android 送 `android-dhcp-XX`、Windows 送 `MSFT 5.0` |
| 訊號/連線速率 | `iwinfo assoclist phy0-ap0` / `phy1-ap0` |
| per-device **即時**流量（無線） | `file exec /usr/sbin/iw dev phy0-ap0 station dump`（5G 用 phy1-ap0），需 `likej-hub` ACL |
| per-device **即時**流量（有線） | 沒有站位計數器，改用兩次完整讀取的 nlbwmon 累計量相減（約 5～6 秒更新，區間平均） |
| per-device 累計流量（含無線、有線） | `file exec /usr/libexec/nlbwmon-action download -f json -g mac` |
| 踢掉裝置（真正斷線） | `hostapd.phy0-ap0 del_client {addr, deauth:true, reason:5, ban_time:0}`（5G 用 `phy1-ap0`） |

### 程式寫入的設定（可在 LuCI 看到）

| 功能 | 寫到哪裡 |
| --- | --- |
| 裝置封鎖清單 | `firewall` 的 `likej_blocklist` 規則（`src_mac` 一串、`dest wan`、`target REJECT`）；清單為空時整條刪除。新封鎖的 Wi-Fi 裝置會用 `del_client` 立刻踢掉。**注意：這條規則不是封鎖名單的唯一來源**——任何 `dest=wan`、非 `likej_pause_*` 的 `src_mac`＋REJECT 規則也都會被列進畫面（例如手動在 LuCI 加的）。 |
| 埠轉發 | `firewall` 的 `redirect` section |
| DHCP 保留 | `dhcp` 的 `host` section（`mac`/`ip`/`name`），寫完重啟 dnsmasq |
| syslog 導向 | `system.@system[0]` 的 `log_ip`/`log_remote`/`log_port`/`log_proto`，重啟 log |
| 定時重啟 | `/etc/crontabs/root` 裡以 `# likej-reboot` 為標記的那一行，重啟 cron |
| 重新啟動 | `system reboot` |
| PPPoE 重撥 | `rc init network restart` |
| Wi-Fi 設定 | `wireless` 的 `radioN`（channel/htmode/txpower/country）與 `default_radioN`（ssid/key/encryption/hidden/disabled），套用後 `rc init wifi reload` |
| LAN／DHCP 設定 | `network.lan.ipaddr`（**含 `/prefix`**）＋ `dhcp.lan` 的 `start`/`limit`/`leasetime`/`ignore`，套用後 reload network 與 dnsmasq |
| 限時暫停上網 | `firewall` 的 `likej_pause_<mac>` 規則（`src_mac`＋`start_time`/`stop_time`/`weekdays`＋`target REJECT`）。fw4 會編譯成 `meta hour`／`meta day`，可跨午夜。時間以**路由器本地時間**為準（2026-12-06 起已設為 `CST-8`／`Asia/Taipei`） |
| 裝置限速／優先權 | uci `likej_qos` 設定檔 ＋ `/etc/likej-qos.sh`（tc HTB：上傳以 nftables 在 NAT 前依來源 IP 設 mark，`pppoe-wan` 以 fw filter 分類；下載 HTB 掛在 LAN 橋接介面 `br-lan` egress，依 DNAT 後目的 IP 分類） |
| 網站過濾 | **尚未支援**（OpenWrt 沒有對應的原生機制，程式會回覆「尚未支援網站過濾」） |
| 設定變更紀錄 | 不寫路由器，記在這台電腦的 `%LOCALAPPDATA%\Likej\Hub\router-audit.jsonl`（JSONL，超過 2 MB 輪替成 `.1`）。路由器本身不記錄 uci／firewall 變更，所以事故發生後只能從這裡追。 |

### App 內可直接操作的網路功能（2026-12-06）

- **無線網路設定**（Wi-Fi 分頁 →「無線設定」）：開關、SSID、密碼（留空＝不變更）、頻道、HT/HE 模式、發射功率、隱藏 SSID。密碼至少 8 碼。
- **區域網路設定**（LAN 分頁 →「LAN 設定」）：路由器 IP、子網路遮罩、DHCP 開關／起始末碼／數量／租約。**改 IP 會斷線**，視窗會先警告。
- **網路品質設定**（LAN 分頁 →「網路品質」）：啟用流量整形、線路總下載／上傳頻寬（Mbps）、Wi-Fi 與有線裝置的預設優先權。關閉時完全不會動 tc。
- **裝置限速與優先權**（裝置詳細資料）：每台裝置可各自設定下載／上傳上限（Mbps）與優先權 0–3；留 0 表示不限速。個別裝置的規則優先於 Wi-Fi／有線的池分類。
  - 只對能查到 IP 的裝置生效：腳本用 MAC 去 `/tmp/dhcp.leases` 查 IP，查不到再查 `/proc/net/arp`，都沒有就跳過。自己設固定 IP 的裝置（例如相機）若曾出現在 ARP 也能套用；完全沒出現過就要先連線一次或做 DHCP 保留。
  - **2026-12-20 v6 修正重大分類 bug**：舊版 v5 在 `pppoe-wan` egress 與 `ifb0` 用 LAN IP 比對，但兩處分別在 SNAT 後、DNAT 前，封包早已換成公網 IP，所以 Wi-Fi／有線池與個別裝置限速**從來沒有命中**，只有全域上限（預設類別 1:30）有效。v6 改在 NAT 前設 mark／在 LAN 橋接介面分類，Wi-Fi、有線與橋接 AP 後方用戶端都適用。
- **限時暫停上網**（裝置詳細資料）：快速「10／30 分鐘、1／2 小時後暫停」，或指定開始／結束時間與星期（例如每天 22:00–07:00）。排程會列在「排程」分頁。
- **設定變更紀錄**（網路紀錄分頁最上方）：封鎖／解除、暫停、LAN、QoS、裝置限速、定時重啟的每次寫入都記時間、動作、變更前後內容，成功與失敗都留；同時顯示檔案路徑。這與下方「路由器系統日誌」不同來源，後者只收路由器送來的 syslog。
- **流量整形安全機制**：`/etc/likej-qos.sh apply` 建完 qdisc 後會確認每個介面真的掛上 htb、且 `pppoe-wan` 還在並保有 IPv4，任一項失敗就自動 `clear` 回滾；`enabled=0` 或頻寬 ≤0 時完全不動 tc。健康檢查**刻意不 ping 外網**：ISP 中斷不該把原本可用的限速拆掉。
- **遠端喚醒（Wake-on-LAN）**（裝置詳細資料）：裝置關機或休眠時，從這台電腦往區網廣播送魔術封包。只對有線裝置顯示（Wi-Fi 裝置斷線後收不到廣播），且**完全不經路由器、不改任何設定**，所以對現用網路零風險。裝置端需在 BIOS／網卡開啟「Wake on LAN」。
- **系統狀態**（總覽頁左下）：韌體版本、運作時間、1／5／15 分鐘平均負載、可用記憶體與儲存空間。資料來自 ubus `system board` 與 `system info`（唯讀，不寫任何設定）；`system info` 的 `load` 是平均值乘以 65536，程式已換算。

### 驗證方式

專案外有一個小工具可以直接打路由器（不會動到 likej.hub 的設定）：

```powershell
cd C:\Users\likejesus\AppData\Local\Temp\opencode\provtest
dotnet run -c Debug --project provtest.csproj
```

它會印出 WAN/LAN/RADIO/TRAFFIC/CLIENT/DHCPCLIENTS/PORTS/BLOCKLIST/SYSLOG/REBOOT 的即時值。

## 刷機歷程（2026-12-05）

1. 原廠 1.0.97 先完成網頁初始化（國家 TW、管理密碼、Wi-Fi `chen-2f`）。
2. 用 **XMiR-Patcher**（<https://github.com/openwrt-xiaomi/xmir-patcher>）的 `get_icon` 漏洞開 SSH：
   - 需要原廠網頁密碼；腳本會在本機開 8080 的 HTTPS 服務並加防火牆規則。
   - 成功後 dropbear 開在 22 port。
3. `read_info.py` 確認 MT7981、GigaDevice NAND、12 個分割區。
4. `create_backup.py` 完整備份所有分割區與整顆 Flash（就是 `backup\`）。
5. `install_fw.py` 把 `initramfs-factory.ubi` 寫到 **ubi1**、設 boot flag、重開進 initramfs。
6. 從 initramfs 用 `sysupgrade -n` 寫入 `squashfs-sysupgrade.bin`，完成 OpenWrt 安裝。
7. 第一次設定時把 LAN 改成 192.168.1.1，因只設 `ipaddr` 沒設 `netmask` 而變成 `/32`，導致 DHCP 不發 address（用戶端拿到 169.254.x）。補上 `netmask=255.255.255.0` 後恢復。
8. 設定 PPPoE、Wi-Fi 密碼 `<REDACTED>`、root 密碼 `<REDACTED>`，並把備份搬進本目錄。
9. 安裝 `nlbwmon` + `luci-app-nlbwmon`，把 `commit_interval` 改成 `1m`、`net.core.rmem_max` 設為 `1048576`（寫進 `/etc/sysctl.conf`）。
10. 寫好 likej.hub 的 `openwrt` provider，所有寫入路徑（封鎖、埠轉發、DHCP 保留、syslog、定時重啟）都對真機驗證過並清理乾淨。

### 目前的分割區配置（OpenWrt 安裝後）

```
mtd0 BL2 1M        mtd5 crash 256K
mtd1 Nvram 256K    mtd6 crash_log 256K
mtd2 Bdata 256K    mtd7 KF 256K
mtd3 Factory 2M    mtd8 ubi_kernel 34M (0x02200000)
mtd4 FIP 2M        mtd9 ubi 78M (0x04e00000)
```

原廠配置是 `ubi` + `ubi1` 各 34M、`overlay` 32M、`data` 12M；OpenWrt 把後面合併成 78M 的 `ubi`。還原時要注意這個差異。

## 還原原廠韌體

**原廠完整映像**：`backup\mtd0_FULL_DUMP.bin`（134,217,728 bytes = 128 MiB）。
單一分割區檔案（`mtd1_BL2.bin` 等）是方便比對／區域還原用。

建議做法（風險較低）：

1. 先確認要還原的機器就是同一台（NAND 型號、分割表要一致）。
2. 用 MTK 的 U-Boot / TFTP 或原廠救援模式載入 `mtd0_FULL_DUMP.bin`；不要在不確定的情況下直接 `mtd write` BL2/FIP，寫錯會變磚。
3. 若只是要回到 OpenWrt 乾淨狀態，重新 `sysupgrade -n` 即可，不需要動備份。

> 原廠 `mtd0_FULL_DUMP.bin` 內含出廠 NVRAM/Bdata（`rand_key`、`rand_nonce`、SN 等），屬敏感資料，不要外流。

## 待完成事項

1. **網站過濾**：OpenWrt 沒有原生對應，若需要得另外裝（例如 `banip`／`https-dns-proxy`）再寫進 provider。
2. **跨重開機的流量統計**：目前 DB 在 tmpfs，重開機歸零。若需要保留，改 `nlbwmon` 的 `database_directory`。
3. 若之後在 likej.hub 看到裝置「目前流量」全部為空，先確認 `/usr/share/rpcd/acl.d/likej-hub.json` 還在、且 `rc list` 裡 `rpcd` 是 running；改完 ACL 要 `/etc/init.d/rpcd restart`。
4. 若「累計流量」不更新，先確認 `/etc/init.d/nlbwmon status`（`rc list` 也看得到）。
5. **限時暫停的時間是路由器本地時間**，2026-12-06 起已設為 `CST-8`／`Asia/Taipei`（`system.@system[0].timezone='CST-8'`、`zonename='Asia/Taipei'`），所以程式直接用 `DateTime.Now` 即可。若之後再改時區，已建立的排程時間要重新換算。
6. **QoS 依賴 tc 套件**：`tc-full`（不是 tc-tiny）、`kmod-sched-core`（HTB、cls_fw）與 nftables（fw4 內建）。v6 已不再使用 `ifb0`，舊的 `kmod-ifb` 可留著（clear 會順手清掉舊 v5 的 ifb qdisc）。重刷韌體後要重裝，否則「網路品質」套用會失敗（會回報錯誤，不會斷網）。
7. **QoS 設定是 uci `likej_qos`**（`/etc/config/likej_qos`），需要 `/usr/share/rpcd/acl.d/likej-uci.json` 開放 uci 讀寫；`/etc/likej-qos.sh` 與 `/etc/init.d/likej-qos` 由 provider 自動以內嵌資源寫入（需要 `likej-hub.json` 的 file.write 授權）。
   - 腳本版本在 `VERSION`（目前 6），provider 用 `status` 輸出的第一行 `version=…` 比對，不同就自動重寫。改動腳本一定要遞增，否則路由器上的舊版不會被換掉。**不要新增 `version` 子指令**：rpcd 的 `file.exec` ACL 是指令＋參數的完整字串白名單（只有 `apply`/`clear`/`status`/`pairs`），新參數會直接被擋成 code 6（實測過）。
   - 健康檢查只驗 qdisc 存在與 `pppoe-wan` 仍有 IPv4，**不要改成 ping 8.8.8.8**：ISP 斷線時會把原本可用的限速拆掉。
8. **一次性暫停靠 cron 自動恢復**：規則仍是 `firewall.likej_pause_<mac hex>`，恢復靠 `/etc/crontabs/root` 裡標記 `# likej-pause-end <section>` 的那一行。若手動刪掉規則，記得一起刪該行（或從 App 按「取消暫停」）。重開機後 crontab 會保留（在 overlay），計數器與規則也會保留。
   - **暫停 ≠ 封鎖**：封鎖名單只看 `dest=wan` 且名稱不是 `likej_pause_` 開頭的 REJECT 規則。若把兩者混在一起，暫停中的裝置會顯示成「已封鎖」，而「解除封鎖」會刪掉暫停規則卻留下 cron。
   - 程式對 crontab 是整份覆寫，所以 `ReadCrontabAsync` 讀不到時會丟例外中止（用 `file.stat` 的 4 = 不存在來分辨），不會清掉別人的排程。
9. **重置 / 重刷後要重建的東西**（使用者 2026-12-06 曾自行重置一次，以下全部消失）：
   - Wi-Fi：`chen-2f` / `chen-2f-5g`（psk2+ccmp、`<REDACTED>`、ch1 HE20 / ch36 HE80、country TW、`disabled=0`）
   - `/usr/share/rpcd/acl.d/likej-hub.json`（`iw … station dump`、`likej-qos.sh`、file.write）與 `likej-uci.json`（uci `likej_qos`），改完 `/etc/init.d/rpcd restart`
   - `apk add nlbwmon luci-app-nlbwmon`（累計流量）、`tc-full kmod-sched-core`（流量整形；`kmod-ifb` 僅舊版 v5 需要，留著可讓 clear 清舊 qdisc）
   - `/etc/likej-qos.sh`、`/etc/init.d/likej-qos`（provider 首次套用時會在 ACL 允許下自動寫回）
   - 相機封鎖規則 `firewall.likej_blocklist`（在 App「過濾」頁重新勾選即可）
   - WAN DNS `8.8.8.8`/`8.8.4.4`、時區 `CST-8`/`Asia/Taipei`
   - **root 密碼**：重置後會回到預設（無密碼或 `<REDACTED>`），改回 `<REDACTED>` 後要同步更新 `settings.json` 與 askpass.cmd

## SSH 連線方式（Windows）

路由器 root 密碼：`<REDACTED>`。

互動式：

```powershell
ssh root@192.168.1.1
```

非互動（腳本用）需要 askpass。建立一個 `askpass.cmd`：

```bat
@echo <REDACTED>
```

然後：

```powershell
$env:SSH_ASKPASS = "C:\path\to\askpass.cmd"
$env:SSH_ASKPASS_REQUIRE = "force"
$env:DISPLAY = "localhost:0"
ssh -o StrictHostKeyChecking=no -o UserKnownHostsFile=NUL `
    -o PreferredAuthentications=password -o PubkeyAuthentication=no `
    -o NumberOfPasswordPrompts=1 root@192.168.1.1 "uci show network"
```

> **一般情況不需要 SSH**：likej.hub 與大部分查詢直接用 `http://192.168.1.1/ubus` 就好。

## 注意事項（踩過的坑）

- **`/32` 陷阱**：只設 `network.lan.ipaddr` 而沒設 `netmask`，netifd 會給 `/32`，dnsmasq 不會發 DHCP，用戶端變成 169.254.x。
- 改 LAN IP 後，Windows 可能還持有舊租約；要 `ipconfig /release` + `/renew`，或停用/啟用網卡。
- 兩張網卡同 subnet / 同 metric 時，路由會不確定；必要時綁來源位址（`curl --interface`、`ssh -b`）或拔掉其中一條。
- 用 PowerShell 把含 BOM 的腳本 pipe 給 `sh -s` 會出現 `sh: ﻿echo: not found`；請用純 ASCII、無 BOM。
- **`curl` 從 PowerShell 傳 JSON 給 `/ubus` 時不要用 inline `--data-binary '<json>'`**，會被引號吃壞變成 `{"code":-32700,"message":"Parse error"}`。要先把 JSON 寫成 **無 BOM** 的暫存檔，再用 `--data-binary "@file"`。
- `nlbw` 不支援 `-h`；JSON 輸出不能加 `-s` 分隔符參數。
- `network.interface.wan status` 會 `Access denied`，但 `network.interface dump` 含完整 WAN 資訊。
- 舊 DIR-822 的 Wi-Fi/PPPoE 密碼在 HNAP 裡是加密 blob，無法直接解出；新路由器已直接用 PPPoE 帳密，不需要舊密碼。
- root 密碼已於 2026-12-06 改為獨立的 16 碼高強度密碼；**不要再改回與 Wi-Fi 共用**。變更前務必先確認 likej.hub `settings.json` 與 askpass 會同步更新，否則程式與 SSH 會登入失敗。
- **MAC 封鎖只擋「新連線」**：fw4 的 `chain forward` 第一條是 `ct state established/related accept`，比 `forward_lan` 的 MAC 規則更早，所以剛封鎖的裝置，已建立的連線會繼續通到 conntrack 過期。路由器沒有 `conntrack` 指令可清（`no-conntrack`），要立刻生效只能讓裝置重連網路或等逾時。
- **「在線」只認 ARP 與 Wi-Fi 關聯清單**：`getHostHints` 會把 DHCP 租約也回報成主機，所以手機／電腦關機後租約還在（12 小時），照它判斷會整份清單全綠。現在在線判定是 `/proc/net/arp` 的 Flag `0x2` 或 `iwinfo assoclist`；離線裝置保留租約 IP 並顯示「上次 IP」。限制：有線裝置若閒置到 ARP 項目被回收，會短暫顯示離線（下次有流量就回來）；Wi-Fi 以關聯清單為準，最準。
- **離線要顯示「上次 Wi-Fi／有線」得靠本機歷史**：路由器不提供「這台以前是無線」的資訊，`DeviceHistory`（`%LOCALAPPDATA%\Likej\Hub\device_history.json`）會在每次刷新記錄線上裝置的介面，離線後才有得顯示。歷史檔版本 3 起才正確；舊版把租約當上線，會把離線手機記成「有線」，版本不符時整份作廢重記是刻意的。
- **Android 的隨機 MAC 是「每個 SSID 一組」**：`chen-2f` 與 `chen-2f-5g` 被視為兩個網路，所以手機從 5G 漫遊到 2.4G 時會換一個 MAC、重新要 IP，路由器眼裡就是另一台裝置。因此同一支手機可能同時有一列在線（新 MAC）、一列離線（舊 MAC）。**不按名稱合併**（名稱會重複，兩支同型手機同名時，合併會把真的離線那台藏掉）：不同 MAC 就是不同台，離線舊列用歷史記住的名稱（`LastName`）補上，顯示上次上線時間與 MAC，隨租約過期自然消失。也因為身分是 MAC，自訂名稱、封鎖、限速這類設定不會跟著換過去。
- **裝置類型／OS 只顯示有「行為證據」的**：名稱（`Pixel-6a`、`DESKTOP-…`）是使用者或裝置自己能隨意改的，只能用來推測。`DeviceHints` 把名稱關鍵字與 TTL 一律標成 `Sure=false`，畫面不顯示（寧可空白也不要標錯）；確定答案只來自 **DHCP vendor class**（option 60）、mDNS/SSDP 服務與開放埠（62078、445、631…）。`device_hints.json` 版本 5 起才包含 DHCP 這項證據，舊快取會作廢。手機不一定開任何埠，但拿 IP 時一定會送 vendor class，所以 Android 能穩定標出來（只標 OS，不硬分是手機還是平板）。
- **「強制重連」只踢 Wi-Fi、只影響那一台**：裝置詳情視窗的按鈕呼叫 `hostapd.<phy>-ap0 del_client`（`deauth=true`、`reason=5`、`ban_time=0`），裝置幾秒內自己連回並重新 DHCP。**hostapd 對不在線的 MAC 也回成功**，所以程式會先用 `iwinfo assoclist` 確認它在關聯清單裡，不在就回「沒有東西可以重連」。手機休眠時可能等到下次醒來才重連；有線裝置沒有對等做法，按鈕不顯示。踢掉後裝置可能改連另一個頻段，隨機 MAC 也會跟著換（見上一條），所以「舊位址離線、新位址上線」是正常的，清單會多一列舊的（離線），不會自動合併。這也順便讓裝置重新送 DHCP vendor class（見上一條）。**Android 的隨機 MAC 有可能在重連後換一個**（例如 Pixel-8a 從 b6:b2:… 變成 f2:cc:…），這時會看到兩列同名裝置，靠 MAC 與「上次上線」分辨；舊列會隨租約過期消失。手機休眠時重連可能要幾分鐘，畫面每 30 秒才刷新一次。另外**重連 Wi-Fi 不等於會重新要 IP**：租約還有效時手機常直接沿用，vendor class 要等到續租（租約 12 小時，約第 6 小時）才會出現。
- **dnsmasq 的 `dhcp-script` 跑在 ujail 裡**：jail 內只有 `/var/run/dnsmasq` 可寫，而且 `sed`／`tr`／`date` 這些外部指令不在 jail 內（連 PATH 都不完整），腳本只能用 shell 內建。`likej-dhcp-hint` 因此只做「把 MAC／IP／hostname／vendor class／option 55 用 tab 分隔附加到 `/var/run/dnsmasq/likej-dhcp-hints.tsv`」；解析、轉小寫都在程式端做。設定在 `dhcp.@dnsmasq[0].dhcpscript`。若把輸出改回 `/tmp`，因為掛載隔離，主機端永遠看不到（2026-12-06 實測）。
- **封鎖規則的 `src_mac` 絕對不能空白**：fw4 對空白的 `src_mac` 不是「條件不成立」，而是把 MAC 條件整段省略。`src='lan'` ＋空白 → `forward_lan` 變成 `meta l4proto tcp/udp jump reject_to_wan`（全內網 TCP/UDP 被拒）；少了 `src` 的空白規則落在 `output_wan`，擋掉的是路由器自己的 TCP/UDP，包含 dnsmasq 往上游的查詢（等於全家 DNS 死）。兩種情況 **ICMP 都還會通**，所以「路由器 ping 得到外網、所有裝置卻上不了網」正是這個症狀（2026-12-06 用 `fw4 print` 實測，見變更紀錄）。
- **IPv6 目前沒有預設路由**：`ip -6 route` 只有 `fd26:8ae0:9304::/64 dev br-lan`（ULA）與各介面 `fe80::/64`，`ping -6` 對外回 `Network unreachable`。2026-12-06 刪掉 `wan6` 後，IPv4 預設路由已回到 `pppoe-wan`；IPv6 仍拿不到（PPPoE session 只建立 IPv6CP 的 link-local，ISP 沒給 PD），所以 odhcpd 還是會週期性記 `No default route present`——這是「這條線路沒有 IPv6」的正常反應，不影響 IPv4。若要連這個警告都消掉，可把 `dhcp.lan.dhcpv6='disabled'`、`dhcp.lan.ra='disabled'`，但裝置就不會拿到 ULA。

## 變更紀錄

- **2026-12-19（WPS 按鈕配對）**：將 `wpad-basic-mbedtls` 換成 `wpad-mbedtls` 並安裝 `hostapd-utils`，UCI 開啟兩個介面的 `wps_pushbutton='1'`；ACL 增加六條 `hostapd_cli` 指令白名單。likej.hub 的 OpenWrt provider 新增 WPS PBC 支援（`OpenWrtWps`），透過 ubus `file.exec` 呼叫 `wps_pbc`／`wps_get_status`／`wps_cancel`，Wi-Fi 分頁的「WPS 快速配對」按鈕即可使用。更換套件後若介面消失，執行 `ubus call network.wireless down; sleep 2; ubus call network.wireless up` 可完整重建兩個 AP。

- **2026-12-06（顯示 SSID／頻段／Wi-Fi 世代）**：裝置列的連線方式改為「Wi-Fi 2.4G」／「Wi-Fi 5G」；詳細資料頁顯示「Wi-Fi · 5 GHz · chen-2f-5g · Wi-Fi 6」。SSID 與頻段來自 iwinfo assoclist 是從哪個 AP 介面回報（BuildRadios 的 2.4G／5G 介面與 SSID），世代則由 iw station dump 的速率字串判讀（EHT=Wi-Fi 7、HE=6、VHT=5、HT/MCS=4）。都只有在線時才有，離線不猜。
- **2026-12-06（不同 MAC 就是不同台）**：取消「同名離線列收合」。名稱會重複（兩支都叫 iPhone），任何靠名稱的合併都可能把另一台真的離線的裝置藏起來。現在手機換隨機 MAC 時會多一列舊的（離線、顯示上次上線時間與 MAC），舊列隨租約過期自然消失；需要辨識時看 MAC。
- **2026-12-06（隨機 MAC 換頻段）**：實測 Pixel-8a 按「強制重連」後從 `phy1-ap0`（5G）改連 `phy0-ap0`（2.4G），隨機 MAC 由 `b6:b2:bc:39:b3:1b` 變成 `f2:cc:22:a7:44:3b`、IP 由 .217 變成 .124，於是清單同時出現「Pixel-8a 上線」與「Pixel-8a 離線」。當時的做法是 `DeviceHistory` 新增 `LastName`，在離線列沒有名稱時先用歷史補，再隱藏與在線 Wi-Fi 裝置同名的離線列（僅限曾連過 Wi-Fi 的）；**此規則已於同日取消**（見「不同 MAC 就是不同台」），因為同名手機不只一支時會藏錯。同時把「在線但沒 vendor class」的提示改成正確說法：重連 Wi-Fi 不一定會重新要 IP，要等續租。
- **2026-12-06（強制重連按鈕）**：裝置詳情視窗新增「強制重連」，只對**在線的 Wi-Fi 裝置**顯示。實作是 `OpenWrtProvider.ReconnectAsync`：先用 `iwinfo assoclist` 確認 MAC 真的在關聯清單（hostapd 對不存在的 MAC 也會回成功），再對兩個 AP 介面送 `hostapd del_client`（`deauth=true`、`reason=5`、`ban_time=0`，只是踢掉、不封鎖）。實測 Galaxy Tab 在 deauth 後約 22 秒自己連回，且重新 DHCP 後 vendor class 補上（`android-dhcp-14`）。每次操作寫入設定變更稽核。
- **2026-12-06（裝置類型穩定化）**：原本「Android」等標籤是用裝置名稱猜的（名稱含 `pixel` 就標 Android），名稱可隨意改，已全部改為 `Sure=false`、畫面不顯示。新增 DHCP vendor class 擷取：`/usr/libexec/likej-dhcp-hint` 由 dnsmasq 的 `dhcp-script` 呼叫，寫入 `/var/run/dnsmasq/likej-dhcp-hints.tsv`（dnsmasq 在 ujail 內，只有這個目錄可寫，且沒有外部指令可用，腳本只用 shell 內建）。App 讀取後：`android-dhcp-*`→Android、`MSFT 5.0`→Windows、`dhcpcd`／`udhcp`→Linux，都算確定；ACL 增加 `"/bin/cat /var/run/dnsmasq/likej-dhcp-hints.tsv":["exec"]`。vendor class 只在裝置實際做 DHCP 時才會有，所以舊裝置要等下一次續租／重連才會補上。
- **2026-12-06（裝置離線判定）**：修正「所有裝置都顯示上線、離線手機被畫成有線」。原因是 `dhcp ipv4leases` 與 `getHostHints` 都把租約當成上線，且沒有記錄介面。現在在線判定改用 `/proc/net/arp`（Flag `0x2`）＋ `iwinfo assoclist`；`file.read` 對 `/proc` 一律 code 6，所以 ACL 增加 `"/bin/cat /proc/net/arp":["exec"]` 白名單。同時 provider 會呼叫 `DeviceHistory.Observe`，離線時顯示上次 IP／上次 Wi-Fi／上次離線時間；`DeviceHistory` 版本升到 3（舊資料的介面記錯，直接作廢）。實測：7 台裝置 = Wi-Fi 4、有線 2、離線 1（Pixel-6a 顯示上次 IP 192.168.1.202）。
- **2026-12-06（設定變更稽核）**：新增本機稽核紀錄 `router-audit.jsonl`（`%LOCALAPPDATA%\Likej\Hub`），封鎖／解除、暫停、LAN、QoS、裝置限速、定時重啟的每次寫入都記時間、動作與變更前後內容，成功失敗都留，顯示在「網路紀錄」分頁最上方。原因：路由器不會記錄 uci／firewall 變更，「網路紀錄」原本只收路由器 syslog，事故後查不到是誰、什麼時候改的規則。
- **2026-12-06（WAN 介面整併）**：刪除 `network.wan6`（它也是 PPPoE，等於同一組帳密撥了第二條 session `pppoe-wan6`，並持有 IPv4 預設路由），只留 `network.wan` 並設 `defaultroute='1'`；wan zone 也只剩 `wan`。刪除時 `network reload` 後預設路由一度消失（`ping` 回 `Network unreachable`），`ifup wan` 後恢復成 `default via <ISP_GATEWAY> dev pppoe-wan`，IPv4／DNS／DHCP 全部驗過。
- **2026-12-06（全網斷線的真正機制）**：使用者回報「停用那條 blocklist 後就恢復」，而且當時路由器 ping 得到外網。用 `fw4 print` 逐項驗證後，唯一能同時造成這兩件事的就是「已啟用、`dest=wan`、REJECT、`src_mac` 空白」：fw4 會把 MAC 條件整段省略，只 reject TCP/UDP，ICMP 不受影響 → 所有裝置的 DNS／網頁全死、路由器 ping 卻正常。程式端已不可能寫出空白清單（清單空＝直接刪規則），並新增 `RouterInfo.FilterWarning`：載入時若發現這種規則，「過濾」頁會顯示「警告：規則沒有指定 MAC，等於封鎖所有裝置」。
- **2026-12-05**：完成 OpenWrt 25.12.6 刷機；LAN 192.168.1.1；Wi-Fi `chen-2f`/`chen-2f-5g`；root 與 Wi-Fi 密碼 `<REDACTED>`；PPPoE 已設定；備份與設定檔移入本目錄；新增 README 與 AGENTS。
- **2026-12-05（續）**：實體切換；LAN 改為 `192.168.1.1/24`；WAN PPPoE 撥號成功取得對外 IP；攝影機改接到新機並以封鎖規則擋對外（當時叫 `block_camera`，現已整併為 `likej_blocklist`）；安裝 nlbwmon 並調整 `commit_interval=1m`。
- **2026-12-05（續）**：likej.hub 新增 OpenWrt provider；封鎖清單改讀寫所有 `src_mac + REJECT` 的 fw4 規則；新增 `/usr/share/rpcd/acl.d/likej-hub.json` 開放 `iw ... station dump`，裝置「目前流量」改由 `iw` 即時計算，累計量仍用 nlbwmon。
- **2026-12-05（續）**：likej.hub 新增 `openwrt` provider（ubus over HTTP、per-device 流量、hostapd 踢人、埠轉發／DHCP 保留／syslog／定時重啟），設定切換到 `Provider: "openwrt"`，所有寫入路徑對真機驗證通過。
- **2026-12-06**：使用者自行重置路由器後，重新套用 Wi-Fi（`chen-2f`／`chen-2f-5g`、key `<REDACTED>`、ch1 HE20／ch36 HE80、country TW）；root 密碼改為獨立 16 碼高強度密碼（與 Wi-Fi 不同），並同步更新 likej.hub `settings.json`、SSH askpass 與本文件。
- **2026-12-06（封鎖規則修正）**：發現 `likej_blocklist` 缺 `src 'lan'`，fw4 把它放進 `output_wan`，實測 counter 恆為 0——既擋不住攝影機的 WAN 流量，這條「有 MAC、缺 src」的規則也不會影響內網（真正造成全網斷線的是 `src_mac` 空白的變體，見下一條）。已在程式 `WriteBlocklistAsync` 固定寫入 `src=lan`、`BlockSections` 要求 `src` 非空，並修正路由器上的實體規則；現在規則位於 `forward_lan`，只擋兩個攝影機 MAC 的對外流量。
- **2026-12-06（穩健性修正）**：
  - 封鎖名單不再把 `likej_pause_*` 當成封鎖規則（否則「解除封鎖」會刪掉暫停規則、留下孤兒 cron），且只認 `dest=wan` 的 REJECT。
  - `WriteBlocklistAsync` 在第一次 uci 寫入前逐筆驗證 MAC（原本 `zz:zz` 會靜靜消失並讓呼叫端誤以為成功、順手解鎖另一台裝置）。
  - `ReadCrontabAsync` 用 `file.stat` 分辨「不存在」與「讀取失敗」，讀不到就中止，不再整份覆寫使用者的 cron。
  - `ApplyLanSettingsAsync` 驗證 `leasetime`／start／start+limit，寫完檢查 dnsmasq，失敗自動還原。
  - 只踢新封鎖的 Wi-Fi 裝置（原本整份名單重踢，解除一台會害其他台斷線）。
  - 用戶端清單改成就地更新（`ClientRowVm.Update`），不再每 3 秒重建，詳細視窗的資料也會跟著更新。
  - ubus 登入加 single-flight（避免輪詢與刷新各自登入、在路由器留下大量 session）；無線介面名稱快取 10 分鐘；`DeviceHints` 的探測移到全域鎖外；`OutageLog` 對外只給副本。
  - 45 秒逾時涵蓋整段刷新；逾時會顯示「路由器回應逾時」而不是靜默卡住。
  - `likej-qos.sh` v3：版本併在 `status` 第一行（ACL 只放行 apply/clear/status/pairs），健康檢查改看 qdisc 與 WAN 介面，不再用 ping 8.8.8.8（外網中斷不會誤回滾）。
  - `likej-qos.sh` v6（2026-12-20）：修正 NAT 後分類不到造成個別裝置限速與 Wi-Fi／有線池優先權完全無效；上傳改 nftables prerouting 標記＋tc fw filter，下載改 br-lan egress HTB。
  - **AP 模式（DIR-822 橋接）**：DIR-822 只是 L2 橋接，防火牆／封鎖／暫停／QoS 都要設在上游 AX3000T。Android 每個 SSID 的隨機 MAC 不同，請認目前上線的那個 MAC（或關閉該 SSID 的隨機 MAC）；暫停舊 MAC 不會影響目前連線。
