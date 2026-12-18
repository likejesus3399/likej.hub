# 排程封鎖與強制更換外網 IP（v10，v11 沿用）

v10 在既有管理介面與 <code>blockd.sh</code> 常駐程式的基礎上新增兩項功能；v11 起管理介面網址與內部識別全面改為 LikeJ／`likej`（本機原始碼目錄仍為 `dir822-work/nexus/`）：

1. **每週排程封鎖**：可為個別裝置設定每週固定時段，只封鎖對外網路（依 MAC），支援跨夜時段、啟用／停用、刪除、重開機持久化，並可與既有暫時封鎖同時存在。
2. **強制更換外網 IP**：「網際網路」頁依路由器**實際套用的 WAN 類型**重新連線：PPPoE 先中斷再重新撥號，DHCP 重新啟動 WAN 連線取得租約；固定 IP（Static）明確顯示不支援。

所有新增 UI 文字、提示與錯誤訊息皆為繁體中文，沿用原本登入頁、經文、十字架、HNAP 驗證、root telnet 與舊網址 404 設計。

## 一、每週排程封鎖

### 使用方式

1. 登入後進入「連線裝置」頁，頁面下方有「排程封鎖」卡片，顯示路由器目前時間與所有排程。
2. 在要限制的裝置列按「排程」，開啟新增排程視窗。
3. 選擇星期（可複選，預設全選）、開始時間、結束時間，以及建立後是否立即啟用（預設勾選）。
4. 排程清單會顯示裝置、星期、時段、狀態與操作：
   - 星期顯示「每天」、「週一至週五」、「週六、週日」或個別星期。
   - 結束時間早於開始時間會標示「跨日」。
   - 狀態顯示「啟用」或「停用」，排程生效時另顯示「封鎖中」。
   - 可按「停用／啟用」切換，或按「刪除」後確認刪除。
5. 排程生效時，裝置列除原本的紅色「上網封鎖中」外，會另外顯示紫色「排程封鎖中」；兩者互不干擾。
6. 卡片右上方有「同步路由器時間」按鈕，可將瀏覽器時間轉為 UTC 後設定路由器系統時鐘。

### 時間規則

- 星期欄位為 1–7 的數字字串，<code>1</code>=週一、<code>2</code>=週二、……、<code>7</code>=週日，至少需選一天且不可重複。
- 時間以當日分鐘數 <code>0–1439</code> 儲存；UI 以 <code>HH:MM</code> 送出。
- 開始時間早於結束時間：只封鎖同一天的該區段。
- 開始時間晚於結束時間：視為跨夜，星期以「開始日」為準，封鎖到隔日結束時間；背景程式在隔日清晨會檢查前一天的星期。
- 開始時間等於結束時間會被拒絕（<code>error=invalid_time</code>）。
- 排程依路由器本機時間判斷；此型號在 WAN 未連線／無 NTP 時，開機時鐘會回到 2000 年，因此需先同步路由器時間（或待 WAN 連線後由 NTP 校正）。校時會立即影響排程判斷，UI 會先顯示警告。

### 後端架構

| 檔案 | 角色 |
| --- | --- |
| `nexus/schedctl.sh` | 排程控制：<code>list</code>、<code>add</code>、<code>remove</code>、<code>toggle</code>；驗證 MAC／星期／時間，使用共用鎖 `/var/run/likej_block.lock` 原子改寫排程 DB |
| `nexus/blockd.sh` | 每秒依本機時間評估所有啟用排程，維護生效清單；將暫時封鎖與生效排程的 MAC 聯集去重後套用到 `LIKEJ_BLOCK`；同步排程 XML 並呼叫 `dbsave.sh` |
| `nexus/api.sh` | 新增 <code>schedule</code>、<code>time</code>、<code>sync_time</code> 指令解析與校時 |
| `nexus/api.php` | 新增需 HNAP 登入驗證的 <code>action=schedule</code>、<code>time</code>、<code>sync_time</code> |
| `nexus/app.js`、`styles.css` | 排程卡片、新增排程視窗、校時視窗、裝置列徽章、2 秒輪詢與樣式 |
| `rootfs.list` | 新增 `schedctl.sh`（0775）；`blockctl.sh`、`blockd.sh` 亦維持 0775 |

### 儲存與持久化

- 排程名單：`/var/run/likej_schedules.tsv`，每行 `id|mac|days|start|end|enabled`（時間為分鐘，enabled 為 0/1）。
- 持久化 XML：`/device/likej_schedules`，值以分號串接多筆相同格式；由 `xmldbc -s` 寫入並呼叫 `/etc/scripts/dbsave.sh`。
- 生效清單：`/var/run/likej_sched_active.tsv`，每行 `id|mac`。
- 變更旗標：`/var/run/likej_schedule_changed`；`schedctl.sh` 只更新執行期名單與旗標，由 `blockd.sh` 非同步寫入 XML，避免 xmldb runtime 指令中再呼叫 xmldbc 造成死結。
- 開機時 `blockd.sh` 會從 `/device/likej_schedules` 還原排程；組合出的 iptables 規則仍為 `-A LIKEJ_BLOCK -m mac --mac-source <MAC> -j DROP`，並在 `FORWARD` 最前面跳轉至 `LIKEJ_BLOCK`，因此只影響轉送流量，不阻擋 LAN 或路由器管理頁。
- 同一 MAC 同時有暫時封鎖與生效排程時，`blockd.sh` 去重後只建立一條規則；移除其中一種封鎖不會誤刪另一種仍生效的規則。

### API

需通過 HNAP 登入後的 `HNAP_AUTH` 驗證，未認證回傳 `error=unauthorized`。

```
GET /likej/api.php?action=schedule&target=list
GET /likej/api.php?action=schedule&target=add:<MAC>:<days>:<startMin>:<endMin>:<enabled>
GET /likej/api.php?action=schedule&target=toggle:<id>
GET /likej/api.php?action=schedule&target=remove:<id>
GET /likej/api.php?action=time&target=1
GET /likej/api.php?action=sync_time&target=YYYY.MM.DD-HH:MM:SS
```

- `schedule&target=list` 回應包含 `schedule=<id>|<mac>|<days>|<start>|<end>|<enabled>`（多行）、`active=<id>|<mac>`（生效中，多行）、`time=YYYY-MM-DD HH:MM:SS`、`epoch=<秒>`，最後 `DONE`。
- `add`／`toggle`／`remove` 成功回傳 `ok=1`；錯誤可能為 `error=invalid_mac`、`error=invalid_days`、`error=invalid_time`、`error=busy`、`error=unknown_schedule_cmd` 等。
- `sync_time` 驗證 `YYYY.MM.DD-HH:MM:SS` 格式後執行 `date -u` 設定 UTC 時鐘（路由器本地時間為 UTC+8），成功回傳 `ok=1`、`epoch=`、`time=`；格式錯誤回傳 `error=invalid_time`。

## 二、強制更換外網 IP

### 使用方式與行為

在「網際網路」頁的 WAN 連線設定卡片下方（或原本重新取得按鈕位置）提供「強制更換外網 IP」：

- 功能依賴路由器具體回報的**實際 WAN 類型**（`GetWanSettings` 的 `Type`），不是頁面上方尚未儲存的 WAN 類型分頁。
- **PPPoE**：呼叫 HNAP `RenewWanConnection` 的 `PPPoEDisconnect` 中斷撥號，等待 2.5 秒後呼叫 `PPPoEConnect` 重新撥號。
- **DHCP**：呼叫 `RenewWanConnection` 的 `ReStart` 重新啟動 WAN 連線並重新取得租約。
- **固定 IP（Static）**：不提供執行按鈕（顯示鎖頭圖示的停用按鈕與標題提示），頁面亦有黃色警告說明固定 IP 無法透過重新連線更換。
- 按下按鈕後會先出現確認視窗，明確警告：
  - WAN 會短暫中斷，但 LAN 管理頁面通常仍可連線。
  - 此動作使用路由器目前已套用的 WAN 類型，不會修改 WAN 設定。
  - ISP 可能仍分配相同 IP，若 IP 未變更可稍候再試或聯絡 ISP。
- 確認後顯示進度視窗，每秒更新等待秒數；關閉視窗不影響背景程序繼續執行。
- 送出指令後若 HTTP 回應因 WAN 重啟而短暫中斷，UI 會視為指令可能已送出並繼續輪詢，不會立即誤報失敗；每 1.5 秒輪詢 `GetWanSettings`、`GetCurrentInternetStatus`、`GetWanStatus`，最多等待 35 秒；要求曾經斷線且連續兩次恢復上線，或 IP 已變更，才視為重新連線完成。
- 結果視窗與事件紀錄會誠實顯示：
  - IP 已變更：顯示原 IP → 新 IP。
  - WAN 已重新連線但 ISP 仍分配相同 IP。
  - 已連線但尚未取得 IPv4。
  - 35 秒內未完成連線（附最後狀態），或指令失敗訊息。
- 此功能使用原廠既有的 `/etc/templates/hnap/RenewWanConnection.php`，不修改 WAN 設定；其支援 `ReStart`（重新啟動 WAN 服務）、`PPPoEDisconnect`／`PPPoEConnect`（PPP HANGUP／DIALUP）等事件。未使用 `DHCPRelease`，避免 udhcpc 收到 SIGUSR2 後停止而無法重新取得租約。

### 實作位置

- `nexus/app.js`（部署為 `/likej/app.js`）：`wanActualKind()`（由 `state.wan.type` 判斷實際類型）、`wanKindLabel()`、`getWanSnapshot()`、`wanSnapshotOnline()`、`openChangeWanIpModal()`、`doChangeWanIp()`。
- WAN 頁狀態卡改以「實際 WAN 類型」顯示，並加入靜態 IP 警告與功能說明。
- 事件紀錄（工具日誌）會記錄重新連線結果，不宣稱一定取得新 IP。

## 三、建置與版本資訊（v11）

- 正式前端／後端來源位於 `nexus/`（本機來源目錄沿用舊名），同步到 `extracted/rootfs/htdocs/web/likej/` 後以 `gensquashfs` 重建（最新 v13 為 `prepare_v13_build.py`；v12 為 `prepare_v12_build.py`、v11 為 `prepare_v11_build.py`）。
- v11 正式檔案大小：`app.js` 194454、`login.htm`／`login.html` 11286、`index.htm`／`index.html` 3777、`styles.css` 39354、`blockctl.sh` 2531、`blockd.sh` 9722、`schedctl.sh` 3842、`api.sh` 5342、`api.php` 3010、`hmac_md5.js` 4682、`AES.js` 4057；開機腳本 `S20likej.sh`、`S94likej_block.sh`。
- v11 產物：`custom_fixed.seama` MD5 `01b1d8dafbe6f043809b40a1e31e5cbf`、SHA-256 `041235c07ca561fdca89013ab42fb7cedfaa2b0e57e62aaa3c796e270c1404ba`；寫入後 mtd1 預期 MD5 `9de6b27ced9126929d7aa4a3816ff6fe`；`r.bin` MD5 `22db295bd2a709dc4904bf03b96d7076`。
- 刷入最終 v11 並重開機後實機 MD5：mtd0 `22db295bd2a709dc4904bf03b96d7076`、mtd1 `9de6b27ced9126929d7aa4a3816ff6fe`；`app.js` 194454 bytes。
- 上一版 v10 參考：`custom_fixed.seama` MD5 `cc35cb688070b18e812abfe19ad9b433`、mtd1 `8ffe42938eacdb30d1f7895b0233e85d`、`app.js` 186243 bytes。

## 四、驗證結果（v11）

- `scripts/check_v11.py`：全部 PASS（LikeJ 登入頁經文與十字架、舊 `/nexus/*` 與 D-Link 舊網址 404、HNAP／API 認證、`status`／`traffic`、暫時封鎖新增／到期／解除、排程 API 新增／停用／刪除與無效輸入拒絕、port 23／49152）。
- `scripts/ui_test_v11.py`：全部 PASS（Headless Chrome：LikeJ 品牌、暫時封鎖與排程封鎖同時存在、跨夜排程生效與「排程封鎖中」徽章、切換停用／啟用、刪除、同步路由器時間；WAN 實際 DHCP 偵測與警告、模擬 PPPoE 實際送出 `PPPoEDisconnect` → `PPPoEConnect`、模擬 Static 顯示停用按鈕；WPS 卡片／確認警告／模擬 PBC 成功、輪詢錯誤、觸發錯誤、關閉清理；無 JS 例外）。
- `scripts/live_v11_test.py`：全部 PASS（實機排程生效、暫時與排程 MAC 聯集去重、切換與刪除、同步路由器時間、重開機後排程與暫時封鎖持久化還原、測試後清理）。
- `scripts/ui_wan_live_v11.py`：WAN_LIVE_OVERALL PASS（v11 實機 DHCP WAN 重新啟動流程中，HTTP 回應短暫中斷時 UI 不誤報指令失敗，如實顯示 35 秒逾時與 WAN 未接上游狀態，無 JS 例外）。
- v11 測試後清理：`/var/run/likej_schedules.tsv`、`likej_sched_active.tsv`、`likej_blocks.tsv` 均為空、`/device/likej*` 不存在、iptables 無 `LIKEJ_BLOCK` 鏈、`blockd.sh` 存活且僅一個實例；Wi-Fi 兩個 SSID、hostapd、httpd 與 telnet 均正常。

## 五、限制與注意事項

- **PPPoE 重新撥號未在實機以 PPPoE 上游驗證**：本機實測 WAN 為 DHCP 且目前未接上游，已依原廠 `RenewWanConnection.php` 事件實作，並以瀏覽器攔截 HNAP 回應驗證 UI 會依序送出 `PPPoEDisconnect`、`PPPoEConnect`；實際上線仍需以 PPPoE 帳密與線路確認。v11 沿用同一流程。
- **ISP 可能分配相同 IP**：特別是 DHCP 租約或 PPPoE 已綁定線路時，重新連線不保證取得不同外網 IP；UI 會如實顯示。
- **DHCP `ReStart` 可能短暫造成 WAN 服務重啟**：實測 LAN 管理頁面仍可連線，但輪詢期間可能出現短暫 HTTP timeout；UI 會當作離線重試。固定 IP 不支援此功能。
- **MAC 為基準**：更換或偽造 MAC、使用隨機 MAC 可繞過封鎖；需要更嚴格控管時應搭配 Wi-Fi 存取控制或停用裝置。
- **只擋轉送流量**：被封鎖裝置仍可連線 LAN 與路由器管理頁，既有連線追蹤狀態不另外清除，但新轉送封包會被 FORWARD DROP 阻擋。
- **路由器時間**：WAN 未連線上網時無法由 NTP 校時，重開機可能回到 2000 年；請使用「同步路由器時間」校正。校時會立即影響排程判斷。
- WPS 快速配對與 LikeJ 改名細節見 [v11：LikeJ 完整改名與 WPS 快速配對](12-wps-and-likej-rename.md)。
- v13 每裝置 QoS 流量限制與優先權見 [v13：每裝置 QoS 流量限制與優先權](14-qos.md)。
