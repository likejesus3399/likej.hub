> 敬畏耶和華是智慧的開端，認識至聖者便是聰明。
>
> The fear of the LORD is the beginning of wisdom, and knowledge of the Holy One is understanding.
>
> — 箴言 9:10 / Proverbs 9:10

# likej.hub

Windows 控制中心：整合路由器管理（D-Link DIR-822、OpenWrt）、網路裝置監控與 Hikvision 攝影機檢視。

## 目錄

- `src/Likej.Hub`：WPF 主程式（自訂視窗框、深色主題、總覽／裝置／WAN／LAN／Wi-Fi／過濾／埠轉發／排程／網路紀錄，另有 LAN／無線／QoS 設定視窗與攝影機模組）
- `src/Likej.Hub.Core`：路由器 HNAP／ubus、裝置辨識、上下線紀錄等核心邏輯
- `src/Likej.Hub.Core/Routers`：路由器提供者介面（`IRouterProvider`），換分享器時只要新增一個實作
- `src/Likej.Hub.Core/Resources`：內嵌的 OpenWrt QoS 腳本（需要時安裝到路由器 `/etc`）
- `src/Likej.Hub.slnx`：方案檔
- `tests/RouterProbe`：不經 UI、直接讀取 D-Link 路由器的測試工具
- `tools/IconGen`：產生程式圖示（深色圓角底＋青色十字），輸出到 `src/Likej.Hub/Assets`
- `native/HCNetSDK`：海康威視原生 SDK（焦距／光圈等 ISAPI 做不到的控制）
- `bin`：`publish.cmd` 的輸出（單一執行檔，不進版控）
- `start.bat`：從專案目錄啟動 `bin\Likej.Hub.exe`（含環境檢查）
- `publish.ps1` / `publish.cmd`：關閉執行中的程式後重新發佈到 `bin`

## 建置

需求：Windows 10／11、.NET 10 SDK；攝影機即時影像另外需要 `ffmpeg`（放在 `PATH`）。

```powershell
dotnet build src\Likej.Hub.slnx -v minimal
```

## 測試路由器（D-Link HNAP）

以下工具直接走 D-Link HNAP，只適用 DIR-822；OpenWrt 沒有對應的 CLI。

```powershell
dotnet run --project tests\RouterProbe\RouterProbe.csproj -- http://192.168.1.1 Admin <密碼>
```

直接呼叫單一 HNAP 動作（診斷用）：

```powershell
dotnet run --project tests\RouterProbe\RouterProbe.csproj --no-build -- --action GetWanSettings
```

埠轉發的讀寫也可以不經 UI 測試：

```powershell
dotnet run --project tests\RouterProbe\RouterProbe.csproj --no-build -- --ports
dotnet run --project tests\RouterProbe\RouterProbe.csproj --no-build -- --addport TCP 34567 34567 192.168.1.180 TEST
dotnet run --project tests\RouterProbe\RouterProbe.csproj --no-build -- --delport TCP 34567
```

固定 IP（DHCP 保留）也可以用同樣方式測試：

```powershell
dotnet run --project tests\RouterProbe\RouterProbe.csproj --no-build -- --reservations
dotnet run --project tests\RouterProbe\RouterProbe.csproj --no-build -- --reserve aa:bb:cc:dd:ee:ff 192.168.1.180 My-PC
dotnet run --project tests\RouterProbe\RouterProbe.csproj --no-build -- --release aa:bb:cc:dd:ee:ff
```

網站過濾與定時重啟也可以直接測：

```powershell
dotnet run --project tests\RouterProbe\RouterProbe.csproj --no-build -- --webfilter
dotnet run --project tests\RouterProbe\RouterProbe.csproj --no-build -- --blockurl example.com
dotnet run --project tests\RouterProbe\RouterProbe.csproj --no-build -- --unblockurl example.com
dotnet run --project tests\RouterProbe\RouterProbe.csproj --no-build -- --reboot-schedule
dotnet run --project tests\RouterProbe\RouterProbe.csproj --no-build -- --set-reboot 0 4 0
dotnet run --project tests\RouterProbe\RouterProbe.csproj --no-build -- --clear-reboot
```

## 支援的路由器

| 類型 | 介面 | 實測 | 備註 |
| --- | --- | --- | --- |
| D-Link DIR-822 C1 | HNAP（HMAC-MD5） | 是 | 部分寫入功能受韌體限制，例如埠轉發與 DHCP 保留各 24 筆 |
| OpenWrt | ubus／uci | 小米 AX3000T + OpenWrt 25.x | Wi-Fi／LAN／QoS 可直接寫入；個別裝置流量只涵蓋 Wi-Fi |

設定視窗的「路由器類型」選單可以切換；新增機型只要實作 `IRouterProvider` 並在
`RouterProviders.Registry` 註冊。

## 運作方式

- 透過路由器本機介面登入（D-Link 走 HNAP 的 HMAC-MD5 challenge、OpenWrt 走 ubus），不經過雲端。
- 線上判斷：以 ICMP ping 與本機自身為準；Wi-Fi 關聯僅用來標示無線與訊號，不再單憑路由器殘留的關聯清單判定在線（D-Link 的 Wi-Fi 清單可能晚於實際斷線才更新）。連同 DHCP 租約的位址每次取樣都會重新探測，裝置重新連上後下一輪就會恢復上線。OpenWrt 除了 Wi-Fi 關聯清單，會由本機實際以 ARP／ICMP 探測其他候選位址，不單憑路由器的 ARP 快取（STALE 項目仍可能是已拔除的裝置），所以拔除或關機的裝置下一輪就會離線。
- 裝置 IP：先看這台電腦的 ARP 表，查不到時用路由器的 DHCP 用戶端租約補齊；離線裝置沒有租約時
  仍可能顯示「IP ?」。路由器有時不提供 Wi-Fi 用戶端的 IP，這時就只能靠 ARP 或 DHCP 事件。
- 裝置類型：只採用裝置自己回報的資訊（PTR 主機名、SSDP／mDNS 服務、ping TTL、常見服務埠），
  不使用路由器上可被手動修改的名稱。手機多數在待機時不會回應，因此可能顯示不出類型；
  使用隨機 MAC（例如 2A、F2 開頭）的裝置也無法從 MAC 判斷品牌。
- 隨機 MAC 標籤：裝置卡片上的「隨機 MAC」代表位址第一個位元組設定了本機管理位元，
  也就是手機、平板、手錶常見的私人 Wi-Fi 位址；這類位址無法用來判斷品牌或機型。
  有線電腦與較舊的裝置通常還是使用真實的 IEEE 位址，不會出現這個標籤。
- 裝置分組與刪除：裝置分頁會把顯示名稱相同（忽略大小寫與前後空白）的裝置用「同名群組」外框框在一起，一台時照常單獨顯示。離線裝置右側有「刪除離線裝置」，確認後只從本機清單隱藏該 MAC，並清除本機上下線歷史與辨識快取；不改動路由器設定，之後重新上線會自動解除隱藏並再次出現。
- 上下線紀錄：每次更新（30 秒）取樣，保留最近 60 筆轉換；程式關閉期間的變化會在下次開啟時記錄。裝置詳細視窗的紀錄清單固定高度，超過時可獨立捲動。
- PPPoE 重新撥號：WAN 分頁可只重連 WAN（需確認，中斷約 30～60 秒）。D-Link 呼叫韌體的
  `RenewWanConnection`（`PPPoEDisconnect` → `PPPoEConnect`），OpenWrt 則是透過 ubus 重新啟動
  network 服務；不改寫帳密或任何設定，回來後自動重讀並比對外部 IP。
- 重新啟動路由器：WAN 分頁提供重開機（需確認，中斷約 1～2 分鐘），回來後自動重讀並比對外部 IP；
  不改寫任何 WAN／Wi-Fi／防火牆設定。
- 強制重連（OpenWrt Wi-Fi）：裝置詳細視窗可對單一台正在連線的 Wi-Fi 裝置送出 deauth，
  讓它自行重新連線；只影響這一台、不會封鎖，有線裝置不支援。D-Link 韌體沒有單一用戶端的
  deauth 控制介面，所以不顯示這張卡片（需要時只能由韌體頁面重啟整個 Wi-Fi）。
- 流量：D-Link 讀 `GetInterfaceStatistics` 的 WAN／LAN／WLAN2.4G／WLAN5G 累計位元組，
  OpenWrt 讀 ubus 介面統計（主機累計量用 `nlbwmon`）；以兩次取樣的差值算出目前速率
  （單位一律 `/s`；第一次取樣或路由器重開後顯示 `--`）。
- 速率更新：總覽／WAN／LAN 三個分頁每 3 秒向路由器取一次計數器；切到其他分頁、
  視窗最小化或正在重新啟動路由器時，計時器會停掉，完全不發請求。完整資料（裝置清單、
  訊號、上下線紀錄）仍是每 30 秒一次。
- 個別裝置流量：D-Link 韌體沒有提供，只看得到連線速率（LinkSpeed）與訊號強度；
  OpenWrt 的 Wi-Fi 用戶端可讀 `iw station dump` 的即時流量（隨 3 秒輪詢更新）；有線裝置用
  `nlbwmon` 兩次累計值相減估算（nlbwmon 約 5 秒刷新，實際約 5～6 秒更新；停止流量後
  沿用最後速率，連續 90 秒沒有新增流量才顯示「閒置」）。
- 線路監控：WAN 分頁預設每 20 秒 ping 閘道與外網（8.8.8.8／1.1.1.1），設定可調 5～300 秒。
  連續兩次沒回應（或閘道同時不通）才判定斷線，恢復後把這次中斷寫進 `outages.json`；
  短於 10 秒的抖動不記錄。切換分頁、縮到系統匣都會繼續監控；重新啟動路由器時會暫停，
  避免把重開機誤記成斷線。
- 通知：新裝置連上網路、裝置離線、外網中斷／恢復會跳 Windows 通知。裝置分頁右上角有
  「新裝置通知」與「離線通知」兩個開關，設定視窗也能分別關閉；外網中斷／恢復是另一個開關。
  同一次斷線只通知一次，恢復時再通知一次。
- 背景執行：關閉視窗或按最小化預設縮到系統匣繼續監控（不會結束程式）；
  系統匣圖示右鍵可「開啟控制中心／立即更新／結束」。
- 暫停上網／恢復：在裝置分頁點選裝置，視窗裡可暫停它的上網。D-Link 改寫 MAC 過濾清單
  （封鎖模式）、OpenWrt 寫入自己的 `likej_blocklist` firewall 規則，套用與復原都只要 1～2 秒，
  裝置仍連著 Wi-Fi 但連不到外網。D-Link 寫入前會把原設定備份到 `macfilter_backup.json`，
  寫完立即重讀驗證，不一致就自動還原；路由器若切到「僅允許清單」模式會拒絕寫入，
  正在執行本程式的電腦也不會被封鎖。
- 限時暫停上網：裝置詳細視窗可快速暫停 10／30／60／120 分鐘，或設定每日／平日／週末／單一星期的開始與結束時間（支援跨午夜），也能取消。D-Link DIR-822 走 LikeJ 韌體 `/likej/api.php` 的 `block`／`schedule`：快速暫停用 `LIKEJ_BLOCK` iptables 規則只封鎖轉發（LAN 與管理頁仍可用，最長 7 天，時間到自動解除）；每週排程存在路由器上，依路由器本地時間套用。OpenWrt 則寫入 uci `firewall` 規則加上 cron 自動清除。
- 埠轉發：分頁讀寫路由器的轉發清單，每筆是「外部埠 → 內網 IP:內部埠」。D-Link 走
  `Get/SetPortForwardingSettings`（與 Likej 韌體網頁同一份清單，整份讀出、修改、寫回，最多
  24 筆；韌體把同協定的多個埠放在同一欄，讀取時會展開成一行一個埠），OpenWrt 則寫 uci
  firewall 的 redirect。兩邊寫前都備份、寫完重讀比對，不一致就還原（D-Link 備份到
  `portforward_backup.json`）。
- 固定 IP：裝置詳細資料裡可以把裝置固定到指定 IP。D-Link 沒有專門的保留動作，實際是寫入
  `GetClientInfo`／`SetClientInfo` 的 `ReserveIP`，只會動到那一筆（最多 24 筆）；
  OpenWrt 寫 uci `dhcp` 的 host 節區。D-Link 寫前備份到 `dhcp_backup.json`；兩邊寫完都
  重讀驗證，不一致就還原。成功後只重啟 DHCP／dnsmasq，不會斷線。
- 裝置名稱：裝置詳細資料裡可以直接設定路由器上的名稱（D-Link 用 `SetClientInfo` 的
  `NickName`、OpenWrt 用 uci `dhcp` host 的 `name`），裝置清單、Wi-Fi 清單與網路紀錄都會
  改用這個名字；留空可清除自訂名稱。D-Link 寫前備份到 `dhcp_backup.json`；寫完重讀驗證，
  名稱沒被接受就還原。
- 無線網路設定（OpenWrt）：分頁上的「無線設定」可改 2.4G／5G 的 SSID、密碼、頻道、頻寬與
  發射功率，寫入 uci `wireless` 後 reload；套用時無線裝置會短暫斷線重連。D-Link 韌體沒有
  可寫的介面，這個按鈕不會出現。
- Wi-Fi 掃碼連線：Wi-Fi 分頁左側「Wi-Fi 掃碼連線」卡片會為 2.4G／5G 各產生一張 `WIFI:` 格式 QR Code，
  手機相機或 Google Lens 掃描即可直接連線、不必手動輸入密碼；密碼更新後隨 30 秒刷新自動重畫。
  Wi-Fi 分頁左側欄位可獨立捲動，QR Code 以向量模組整數倍放大繪製（296 DIP），較矮的視窗也能完整顯示並清楚掃描。
  QR Code 只在程式記憶體中產生，不落地成檔案也不寫入紀錄；D-Link 密碼由 HNAP 加密欄位解密後唯讀使用，
  OpenWrt 則讀取 uci `wireless` 的 key，停用或未設密碼的頻段會顯示提示而不產生無效 QR Code。
- WPS 快速配對（D-Link DIR-822、OpenWrt AX3000T）：Wi-Fi 分頁的「WPS 快速配對」卡片可啟動按鈕配對（PBC）；確認警告後開啟進度視窗，顯示約 2 分鐘倒數與 2.4G／5G 狀態。DIR-822 以 HNAP `SetTriggerWPS`／`GetWPSStatus` 操作；OpenWrt 以 ubus 執行 `hostapd_cli` 的 `wps_pbc`／`wps_get_status`／`wps_cancel`（需要 `wpad-mbedtls`、`hostapd-utils` 與 UCI `wps_pushbutton`）。配對成功或逾時後會更新結果，WPS 只在配對期間開放，主 Wi-Fi 密碼不變；關閉進度視窗會停止輪詢，OpenWrt 會同時取消配對。
- LAN 設定（OpenWrt）：可改路由器 IP、子網路遮罩與 DHCP 發放範圍／租約，寫入 uci
  `network`／`dhcp`；改 IP 後程式會自動改用新位址重連。
- 網路品質 QoS（D-Link DIR-822，v13）：可啟用整體流量整形、設定全域上／下載頻寬上限、Wi-Fi／有線
  預設優先權（0 最高～3 最低），並為個別裝置設定下載／上傳限速與優先權。設定存在路由器
  XMLDB `/device/likej_qos`，由 `/likej/qosd.sh` 常駐重新套用、`qosapply.sh` 以
  iptables mangle CLASSIFY + tc HTB（LAN 各埠下載、WAN 上傳）實作；停用時清除規則。
- 網路品質 QoS（OpenWrt）：可設定線路總上／下載頻寬與 Wi-Fi／有線優先權，個別裝置也能
  設定限速與優先權；這些設定要先把全域流量整形開啟並填好線路總頻寬才會生效，未開啟時
  個別限速會直接提示而不會假成功。設定存在 uci `likej_qos`，實際整形由程式自動安裝的
  `/etc/likej-qos.sh` 負責；介面單位為 Mbps（1 MB/s ≈ 8 Mbps、1 Mbps ≈ 125 KB/s），可填小數、最低 0.1 Mbps；需要 `tc-full`、`kmod-sched-core`（HTB、cls_fw）與 nftables（fw4 內建），ACL 也要允許寫入 `/etc`。
  v6 修正 NAT 造成個別限速／優先權分類不到：上傳在 prerouting（NAT 前）以 nftables 依來源 IP 設 mark，`pppoe-wan` 再用 tc `fw` filter 分類；下載的 HTB 掛在 LAN 橋接介面（`br-lan`）egress，依 DNAT 後的目的 IP 分類，因此 Wi-Fi、有線與橋接 AP 後方的用戶端都適用。
- 上次資訊：裝置離線後仍會顯示上次的 IP、上次上線與上次離線時間。最後 IP 會寫進
  `device_history.json`，所以路由器把離線裝置的租約清掉之後，還是看得出它原本用哪個位址。
- 多台路由器：左側「路由器」清單可以切換、新增與移除。每台都有自己的連線設定、輪詢、
  裝置清單、上下線紀錄、斷線紀錄與備份檔，彼此不會互相覆蓋；裝置辨識（MAC／類型）共用。
  第一台沿用原本根目錄的資料檔，其他路由器放在 `routers\<id>` 子資料夾。
- syslog 來源：所有路由器共用同一個 UDP 514 接收器，程式依來源 IP 把事件分給對應的路由器。
  網址是 IP 時會自動使用該位址；若網址是主機名或經過 NAT，請在設定裡填「Syslog 來源 IP」。
  兩台共用同一個來源 IP 時無法區分，請讓每台使用不同的來源位址（或不同連接埠再轉送）。
- syslog 導向：設定視窗下半部可以直接改路由器把 syslog 送到哪個 IPv4（兩端固定 UDP 514），
  可一鍵帶入本機位址。寫前備份到 `syslog_backup.json`，寫完重讀驗證，路由器沒接受就還原。
- 路由器類型：設定視窗的「路由器類型」是選單，目前支援 D-Link DIR-822 與 OpenWrt；之後新增
  支援的機型會直接出現在同一個選單，不需要改介面。
- 網站過濾（D-Link，已從介面移除）：韌體只比對 HTTP（port 80）的 Host 標頭，HTTPS 完全繞過，
  擋不住大部分實際瀏覽，因此不放在介面上。核心仍保留 `SetWebFilterSettings` 的讀寫與備份
  （`webfilter_backup.json`），只當診斷工具用。
- 網路紀錄：程式內建 syslog 接收器（UDP 514，不需系統管理員權限），路由器把系統事件與被防火牆攔截的
  封包送來這台電腦。訊息本身沒有時間戳，時間以收到當下為準。畫面看得到最近事件、每台裝置的攔截／
  連線／配發次數與最後活動時間，以及被擋下的目的地排行；可依「攔截／連線／配發」篩選。
  每台裝置會顯示「最近連線／最近斷線／最近配發」與目前狀態（已連線／已離線及持續時間），
  這些是用 Wi-Fi 關聯與 DHCP 事件推算的，再和路由器回報的裝置清單互相補充：路由器說在線就顯示
  「已連線（路由器回報）」，說不在線就顯示離線。同一台裝置的 IP 與 MAC 會自動合併成一筆。
  裝置分頁的詳細視窗也會多一行「路由器回報的連線事件」，看得到同樣的資訊。
  網路紀錄的每台裝置右側有開啟按鈕，會另開「裝置紀錄」視窗，把 syslog 的 Wi-Fi 關聯／斷線事件
  與路由器取樣到的上線／離線紀錄合併成時間軸，並列出攔截、連線、配發次數與最近活動。
- 網路紀錄的效能：接收在背景執行緒，畫面每 0.7 秒批次更新；記憶體只保留最近 600 筆事件，
  統計是逐筆累加（不掃檔案），裝置的目的地清單也有上限，量大時不會拖慢介面。
  事件清單只插入新資料、不整批重畫，分頁沒打開或視窗縮到匣裡時也不重畫。
  實測解析＋寫檔每秒可處理 5 萬筆以上，遠高於路由器的實際量。
- 網路紀錄的檔案：`netlog\netlog-<時間>.jsonl`（一行一筆 JSON；其他路由器在 `routers\<id>\netlog`），單檔滿 8 MB 自動換檔，
  畫面顯示的是目前檔案大小。紀錄是唯讀資料，程式不會改寫路由器設定。沒有事件時不會建立空檔。
- 網路紀錄的保存：累計統計存在 `netlog\netlog-state.json`，每 30 秒與程式關閉時儲存；重開後自動
  載回累計事件數、紀錄起點、各裝置統計與目的地排行，並接續寫入同一個紀錄檔。統計檔遺失時會從
  最新的紀錄檔重建。畫面上的「本次接收」是這次啟動收到的封包數，「累計事件」則包含先前的紀錄。
- 網路紀錄的開關：分頁右上角「自動記錄」可以隨時開啟／關閉接收（設定視窗也有同一個選項，預設開啟）。
  關閉後立刻停止監聽 UDP 514，已記錄的事件與統計仍留在畫面上；再開啟時繼續接收並另開新檔。
- 定時重啟：排程分頁可設定每天固定時間重新啟動。設定寫進路由器（D-Link 的
  `SetScheduleReboot`、OpenWrt 的 `crontab`），存在路由器上，程式關掉也會執行；D-Link 寫前
  備份到 `reboot_backup.json`，寫完重讀驗證，不一致就還原。中斷約 1～2 分鐘，實測外部 IP 不會改變。
- 設定與資料：`%LOCALAPPDATA%\Likej\Hub`（settings.json、app.json、device_hints.json、
  device_history.json、outages.json、macfilter_backup.json、portforward_backup.json、
  dhcp_backup.json、webfilter_backup.json、reboot_backup.json、errors.log、netlog\*.jsonl、
  netlog\netlog-state.json）。
- 攝影機：側邊「攝影機」模組，可加入多台攝影機（名稱、位址、帳號、密碼各自儲存），
  用下拉選單切換；開啟時才用 ffmpeg 拉該台 RTSP 主碼流（H.264 → MJPEG、縮成寬 1024、
  維持原始影格率），
  切走、縮到系統匣或關閉視窗就停止，不會一直在背景吃頻寬。
  右側控制面板分為「控制／預置點／影像／連線」：八方向雲台按住移動、變焦、焦距、光圈、
  移動速度、150 格預置點（呼叫／記錄／本機改名／本機停用／刪除）、亮度／對比／飽和。
  焦距與光圈走 HCNetSDK（ISAPI 在這台回 403），其餘走 ISAPI；HCNetSDK 原生檔在 `native\HCNetSDK`。
  「獨立視窗」可開一個可縮放的小窗，內建「最上層」開關，主視窗關到系統匣時小窗仍可繼續看。
  所有帳密只存在本機 `app.json`，不經過原廠雲端。靜態快照（ISAPI HTTP Digest）只用來墊檔與診斷。
  目前實測機種為 DS-2DC2402IW-D3/W。

## 已知限制

- 外部 IP 無法由程式更換：D-Link 韌體的 `RenewWanConnection` 只接受特定 `Action`
  （`PPPoEDisconnect`／`PPPoEConnect` 等），實測重新啟動造成 70 秒以上斷線，ISP 仍配回同一組
  IP。要換 IP 得由 ISP 重新配發（改 WAN MAC、等租約到期），本程式不做這類寫入。
- OpenWrt 的個別裝置流量只涵蓋 Wi-Fi；有線用戶端沒有 per-device 統計。QoS 需要在路由器
  安裝 `tc-full`／`kmod-sched-core`／`kmod-ifb`，ACL 也要允許寫入 `/etc`。
- 裝置類型無法做到 100%：Android／iOS 待機時多半不回應探索，除非在區網有可控的裝置端代理。
- MAC 過濾只看 MAC：裝置換 MAC（或開啟「隨機 MAC」連線）就能繞過封鎖，這是協定本身的限制。
- 網路紀錄只看得到路由器主動送出的 syslog：被防火牆／MAC 過濾擋下的封包，以及 DHCP、Wi-Fi 關聯、
  PPPoE 等事件。正常允許的連線（去過哪些網站）不會出現在紀錄裡。路由器的 syslog 要指向這台電腦
  （UDP 514），而且程式必須在執行中；程式關閉期間的事件不會補送。
- 埠轉發每筆只對應一個埠（不做埠段），協定是 TCP／UDP／兩者；D-Link 韌體的轉發頁沒有
  獨立內部埠欄位，外部埠必須與內部埠相同，最多 24 筆；轉發出去等於對外開放，請只開真正
  需要的埠並確認裝置本身的密碼強度。

## 支援其他路由器

UI 只跟 `IRouterProvider` 講話，不認得特定型號：

```csharp
public interface IRouterProvider
{
    string Id { get; }
    string DisplayName { get; }
    RouterFeature Features { get; }   // Wan / Lan / Wifi / Clients / Traffic / ClientLinkStats / MacFilters / Restart / WanRedial / PortForwarding / DhcpReservation / WebFilter / ScheduledReboot …
    Task<RouterSnapshot> LoadAsync(RouterConfig config, CancellationToken ct = default);
    Task<IReadOnlyList<TrafficStat>> ReadTrafficAsync(RouterConfig config, CancellationToken ct = default);
    Task<string?> WriteBlocklistAsync(RouterConfig config, IReadOnlyList<string> macs, CancellationToken ct = default);
    Task RestartAsync(RouterConfig config, CancellationToken ct = default);
    Task<bool> WaitUntilOnlineAsync(RouterConfig config, TimeSpan timeout, Action<string>? report, CancellationToken ct = default);
    Task RedialWanAsync(RouterConfig config, Action<string>? report, CancellationToken ct = default);
    Task<bool> WaitUntilWanUpAsync(RouterConfig config, TimeSpan timeout, Action<string>? report, CancellationToken ct = default);
    Task<IReadOnlyList<PortRule>> LoadPortRulesAsync(RouterConfig config, CancellationToken ct = default);
    Task<string?> AddPortRuleAsync(RouterConfig config, string description, string protocol, int externalPort, int internalPort, string localIp, CancellationToken ct = default);
    Task<string?> DeletePortRuleAsync(RouterConfig config, PortRule rule, CancellationToken ct = default);
    Task<IReadOnlyList<DhcpClient>> LoadDhcpClientsAsync(RouterConfig config, CancellationToken ct = default);
    Task<string?> SetReservationAsync(RouterConfig config, string mac, string ip, string name, CancellationToken ct = default);
    Task<string?> ClearReservationAsync(RouterConfig config, string mac, string name, CancellationToken ct = default);
    Task<IReadOnlyList<string>> LoadWebFilterAsync(RouterConfig config, CancellationToken ct = default);
    Task<string?> ApplyWebFilterAsync(RouterConfig config, IReadOnlyList<string> urls, CancellationToken ct = default);
    Task<string?> DisableWebFilterAsync(RouterConfig config, CancellationToken ct = default);
    Task<RebootScheduleAdmin.State> LoadRebootScheduleAsync(RouterConfig config, CancellationToken ct = default);
    Task<string?> SetRebootScheduleAsync(RouterConfig config, int day, int hour, int minute, CancellationToken ct = default);
    Task<string?> ClearRebootScheduleAsync(RouterConfig config, CancellationToken ct = default);
}
```

新增機型＝在 `src/Likej.Hub.Core/Routers` 加一個實作，再到 `RouterProviders.Registry` 註冊；
`Features` 沒有的能力，介面會自動隱藏或不顯示（例如不支援重開機就不出現那張卡）。
設定檔的 `provider` 欄位記錄目前使用的實作，預設 `dlink-dir822`。

## 啟動

```bat
start.bat
```

會先確認 `bin\Likej.Hub.exe` 存在、.NET 10 桌面執行階段可用；若程式沒有起來，
會顯示 `%LOCALAPPDATA%\Likej\Hub\errors.log` 的最近紀錄並停住視窗，不會一閃就消失。

## 系統匣與開機啟動

- 關閉視窗、按最小化 → 縮到系統匣，監控與紀錄持續進行。要真正結束請用系統匣選單的「結束」。
- 設定視窗的「背景與通知」可以關掉「縮到系統匣」、個別關閉通知，或勾選「開機時自動啟動」；
  裝置的新裝置／離線通知也可以直接在裝置分頁右上角切換，改了立刻生效。
- 開機啟動會在 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 寫入
  `Likej.Hub` = `"<執行檔路徑>" --tray`；取消勾選就移除這個值，不動其他項目。
  用 `--tray` 啟動時程式直接進系統匣，不會彈出視窗。
- `app.json` 記錄這些偏好（`NotifyDeviceEvents`、`NotifyLinkEvents`、`CloseToTray`、
  `MinimizeToTray`、`StartWithWindows`、`LinkPingSeconds`）。

## 發佈

```powershell
.\publish.cmd -Run
```

發佈會先關閉執行中的 Likej.Hub，再輸出單一執行檔到 `bin\Likej.Hub.exe`，`-Run` 會接著啟動新版本。
只執行 `publish.cmd` 則只發佈、不啟動。程式本身也有單一實例限制，重複開啟會把既有視窗帶到前景。

修改 WPF 程式碼後，專案預設會執行 `publish.cmd -Run` 完成發佈與重啟；詳細規則見 `AGENTS.md`。

## 圖示

```powershell
dotnet run --project tools\IconGen\IconGen.csproj -- src\Likej.Hub\Assets
```

會輸出 `hub.ico`（多尺寸）與 `hub-32.png`／`hub-64.png`／`hub-256.png`。
`Likej.Hub.csproj` 的 `ApplicationIcon` 指向 `Assets\hub.ico`，標題列用的是 32px PNG。

## 開發用截圖

程式支援 `--shot <png 路徑> <分頁索引> [settings|device|renew]`，啟動後自動切換分頁、
把畫面渲染成 PNG 並關閉，方便在沒有前景視窗時檢查 UI。加上 `--wait <秒>` 會先等一段時間再截圖，
用來讓流量速率產生第二筆取樣（例如 `--shot shot.png 0 --wait 33`）。
