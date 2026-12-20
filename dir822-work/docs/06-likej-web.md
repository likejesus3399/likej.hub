# DIR-822 LikeJ 管理介面架構

## URL 與檔案對應

> v11 起管理介面全面改為 <code>/likej/</code>；舊 <code>/nexus/...</code> 與舊 D-Link 靜態網址皆回 404。本機來源目錄仍為 <code>dir822-work/nexus/</code>，rootfs 部署於 <code>/htdocs/web/likej/</code>。

- 首頁：<code>http://192.168.0.1/</code> → 610-byte redirect → <code>/likej/login.htm</code>
- 舊登入：<code>/info/Login.html</code>、<code>/info/MobileLogin.html</code> → 同一個 redirect
- 主介面：<code>/likej/index.htm</code>
- 替代路徑：<code>/docs/likej/login.htm</code>、<code>/docs/likej/index.htm</code>
- API：<code>/likej/api.php?action=...</code> 或 <code>/docs/likej/api.php?action=...</code>

## 正式檔案（v5 大小 / v6 會更新）

| 檔案 | 角色 |
|---|---|
| login.htm / login.html | 登入頁（十字架 Logo、左側大型中英文約翰福音 3:16、登入表單、session 自動檢查） |
| index.htm / index.html | 單頁應用外殼（側邊欄、頁面容器） |
| styles.css | 全部樣式（深色、科技感、響應式、traffic CSS） |
| app.js | 前端邏輯：頁面路由、HNAP、API、圖表、工具、流量監控、暫時／排程封鎖、WAN 換 IP、WPS PBC 配對、Wi-Fi QR Code 產生、QoS 頁（v13） |
| qrcode.js | v12 內嵌 QR Code 產生器（qrcode-generator 1.4.4，MIT），離線產生 Wi-Fi QR SVG |
| hmac_md5.js | HNAP 登入前端 HMAC-MD5 計算 |
| AES.js | 密碼等敏感欄位前端 AES 加密 |
| api.php | 後端 API 入口，檢查 HNAP 授權後呼叫 api.sh |
| api.sh | 路由器端 shell 動作：status、diagnostics、ping、dns、wifi_restart、dns_restart、reboot、traffic、block、schedule、qos、time、sync_time |
| blockctl.sh / blockd.sh / schedctl.sh | 暫時封鎖、排程封鎖常駐與控制（v11 使用 <code>LIKEJ_BLOCK</code>、<code>/var/run/likej_*</code>、<code>/device/likej_*</code>） |
| qosctl.sh / qosapply.sh / qosd.sh | v13 每裝置 QoS 後端：<code>qosctl.sh</code> 驗證／儲存 TSV 與 XMLDB、<code>qosapply.sh</code> 用 iptables CLASSIFY + tc HTB 套用、<code>qosd.sh</code> 開機還原與每 5 秒重新套用及非同步持久化（<code>/device/likej_qos</code>） |

> <code>nexus/login.php</code> 是舊測試檔、<code>test1.sh</code>、<code>test2.sh</code> 亦非正式檔，不可打包（原始碼目錄沿用 <code>nexus/</code> 名稱）。

## 驗證機制

### 登入頁 HNAP 驗證

- 使用真正 HNAP Challenge + HMAC-MD5，不是假登入
- 登入成功後把 Cookie、PrivateKey、uid 等存 sessionStorage
- 登入頁載入時若已有 sessionStorage，呼叫 HNAP <code>GetDeviceSettings</code> 驗證成功才導向 <code>index.htm</code>，失敗會清除 session

### API 授權

- 前端 <code>apiCall(action, target)</code> 依 HNAP uid / private key 產生 <code>HNAP_AUTH</code> header 與 Cookie
- <code>api.php</code> 以 <code>$AUTHORIZED_GROUP</code> 判斷是否登入；未登入回 <code>error=unauthorized</code>
- 密碼欄位（Wi-Fi 密碼、WAN 密碼、管理員密碼等）由 AES.js 加密後才送出

### <code>api.php</code> 呼叫 <code>api.sh</code> 的方式

~~~php
setattr("/runtime/likej_api", "get", "sh /var/htdocs/web/likej/api.sh traffic 2>&1");
$out = get("", "/runtime/likej_api");
del("/runtime/likej_api");
echo $out;
~~~

每個 action 各自執行對應 shell 分支，避免任意命令注入。

## 功能頁面

- 總覽 Dashboard：每 2 秒更新狀態、網卡流量速率與曲線、CPU/RAM、Uptime、WAN/LAN 狀態、連線數、事件
- 連線裝置 Clients：HNAP GetClientInfo / GetMACFilters2、自訂名稱、保留 IP（Static DHCP）、裝置流量監控卡（v6）
- 網際網路 Internet：DHCP / Static IP / PPPoE、DNS、MTU、Hostname、MAC Clone
- Wi-Fi：2.4G / 5G 獨立設定 SSID、加密模式、密碼、頻道、頻寬、TX 功率、SSID 廣播；v11 新增「WPS 快速配對」PBC 卡片（約 2 分鐘倒數，WPA2 密碼不變）；v12 新增「Wi-Fi 掃碼連線」卡片，以目前 SSID／密碼即時產生 2.4G／5G QR Code（標準 <code>WIFI:T:WPA;S:...;P:...;;</code>）
- LAN / DHCP：LAN IP/遮罩、DHCP 範圍、租約、DNS Relay、進階選項；變更 IP 或遮罩前跳出風險確認
- 連接埠轉送 Port Forwarding：TCP/UDP 外部埠到內部 IP，新增/刪除/停用；橋接／AP 模式顯示提示：本機 NAT／轉送不生效、規則保留，對外服務改由上游路由器設定
- 防火牆 Firewall：SPI、DoS、ALG、黑名單/白名單模式、IPv4 自訂規則；橋接／AP 模式顯示提示：防火牆不套用橋接流量、設定保留，對外防護由上游路由器負責
- QoS（v13；v21 橋接模式停用套用）：啟用流量整形開關；全域下載／上傳上限（Mbps，啟用時皆需大於 0）；Wi-Fi／有線預設優先權 0（最高）～3（最低）；個別裝置可設定下載／上傳限速（Mbps，0 為不限，上限 1000）與優先權，支援新增／編輯／移除。前端透過 <code>apiCall('qos', ...)</code> 呼叫 <code>api.php?action=qos&amp;target=...</code>，target 包含 <code>status</code>、<code>list</code>、<code>settings|...</code>、<code>device|mac|name|down|up|prio</code>、<code>remove|mac</code>；裝置名稱以 URL 編碼傳送並於顯示時解碼，避免路由器 awk 7-bit 限制破壞 UTF-8。橋接／AP 模式顯示提示：流量不經本機路由與 netfilter 且無 WAN 預設路由，QoS 暫不套用，設定保留、切回路由器模式後生效；狀態摘要標示「橋接模式停用」，儲存按鈕改為「儲存設定（切回路由器後生效）」。詳細見 [v13：每裝置 QoS 流量限制與優先權](14-qos.md)。
- 網站過濾 Website Filter：允許/封鎖 URL 清單（最多 24 筆）；v20 起即使清單為 0 筆，也能成功切換並保存「封鎖清單／僅允許清單」，不再自動跳回
- 診斷工具 Tools：Ping、DNS 查詢、完整系統診斷、Wi-Fi 重啟、DNS 重啟；終端機風格輸出
- 系統 System：裝置/韌體資訊、時間、管理員密碼、設定備份下載、清除事件、重開機、恢復原廠

## api.sh actions

- status：uptime、loadavg、meminfo、conntrack count、/proc/net/dev 網卡流量、default route、服務 process 數、arp、time
- diagnostics：韌體、核心、網路介面、路由、ARP、process 等系統資訊
- ping：對 sanitized target 執行 ping
- dns：DNS 查詢
- wifi_restart：重啟 Wi-Fi 服務
- dns_restart：重啟 DNS 服務
- reboot：系統重開機
- traffic：輸出 conntrack 表格，供裝置流量監控使用

## 前端狀態與持久化

- localStorage：<code>likej.events</code>、<code>likej.toolLog</code> 等 key（v11 起由舊名改為 likej）
- 頁面切換 <code>navigate(page, force)</code>：載入資料 → <code>renderPage()</code> → 依頁面啟動對應輪詢（dashboard 2 秒、clients 流量 2 秒）
- v11 品牌顯示文字全部改為 LikeJ / DIR-822 C1 管理介面（登入頁與側邊欄、頁面標題 <code>LikeJ · ...</code>），不再顯示舊 NEXUS；內部 key、路徑與 API 同步改為 likej/LIKEJ

## 前端修改原則

- 正式來源是 <code>dir822-work/nexus/</code>（本機來源目錄沿用舊名）
- 修改後先 <code>node --check nexus/app.js</code> 驗證語法
- 可先透過 CVE 部署到 <code>/var/htdocs/web/likejtest</code> 做實機階段測試，測完立即刪除
- 確定無誤才同步 17 個正式檔到 <code>extracted/rootfs/htdocs/web/likej/</code> 重建（可用 <code>scripts/prepare_v13_build.py</code>；v12 為 <code>prepare_v12_build.py</code>、v11 為 <code>prepare_v11_build.py</code>）
