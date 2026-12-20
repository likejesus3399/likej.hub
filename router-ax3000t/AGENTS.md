# AGENTS.md — router-ax3000t

給後續 AI／維護者的簡短規則。**動手前先讀 `README.md`。**

## 這個目錄

- `backup\`：原廠完整 Flash 備份（128 MiB）與各分割區。**不可刪除、不可覆寫。**
- `openwrt-25.12.6\`：目前使用的 OpenWrt 映像。**不可刪除。**
- `config\`：2026-12-06 的設定匯出（network/wireless/firewall/dhcp/system/likej_qos/nlbwmon/state/packages），僅供參考；實際設定以路由器為準。
- `qos\`：`likej-qos.sh` 與 `likej-qos.init`，內嵌進 `Likej.Hub.Core` 當資源，provider 會自動寫到路由器。
- `full_info.txt`：原廠硬體/分割區資訊，含敏感 NVRAM 資料。

## 路由器

- 位址：`192.168.1.1`（LuCI `http://192.168.1.1`）
- root 密碼：`<REDACTED>`（2026-12-06 起獨立、與 Wi-Fi 不同）
- Wi-Fi 密碼：`<REDACTED>`（使用者指定）
- 韌體：OpenWrt 25.12.6 `r33311-981c978eff`（kernel 6.12.112），Xiaomi AX3000T RD23 / MT7981 / GigaDevice 128 MiB NAND
- Wi-Fi：`chen-2f`、`chen-2f-5g`，WPA2-PSK `<REDACTED>`（2.4G ch1 HE20 / 5G ch36 HE80，country TW）
- WAN：PPPoE `<REDACTED>` / `<REDACTED>`，MTU 1492；**已撥號成功**
- LAN：`192.168.1.1/24`，DHCP 100–249；PC 內建網卡 192.168.1.10
- 舊 DIR-822：已退役，應保持關機（若還開著會與新機搶 192.168.1.1）
- 防火牆：`firewall.likej_blocklist`（provider 管理）以 `src_mac` 擋攝影機兩張網卡（`54:c4:15:6c:0d:61`、`ac:83:f3:5f:64:48`）往 WAN；規則必須是 `src='lan'` ＋ `dest='wan'`，如此才會落在 `forward_lan`。攝影機 `192.168.1.51` **已在新機 LAN**，規則已生效。原本手動的 `block_camera` 規則已被整併進來。

## likej.hub 整合（重點）

- 設定檔 `C:\Users\likejesus\AppData\Local\Likej\Hub\settings.json` 的 `Provider` 現在是 **`"openwrt"`**（不是 `dlink-dir822`）。
- 程式在 `src\Likej.Hub.Core\Routers\OpenWrtUbus.cs`（ubus over HTTP）＋ `OpenWrtProvider.cs`。
- **不要用 SSH 做設定查詢**；用 `POST http://192.168.1.1/ubus`。`config.User` 為空或 `"Admin"` 時會自動換成 `root`。
- 權限限制：`network.interface.wan status`、`file.read /proc/net/*`、`file.exec` 非白名單指令都會 Access denied。要拿介面資料用 `network.interface dump`、`luci-rpc getNetworkDevices`。
- 程式寫入的是真實 uci 設定，LuCI 看得到：`firewall` 的 `likej_blocklist` 規則、`firewall` 的 `redirect`、`dhcp` 的 `host`、`system` 的 `log_*`、`/etc/crontabs/root` 的 `# likej-reboot` 行。**測試後要把這些清乾淨。**
- 裝置自訂名稱存在 `dhcp` 的 `host` 節區 `name`；清除名稱時若有固定 IP 只刪 `name` 選項，沒有 IP 就整筆刪除（`RenameClientAsync`）。名稱留空＝回到裝置自己的 hostname。
- 網站過濾未支援（provider 會回「尚未支援網站過濾」）。
- **設定變更稽核**：`src\Likej.Hub.Core\Net\RouterAudit.cs` 把每次設定寫入記到 `%LOCALAPPDATA%\Likej\Hub\router-audit.jsonl`（JSONL，>2 MB 輪替成 `.1`），顯示在「網路紀錄」分頁最上方。路由器不記錄 uci／firewall 變更，事故後只能靠這份。新增任何會改路由器設定的入口時，記得在 `RouterViewModel` 對應的包裝方法裡一起 `Audit(...)`，**成功與失敗都要記**（失敗要帶 error），否則事後一樣查不到。
- per-device **目前流量**靠 `iw dev <phy>-ap0 station dump`，需要 `/usr/share/rpcd/acl.d/likej-hub.json`（UTF-8 無 BOM）開放，改完要 `/etc/init.d/rpcd restart`。**重刷韌體後這個 ACL 會消失**，要記得重建。
- per-device **累計流量**靠 `nlbwmon`（`commit_interval=1m`，DB 在 tmpfs，重開機歸零是預期的）。
- **在線判定只看 ARP 與 Wi-Fi 關聯清單**：`luci-rpc getHostHints` 會把 DHCP 租約也當主機（關機後還在），不能當在線依據。ARP 要用 `file exec` 跑 `/bin/cat /proc/net/arp`（`file.read` 對 /proc 一律回 code 6，ACL 白名單是完整指令字串），Flag `0x2` 才算在線；離線裝置保留租約 IP 當「上次 IP」。`DeviceHistory.Observe` 由 OpenWrt provider 在每次刷新時記錄介面，離線才能顯示上次 Wi-Fi／有線；`DeviceHistory.Version=3` 之前的資料會作廢（舊版把租約當上線，介面記錯）。
- **強制重連 = hostapd deauth，只對 Wi-Fi**：``OpenWrtProvider.ReconnectAsync`` 先查 ``iwinfo assoclist`` 確認 MAC 在線（**hostapd 對未知 MAC 也回成功**，不先查就無法分辨），再對 ``phy0-ap0``／``phy1-ap0`` 送 ``del_client``（``deauth=true``、``reason=5``、``ban_time=0``）。有線裝置沒有對等機制，UI 只在 ``Online && Wireless`` 時顯示按鈕。踢完後裝置可能改連另一個頻段並換一個隨機 MAC（Android 是每個 SSID 一組 MAC），所以**重連不等於會重新要 IP**（租約有效時常直接沿用）。
- **SSID／頻段／Wi-Fi 世代**：BuildClientsAsync 在跑 iwinfo assoclist 時，用「回報這台 MAC 的介面」決定 SSID 與 2.4G／5G（BuildRadios 的介面→SSID 對應）；世代由 iw station dump 的 tx/rx bitrate 字串判讀（EHT=7、HE=6、VHT=5、MCS=4）。這些只存在 RouterClient.Ssid／Band／WifiGen，離線時不顯示（也不放進歷史）。
- **不同 MAC 就是不同台，不要按名稱合併**：名稱會重複（兩支都叫 iPhone），任何「同名就收合離線列」的規則都會把另一台真的離線的裝置藏掉。`DeviceHistory` 仍會記 `LastName`，用來替離線列補上名稱（方便辨識），但**不隱藏任何列**。手機換隨機 MAC 時會多一列舊的（顯示上次上線時間與 MAC），隨租約過期自然消失。
- **裝置類型／OS 的可靠來源是 DHCP vendor class**：dnsmasq 的 `dhcpscript` 指向 `/usr/libexec/likej-dhcp-hint`（`uci set dhcp.@dnsmasq[0].dhcpscript=...`），它把 `MAC\tIP\thostname\tvendor\toption55` 附加到 `/var/run/dnsmasq/likej-dhcp-hints.tsv`。**這個腳本在 ujail 內執行**：只有 `/var/run/dnsmasq` 可寫、PATH 不完整、sed/tr/date 等外部指令不存在，只能用 shell 內建；輸出改到別的目錄（例如 `/tmp`）主機端會看不到。App 端用 `file exec /bin/cat` 讀（ACL 需 `"/bin/cat /var/run/dnsmasq/likej-dhcp-hints.tsv":["exec"]`），`DeviceHints.Classify` 收到 vendor 後才標 Sure。
- **裝置類型／OS 不要相信名稱**：`DeviceHints.Classify` 的名稱關鍵字（`pixel`、`android`、`desktop-`…）與 TTL 一律用 `U()`／`Sure=false`，畫面只顯示有行為證據的結果（mDNS/SSDP 服務、開放埠）。不要把名稱推測改回 `Sure=true`：名稱可隨意改，誤標比空白更糟；快取版本也要跟著遞增，否則舊推測會留著。
- **有線裝置的「目前流量」是估算**：`iw` 只涵蓋 Wi-Fi 站位，有線裝置由 `RouterViewModel.UpdateWiredRatesAsync` 對兩次完整讀取的 nlbwmon 累計量相減（查詢節流 2.5 秒、差分門檻 2.5 秒；nlbwmon 約 5 秒刷新，實際約 5～6 秒更新），所以是區間平均、不是即時值；停止流量後沿用最後速率，連續 90 秒沒有新增才顯示閒置。不要為了讓它更即時把 `commit_interval` 調短（會增加 CPU 與 commit 頻率）。
- 方向：station 的 `tx bytes` = 用戶端下載、`rx bytes` = 用戶端上傳（已用實際流量比對）。
- **Wi-Fi／LAN 設定**由 App 直接寫 uci（`wireless`、`network.lan`＋`dhcp.lan`）。改 LAN IP 一定會斷線，視窗已有警告。
- **限時暫停上網** → `firewall` 的 `likej_pause_<mac hex>` 規則，用 fw4 的 `start_time`/`stop_time`/`weekdays`（`meta hour`／`meta day`，可跨午夜）。**時間是路由器本地時間，2026-12-06 起已設為 `CST-8` / `Asia/Taipei`**，所以程式直接用 `DateTime.Now` 即可，不需要換算 UTC。
  - **暫停規則不是封鎖名單**：`BlockSections` 只認 `dest=wan`、`src` 非空、`src_mac` 非空且 `.name` 不以 `likej_pause_` 開頭的 REJECT 規則（`src_mac` 空白的規則由 `DangerousFilterWarning` 單獨警告，不能當成正常的封鎖規則）。`src` 非空是必要的：沒有 src 的規則會被 fw4 放進 `output_wan`（路由器自己發出的流量），LAN→WAN 轉發不經過，算成封鎖會讓畫面顯示「已封鎖」卻完全沒擋。兩者都是「src_mac + REJECT」，混在一起的話暫停中的裝置會顯示成已封鎖，而使用者按「解除封鎖」會把暫停規則整條刪掉、留下孤兒 cron。改動這裡務必維持這個區分。
- **一次性暫停**（「暫停 10 分鐘」那種快速鈕）→ 同上規則，但 `weekdays` 只含跨越的當天日期；另外在 `/etc/crontabs/root` 寫一行 `m H d M * uci delete firewall.<section>; ...` 並加註解標記 `# likej-pause-end <section>`，時間到自動刪除規則。取消暫停時會一併移除這行 cron。
- **限速／優先權** → uci `likej_qos`（`/etc/config/likej_qos`）＋ `/etc/likej-qos.sh`（v6：上傳用 nftables prerouting 依來源 IP 設 mark，`pppoe-wan` 用 tc `fw` 分類；下載把 HTB 掛在 `br-lan` egress、依 DNAT 後目的 IP 分類；不再使用 IFB，`clear` 只保留清除舊 v5 `ifb0` qdisc）。腳本內建健康檢查，失敗會自動拆除 qdisc 回滾。需要 `tc-full`／`kmod-sched-core`（HTB、cls_fw）與 nftables（fw4 內建；重刷後要重裝）。
  - 腳本有 `VERSION`（目前 **6**）。程式用 `status` 第一行的 `version=…` 比對，不一致就自動重寫——**不要改成用 `version` 子指令**：rpcd ACL 是「指令＋參數」的完整字串白名單（只放行 `apply`／`clear`／`status`／`pairs`），多一個子指令會被擋成 code 6。
  - 健康檢查只確認 qdisc 真的掛上、WAN 介面還在且有 IPv4，**不要 ping 8.8.8.8**：外網中斷（ISP 問題）不該把原本可用的限速拆掉。
- **WPS 按鈕配對**：`wpad-mbedtls`＋`hostapd-utils`，UCI `wireless.default_radio0/1.wps_pushbutton='1'`（改完要 `wifi down/up`，不是只有 `wifi reload`）。openwrt provider 的 `OpenWrtWps` 透過 ubus `file.exec` 呼叫 `/usr/sbin/hostapd_cli -i phy0-ap0|phy1-ap0 wps_pbc／wps_get_status／wps_cancel`；ACL 必須有這六個完整指令字串。關閉進度視窗會送 `wps_cancel`。
- 兩個自訂 ACL：`/usr/share/rpcd/acl.d/likej-hub.json`（iw station dump＋`/bin/cat /proc/net/arp`＋執行 `/etc/likej-qos.sh`＋WPS hostapd_cli＋寫入腳本；現況匯出在 `config\acl-likej-hub.json`）與 `likej-uci.json`（uci `likej_qos` 讀寫）。**都用 UTF-8 無 BOM**，改完 `/etc/init.d/rpcd restart`。
- **寫入安全**：
  - 任何 `src_mac` 都必須是完整合法 MAC（空白會變成「全部 REJECT」＝全 LAN 斷網）。實際機制（2026-12-06 用 `fw4 print` 驗證）：空白的 `src_mac` 不是「條件不成立」，fw4 會把 MAC 條件整段省略，只產生 `meta l4proto tcp/udp jump reject_to_wan`；ICMP 不受影響，所以症狀是「路由器 ping 得到外網、所有裝置 DNS／網頁全死」。`LoadInfoAsync` 會用 `DangerousFilterWarning` 掃出這種規則並在「過濾」頁顯示警告，不要拿掉這個檢查。寫入時固定帶 `src='lan'` ＋ `dest='wan'`：少了 src 規則會被 fw4 丟到 `output_wan`，封鎖形同無效（2026-12-06 實測 counter 恆 0）。驗證在**第一次 uci 寫入之前**就要做完：uci 是 staging 機制，中途 return 之後任何一次 `uci commit firewall`（暫停、埠轉發）都會把半套變更一起 commit 進去。
  - dhcp host 的 `name` 必須是 ASCII 主機名（含空白／中文會讓 dnsmasq 起不來、全網沒 DHCP）。
  - `ApplyLanSettingsAsync` 會先驗 `leasetime`（只接受 `12h`/`30m`/`3600` 這種寫法）、遮罩必須連續且 prefix 8–30、start 1–4096，並用網段/廣播位址算出可用範圍確認發放池在內；寫完一定呼叫 `DnsmasqAliveAsync`（fail-closed），起不來就 `RestoreLanAsync` 還原並回報失敗，不會再出現「回報成功但全網沒 DHCP」。改 LAN IP 時連線會斷，函式會提早回報並要求同步改程式位址。
  - **crontab 讀寫**：呼叫端是整份覆寫 `/etc/crontabs/root`。`ReadCrontabAsync` 先用 `file.stat` 分辨「不存在」與「讀取失敗」——只有 stat 回 4（NOT_FOUND）才當成空字串，其他錯誤一律丟例外讓呼叫端中止，否則會把使用者的其他 cron 清光。改這段時不要退回「catch 後回空字串」。
  - 解除封鎖時只踢 `hostapd del_client` **新封鎖**的裝置（原本就封鎖的不重踢，避免白斷線）；解除的本來就不必踢。
- **遠端喚醒（Wake-on-LAN）** 在 `src\Likej.Hub.Core\Net\WakeOnLan.cs`，只從這台電腦往區網廣播（連 `255.255.255.255`、`x.x.x.255` 與裝置上次 IP 的 UDP 9/7），**完全不經路由器、不改任何設定**。UI 只對有線裝置顯示（Wi-Fi 收不到廣播）。不需要任何路由器端設定或 ACL。
- **系統狀態卡**（總覽頁）：`OpenWrtProvider.LoadStatusAsync` 讀 ubus `system board`（版本）與 `system info`（`uptime`、`load`×65536、`memory`、`root` 的 KB 單位→bytes），組成 `RouterStatus`。`IRouterProvider.LoadStatusAsync` 是 default 方法回 `null`，所以 D-Link 不受影響、卡片自動隱藏。

## 規則

1. **不要**在未確認的情況下改 LAN IP。若改 `network.lan.ipaddr`，一定要同時設 `network.lan.netmask`（曾因只設 ipaddr 變成 `/32` 導致 DHCP 全掛）。
2. 任何會斷線的操作（改 LAN、重啟網路、換 Wi-Fi 密碼）先告知使用者，並在操作後確認如何復原。
3. 變更憑證或網路設定後，**同步更新 `README.md`**。
4. 不要把 `backup\` 的內容上傳或貼到公開地方（含 NVRAM 金鑰、SN）。
5. root 密碼 2026-12-06 起為獨立 16 碼（與 Wi-Fi 不同）；改它時務必同步更新 likej.hub `settings.json` 與 askpass。Wi-Fi 密碼 `<REDACTED>` 是使用者指定，不要自行改。
6. 這個目錄已納入 git；備份、韌體映像、`full_info.txt`、`config\wan.txt`、`config\state.txt` 與憑證僅留本機（見根目錄 `.gitignore`）。改檔案前仍先確認沒有別人在用。

## 目前待辦

1. （選用）要把 per-device 流量跨重開機保留，才需要改 `nlbwmon` 的 `database_directory` 到 overlay；預設不做，避免寫 NAND。
2. （選用）網站過濾需要額外套件，目前 provider 明確回報不支援。
3. 若「目前流量」全空，查 `/usr/share/rpcd/acl.d/likej-hub.json` 是否存在、`rc list` 的 rpcd 是否 running。
3b. 若「遠端喚醒」按了沒反應：這是區網廣播，**跨網段／VPN 不會生效**；裝置端要開 BIOS／網卡的 Wake on LAN，而且只支援有線。Wi-Fi 裝置不會顯示這張卡。
4. 若「累計流量」卡住不更新，先查 `/etc/init.d/nlbwmon status`。
5. 若「網路品質」套用失敗：確認 `tc-full`、`kmod-sched-core`（HTB、cls_fw）與 nftables 可用，且 `/etc/likej-qos.sh` 存在、ACL 有授權執行。
6. 若 Wi-Fi／LAN 設定讀不到：查對應 uci config 的 ACL；`network.lan.ipaddr` 是 **`IP/prefix` 字串**，不是舊式的 ipaddr＋netmask。
7. 改路由器時區會影響已建立的限時暫停排程（fw4 用本地時間），要重新換算。
8. **路由器被重置／重刷後**要重建：Wi-Fi（`chen-2f`／`chen-2f-5g`、psk2+ccmp、`<REDACTED>`、ch1 HE20／ch36 HE80、TW）、兩個 ACL（`likej-hub.json`、`likej-uci.json`，改完 `rpcd restart`）、`nlbwmon`＋`luci-app-nlbwmon`、`tc-full`＋`kmod-sched-core`（HTB、cls_fw，不再需要 IFB）、相機封鎖（App「過濾」頁重新勾選）、WAN DNS `8.8.8.8`/`8.8.4.4`、時區 `CST-8`/`Asia/Taipei`、root 密碼（同步 `settings.json` 與 askpass）。完整清單見 README「待完成事項 9」。

## 快速檢查

不用 SSH 的即時值（推薦）：

```
cd C:\Users\likejesus\AppData\Local\Temp\opencode\provtest
dotnet run -c Debug --project provtest.csproj
```

SSH（非互動請依 README 的 SSH_ASKPASS 方式）：

```
ssh root@192.168.1.1 "ifstatus wan; uci show firewall; ls /etc/crontabs"
```