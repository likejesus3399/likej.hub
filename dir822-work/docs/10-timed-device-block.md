# 裝置限時上網封鎖（v7，v8／v9 修正）

本文件說明 v7 新增的「暫時封鎖特定裝置上網」功能：可從「連線裝置」頁面替個別裝置設定 10 分鐘、30 分鐘、1 小時或自訂分鐘數，到期自動解除；也可提前手動解除。設計目標是**只擋網際網路上網**，被擋裝置仍可連線區網（LAN），也可進入路由器管理介面，避免把區網裝置完全隔離。

> v10 起同一套 <code>blockd.sh</code>／<code>LIKEJ_BLOCK</code> 鏈也支援「每週排程封鎖」與「強制更換外網 IP」，詳見 [排程封鎖與強制更換外網 IP](11-scheduled-block-and-wan-ip.md)。排程封鎖與暫時封鎖可同時存在，同一 MAC 只會建立一條 iptables 規則。
>
> v11 起 rootfs 部署與執行期路徑全部改為 `likej`（`/var/run/likej_*`、`/device/likej_*`、`LIKEJ_BLOCK`、`S94likej_block.sh`）；本機原始碼目錄仍為 `dir822-work/nexus/`。

## 使用方式

1. 登入管理介面後進入「連線裝置」頁。
2. 在要限制的裝置列按「暫時封鎖」。
3. 在視窗選擇「10 分鐘」、「30 分鐘」、「1 小時」或輸入自訂分鐘數（1–10080 分鐘，最長 7 天）。
4. 封鎖期間該列會顯示「上網封鎖中」與剩餘倒數，可按「解除封鎖」提前解除。
5. 到期時背景常駐程式會自動移除封鎖規則與設定。

## 實作架構

| 檔案 | 角色 |
| --- | --- |
| `nexus/blockctl.sh`（部署為 `/likej/blockctl.sh`） | 封鎖名單控制：新增、移除、列出；只更新執行期名單與變更旗標，不直接呼叫 xmldbc |
| `nexus/blockd.sh`（部署為 `/likej/blockd.sh`） | 開機常駐程式：每秒扣減剩餘秒數、到期自動清除；v10 起同時評估每週排程、聯集暫時與排程 MAC 後同步 iptables 規則 |
| `etc/init0.d/S94likej_block.sh` | 開機啟動 `blockd.sh`；命名在 S95consolepwd.sh 之前，確保 rcS 卡在 S95 前景程式前已啟動 |
| `nexus/api.sh`（部署為 `/likej/api.sh`） | 新增 `block` 命令，解析 API 傳來的 target（list / add / remove） |
| `nexus/api.php`（部署為 `/likej/api.php`） | 新增需要登入驗證的 `action=block` 動作 |
| `nexus/app.js`（部署為 `/likej/app.js`） | 「連線裝置」頁按鈕、視窗、倒數顯示、輪詢與 API 呼叫；v9 修正快速切換頁面時舊的非同步載入把輪詢計時器停掉的競態，並讓自訂分鐘驗證訊息正確顯示「自訂」 |

### 規則與名單

- 名單儲存在執行期 `/var/run/likej_blocks.tsv`，每行格式：`MAC|剩餘秒數|IP`。
- 封鎖狀態透過 `xmldbc` 節點 `/device/likej_blocks` 保存，值格式：`MAC|剩餘秒數|IP;...`，並呼叫 `/etc/scripts/dbsave.sh` 寫入設定分割區。
- `blockd.sh` 在開機時若找不到執行期名單，會從 `/device/likej_blocks` 還原，因此重開機後未到期的封鎖會重新套用。
- iptables 使用自訂鏈 `LIKEJ_BLOCK`，針對每個被封鎖的 MAC 加入：
  `iptables -A LIKEJ_BLOCK -m mac --mac-source <MAC> -j DROP`
- 並在 `FORWARD` 最前面加入 `-j LIKEJ_BLOCK`，只影響轉送流量（對外上網），不阻擋裝置連到路由器管理頁或同網段其他裝置。
- 計時使用 `/proc/uptime` 秒數差值，不依賴路由器系統時間；此型號開機後系統時間可能不正確。
- API 的 `block` 動作只更新執行期名單與變更旗標，實際 xmldbc 持久化由背景 `blockd.sh` 非同步完成，避免在 xmldb 執行 runtime 指令時再呼叫 xmldbc 造成自我死結。
- 剩餘時間會定期回存：剩餘 30 分鐘內每 60 秒保存一次，否則每 600 秒保存一次，以降低 flash 寫入次數；突然斷電時最多可能損失該區間內的倒數進度（封鎖仍會保留，只是到期時間略晚）。手動新增、解除與到期時會立即保存。

## API

需通過 HNAP 登入後的 `HNAP_AUTH` 驗證，未認證會回傳 `error=unauthorized`。

```
GET /likej/api.php?action=block&target=list
GET /likej/api.php?action=block&target=add:<MAC>:<秒數>:<IP 或 ->
GET /likej/api.php?action=block&target=remove:<MAC>
```

- 秒數範圍 1–604800（7 天），MAC 必須為小寫/大寫十六進位格式，系統會統一小寫；不接受 `00:00:00:00:00:00`。
- `list` 回應格式：`block=<MAC>|<剩餘秒數>|<IP>`（多行）與最後一行 `DONE`。
- `add` / `remove` 成功回傳 `ok=1`；錯誤回傳 `error=...`。

## 限制與注意事項

- **MAC 位址為準**：封鎖是以來源 MAC 比對；使用者若在裝置端更換/偽造 MAC 或使用隨機化 MAC，可繞過封鎖。需要更嚴格控管時應搭配 Wi-Fi 存取控制或停用該裝置連線。
- **只擋網際網路**：LAN 內互通與路由器管理頁仍可連線，這是刻意設計，避免把裝置完全隔離而影響區網操作。
- **實際 WAN 流量未在無上游網路環境驗證**：開發時 WAN 未連接上游，因此已驗證的是 iptables 鏈與規則正確建立/移除及計時/持久化流程；實際對外封鎖效果會隨 FORWARD 規則生效。
- **計時解析度**：UI 每秒更新倒數、API 每 2 秒輪詢，背景程式每秒扣減；到期後最多約 1–3 秒完成規則移除。
- **最多 7 天**（604800 秒 / 10080 分鐘）。
- 只影響已建立連線的新封包轉送；既有連線的連線追蹤狀態不另外清除，但新封包會被 FORWARD DROP 阻擋。
- 若手動修改防火牆或重啟防火牆服務，常駐程式會定期檢查並重新同步 `LIKEJ_BLOCK` 規則。

## v8 / v9 修正紀錄（當時舊命名，v11 起改為 likej/LIKEJ）

- v8：修正 `api.php` 的 `block` 動作在 xmldb 執行 runtime 指令時同步呼叫 `xmldbc`/`dbsave.sh` 造成的自我死結。`blockctl.sh` 改為只更新名單＋變更旗標；`blockd.sh` 偵測到旗標後於鎖外非同步寫入 `/device/likej_blocks`（當時舊名 nexus_blocks） 並執行 `dbsave.sh`，同時自行寫入 `/var/run/likej_blockd.pid`（當時舊名 nexus_blockd.pid）。開機啟動腳本由不會被執行的 `S99nexus_block.sh` 改名為排在阻塞的 `S95consolepwd.sh` 之前的 `S94likej_block.sh`。
- v9：修正 `app.js` 導覽競態（以 `navSeq` 遞增序號保護，被較新導覽取代的舊載入不再渲染頁面或停用計時器），並將自訂分鐘驗證文案統一為「自訂分鐘數需為 1–10080 的整數」、表單加 `novalidate` 讓空值／0 也顯示提示。

## 實機驗證結果（v9；v11 已重驗通過）

- 開機後 `/etc/init0.d/S94likej_block.sh` 已執行、`/var/killrc0` 第一行為對應 stop 項目，`/var/run/likej_blockd.pid` 指向存活中的 `blockd.sh`。
- `scripts/check_v8.py` 全部 PASS：登入頁經文與十字架、舊網址 404、HNAP 與 API 認證、status/traffic、封鎖新增／列出／提前解除／短秒數到期、無效 MAC 與時間拒絕、port 23/49152。
- 封鎖 API 新增後 2–3 秒內可看到 `LIKEJ_BLOCK` 鏈與 `-A FORWARD -j LIKEJ_BLOCK`，`/device/likej_blocks` 已持久化；解除後數秒內 DB、XML 與規則清除。
- 重開機持久化已實測：封鎖測試 MAC 後重開機，`blockd.sh` 會還原名單並重建鏈與跳轉規則；再次解除後無殘留。
- Headless Chrome 實測 UI：空值／0 分鐘被拒並顯示提示；1 分鐘自訂與 10 分鐘預設皆可封鎖，列上顯示「上網封鎖中」、剩餘倒數每秒遞減、可提前解除，無 JS 例外。
- v9 實機分割區 MD5：mtd0 `b118b4ced1da032562d57e705a6330c8`、mtd1 `76798a877f7079dbcd4400034e54d403`；`app.js` 160520 bytes。
