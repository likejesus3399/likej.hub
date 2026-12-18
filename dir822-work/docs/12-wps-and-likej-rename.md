# v11：LikeJ 完整改名與 WPS 快速配對

v11 以 v10 為基礎新增兩項主軸，同時保留 v10 全部功能（每週排程封鎖、暫時限時封鎖、強制更換外網 IP、繁體中文介面、登入頁經文與十字架、root telnet、Wi-Fi、HNAP、設定備份、重開機持久化）：

1. **LikeJ 完整改名**：對外網址改為 `/likej/`，UI 品牌、頁面標題、rootfs 部署目錄、開機腳本、執行期檔案、xmldb 節點、iptables 鏈與 localStorage key 全部由舊 NEXUS／nexus 改為 LikeJ／likej；舊 `/nexus/...` 不再提供（404）。
2. **WPS 快速配對**：Wi-Fi 頁新增按鈕配對（PBC）卡片與確認／進度視窗，使用原廠 HNAP `SetTriggerWPS` 與 `GetWPSStatus`，約 2 分鐘倒數，成功／失敗／逾時皆有繁體中文提示。

## 一、LikeJ 完整改名

### 對外 URL 與品牌

- `/`、`/info/Login.html`、`/info/MobileLogin.html`：610-byte redirect → `/likej/login.htm`。
- 管理介面：`/likej/login.htm`、`/likej/index.htm`、`/docs/likej/...`、`/likej/api.php?action=...`。
- 舊 `/nexus/*`（`/nexus/login.htm`、`/nexus/index.htm`、`/nexus/app.js`、`/nexus/api.php` 等）與舊 D-Link 靜態網址（`/WiFi.html`、`/Admin.html` 等）全部回 404。
- 品牌：側邊欄 `<strong>LikeJ</strong><span>DIR-822 C1 管理介面</span>`；登入頁標題 `LikeJ · 登入`、品牌 `LikeJ`／`DIR-822 C1 管理介面`；前端導覽動態標題前綴 `LikeJ · ...`。
- 保留登入頁中文經文「神愛世人，甚至將獨生子賜給他們，叫一切信他的不至滅亡，反得永生」、完整英文 KJV、hero verse、發光十字架與原有功能。
- 本機原始碼目錄仍為 `dir822-work/nexus/`（沿用舊資料夾名稱）；rootfs 部署目錄為 `/htdocs/web/likej/`，開機 symlink 為 `/var/htdocs/web/likej -> /htdocs/web/likej`。

### 內部識別與腳本改名對照

| 舊名（v10 前） | 新名（v11） |
|---|---|
| `/htdocs/web/nexus/`、`/var/htdocs/web/nexus` | `/htdocs/web/likej/`、`/var/htdocs/web/likej` |
| `/etc/init0.d/S20nexus.sh`、`S94nexus_block.sh` | `/etc/init0.d/S20likej.sh`、`S94likej_block.sh` |
| `/var/run/nexus_*` | `/var/run/likej_*` |
| `/device/nexus_blocks`、`/device/nexus_schedules` | `/device/likej_blocks`、`/device/likej_schedules` |
| iptables 鏈 `NEXUS_BLOCK` | `LIKEJ_BLOCK` |
| `/runtime/nexus_api` | `/runtime/likej_api` |
| localStorage `nexus.events`、`nexus.toolLog` | `likej.events`、`likej.toolLog` |
| 原始碼常數 `NEXUS` | `LIKEJ` |
| 測試部署 `/var/htdocs/web/nexustest` | `/var/htdocs/web/likejtest` |

## 二、WPS 快速配對

### 使用方式

1. 登入後進入「Wi-Fi」頁，最上方「WPS 快速配對」卡片，按「開始 WPS 配對」。
2. 確認視窗說明：僅使用按鈕配對（PBC）、約 2 分鐘、WPA2 密碼不會改變、請在路由器附近操作並按下裝置的 WPS 按鈕；按「開始配對」。
3. 進度視窗顯示 120 秒倒數、2.4G／5G 各自狀態與提示；每 1 秒輪詢 `GetWPSStatus`，首次成功回應後約 500ms 再查。
4. 成功：任一頻段回 `WPS_SUCCESS` 即顯示「配對成功！」、倒數顯示「完成」、事件紀錄更新；成功後不需輸入 Wi-Fi 密碼。
5. 失敗：兩頻段皆為 ERROR 且觸發後至少 5 秒，或倒數歸零（逾時），顯示「配對未成功或已停止」等繁體中文失敗提示。
6. 觸發失敗：`SetTriggerWPSResult` 非 `OK` 時顯示錯誤 toast（例如「路由器不支援按鈕配對（PBC）」），保留確認視窗可按鈕重試；關閉確認或進度視窗會停止計時器與輪詢。

### HNAP 實作

- 觸發：`SetTriggerWPS`，動作內容 `<ACTION>PBC</ACTION><PIN></PIN>`，檢查 `SetTriggerWPSResult === 'OK'`。
- 輪詢：`GetWPSStatus`，解析 `WPSStatus/RadioID` 與 `WPSStatus/Status`（`RADIO_2.4GHz`、`RADIO_5GHz`）。
- 原廠 `GetWPSStatus.php` 在尚未啟動時也可能回 `WPS_IN_PROGRESS`，因此 UI 只在觸發成功後才開始輪詢，避免一開始就誤判。
- 成功條件僅接受 `WPS_SUCCESS`；全部 ERROR 需持續到觸發後 5 秒才判失敗，避免初始空狀態誤判；最多等待 120 秒，倒數到 00:00 顯示逾時。
- 狀態查詢期間的暫時查詢錯誤（如逾時）會顯示重試提示並繼續輪詢，不立即判定失敗。

### 實機與限制

- 實機已驗證：對原廠 HNAP 直接 `SetTriggerWPS`（PBC）回傳 `SetTriggerWPSResult=OK`、`WaitTime=3`，路由器啟動 `wpatalk wlan0 configthem` 與 `wpatalk wlan1 configthem`，並產生 `/var/run/wpatalk.BAND24G-1.1.pid`／`wpatalk.BAND5G-1.1.pid`；`GetWPSStatus` 初始回兩頻段 `WPS_IN_PROGRESS`。
- 未以第二台真實 WPS 用戶端完成端到端配對（成功／逾時時間點）觀測；`ui_test_v11.py` 以模擬 HNAP 回應驗證成功、輪詢錯誤、觸發錯誤、進度倒數與關閉清理。
- 僅提供 PBC 按鈕模式，不提供 WPS PIN 輸入；只針對目前主 Wi-Fi 的 2.4G／5G，不處理訪客網路或延伸設定。
- 不會修改 WPA2 密碼、SSID 或加密模式；若路由器的按鈕配對視窗已由其他工作階段啟動，狀態可能短暫不一致，失敗後可稍候或重開機再試。
- WPS 視窗約 2 分鐘，期間附近裝置可嘗試配對，建議只在可控環境使用；韌體刷機重開機會清除當時進行中的 WPS 工作階段。

## 三、建置與雜湊（v11）

- 建置：`prepare_v11_build.py` 同步 13 個正式檔至 `extracted/rootfs/htdocs/web/likej/` 並驗證 `rootfs.list` 無舊 nexus 路徑；`SOURCE_DATE_EPOCH=1571907488`、gensquashfs `-f -q -c lzma -b 131072`，再執行 `pad_v5.py`、`build_mtd1_image.py`、`build_seama.py`、`make_plain.py`。
- 正式檔案大小：`app.js` 194454、`login.htm`／`login.html` 11286、`index.htm`／`index.html` 3777、`styles.css` 39354、`blockctl.sh` 2531、`blockd.sh` 9722、`schedctl.sh` 3842、`api.sh` 5342、`api.php` 3010、`hmac_md5.js` 4682、`AES.js` 4057；`S20likej.sh`、`S94likej_block.sh` 為 LF-only。
- `extracted/r.bin` MD5：`22db295bd2a709dc4904bf03b96d7076`（len 5492736，`0x53d000`）。
- `extracted/up.bin` SHA-256：`e70f67fb70207acb61463a07dbe9f860f93d16e3aa45d93daf4b82f883c7c978`。
- `extracted/custom_fixed.seama`：6869088 bytes (`0x68d060`)，MD5 `01b1d8dafbe6f043809b40a1e31e5cbf`、SHA-256 `041235c07ca561fdca89013ab42fb7cedfaa2b0e57e62aaa3c796e270c1404ba`。
- 寫入 mtd1 後預期 MD5（SEAMA 後補 0xFF 至 `0x780000`）：`9de6b27ced9126929d7aa4a3816ff6fe`。
- 明文救援包 `firmware/DIR822C1_FW315WWb02_custom_plain.bin` SHA-256：`d3116331db93f94cdfc786ebe8cb2e51f329d4b7ac0cabaac487a8a4ebc9ea37`。
- 刷入 v11 並重開機後實機 MD5：mtd0 `22db295bd2a709dc4904bf03b96d7076`、mtd1 `9de6b27ced9126929d7aa4a3816ff6fe`；`blockd.sh` 執行 `/htdocs/web/likej/blockd.sh`。

## 四、驗證結果

- `scripts/check_v11.py`：OVERALL PASS。包含 LikeJ 品牌與無舊 NEXUS、登入頁同源經文與十字架、`/likej` 與 `/docs/likej` 資源大小、舊 `/nexus/*` 與舊 D-Link 網址 404、HNAP 登入、API 認證／status／traffic／block／schedule／time／sync_time、排程與封鎖 API、port 23／49152。
- `scripts/ui_test_v11.py`：UI_OVERALL PASS（Headless Chrome）。涵蓋 LikeJ 標題與品牌、暫時封鎖／排程封鎖／跨夜／重疊去重、WAN 換 IP UI（實際 DHCP、模擬 PPPoE、Static 停用）、WPS 卡片與確認警告、模擬 PBC 成功流程（送出 `trigger:PBC` → `GetWPSStatus` → 配對成功／完成）、模擬輪詢錯誤、模擬觸發錯誤 toast、關閉進度視窗後停止輪詢，無 JS 例外。
- `scripts/live_v11_test.py`：實機排程／封鎖／重開機持久化整輪 PASS（含時間同步、MAC 聯集去重、切換、刪除、重開機後還原與清理）。
- `scripts/ui_wan_live_v11.py`：WAN_LIVE_OVERALL PASS；WAN 未接上游時對實際 DHCP 執行重新啟動，UI 不誤報命令失敗，如實顯示 35 秒未完成與 `DISCONNECTED`／`OK_NOTCONNECTED`，無 JS 例外。
- 額外持久化檢查：建立暫時封鎖與排程後確認 `/device/likej_blocks`、`/device/likej_schedules` 存在，重開機後還原成功並已清理乾淨。
- 最終路由器狀態：無封鎖與排程、無 `LIKEJ_BLOCK` 鏈、`blockd.sh` 存活、SSID 仍為 `dlink-064C`／`dlink-064C-5GHz`、hostapd／httpd／telnet 23／HNAP 正常；無 WPS `wpatalk` 殘留。

## 五、限制與注意事項

- **PPPoE 實機重新撥號未驗證**：本機無 PPPoE 上游，依原廠 `RenewWanConnection.php` 實作並以模擬 HNAP 驗證 `PPPoEDisconnect` → 2.5 秒 → `PPPoEConnect`；實機 PPPoE 線路仍待確認。
- **ISP 可能分配相同 IP**：DHCP 重新啟動或 PPPoE 重新撥號不保證取得不同外網 IP，UI 會如實顯示原 IP 與結果。
- **WPS 端到端成功時間點未以真實裝置觀測**：已驗證原廠 HNAP 觸發成功與 `wpatalk` 啟動；UI 成功／錯誤／逾時邏輯以模擬 HNAP 驗證。
- **路由器時間**：WAN 無上游時重開機時鐘會回到 2000 年，排程前需使用「同步路由器時間」校正；校時會立即影響排程判斷。
- **MAC 基準封鎖**：更換或偽造 MAC、使用隨機 MAC 可繞過封鎖；被封鎖裝置仍可連 LAN 與路由器管理頁（設計如此）。
