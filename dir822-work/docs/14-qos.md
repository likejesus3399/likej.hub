# v13：每裝置 QoS 流量限制與優先權（DIR-822）

v13 以 v12 為基礎，新增 DIR-822 C1 每裝置 QoS 流量限制與優先權功能，並保留 v12 全部功能（LikeJ 完整改名與舊網址 404、登入頁經文與十字架、Wi-Fi QR Code 掃碼連線、WPS PBC 快速配對、每週排程封鎖、暫時限時封鎖、強制更換外網 IP、root telnet、Wi-Fi、HNAP、設定備份、重開機持久化）。

## 一、功能範圍

### 全域 QoS

- 啟用／關閉流量整形（QoS）開關。
- 全域下載頻寬上限、上傳頻寬上限（Mbps，範圍 0～10000；啟用時兩者都必須大於 0）。
- Wi-Fi 裝置預設優先權、有線裝置預設優先權（0 最高、1 高、2 一般、3 最低）。
- 套用狀態摘要：是否啟用、是否已套用（`active`）、WAN 介面、LAN 介面、裝置規則數。

### 個別裝置限速與優先權

- 以 MAC 為索引，可為目前連線裝置或手動輸入 MAC 新增規則。
- 下載／上傳上限（Mbps，0 為不限速，上限 1000 Mbps）。
- 優先權 0～3（0 最高、3 最低）。
- 支援新增、編輯、移除；若下載=0、上傳=0、優先權=3（不特別調整），後端自動移除該筆規則。
- 裝置名稱支援繁體中文：前端與監控程式以 URL 編碼（`%XX` ASCII）傳送，路由器端以 ASCII 儲存，顯示時解碼。這是因路由器 BusyBox awk 在 MIPS 上會將 UTF-8 位元組清除高位元（7-bit）而做的相容處理；名稱長度上限在後端放寬至 480 個編碼字元，以容納 40 個中文字。

### 路由器管理介面（`/likej/`）

- 側邊欄「服務品質 QoS」頁面改寫為呼叫 `apiCall('qos', ...)`，顯示整體頻寬與優先權表單、QoS 狀態摘要、個別裝置規則表格。
- 優先權標籤統一為 0=最高（0）、1=高（1）、2=一般（2）、3=最低（3），修正舊版對應顛倒問題。
- 所有操作即時套用，無需重開機。

## 二、後端架構與檔案

| 檔案 | 角色 |
|---|---|
| `nexus/api.php` | `action=qos`：將 `target` 寫入 `/var/run/likej_req`，透過 runtime 呼叫 `api.sh qos`。 |
| `nexus/api.sh` | `qos` 分支：過濾控制字元後呼叫 `qosctl.sh api "$req"`。 |
| `nexus/qosctl.sh` | 狀態／清單查詢、設定驗證、TSV 儲存（`/var/run/likej_qos.tsv`）、鎖定、觸發重新套用；`restore`（開機由 XMLDB `/device/likej_qos` 還原）與 `persist`（由 `qosd.sh` 非同步寫回 XMLDB + `/etc/scripts/dbsave.sh`）。 |
| `nexus/qosapply.sh` | 依 TSV 與 ARP 產生 `/var/run/likej_qos.map`、狀態檔與簽章；用 iptables mangle CLASSIFY + tc HTB 套用或清除規則。 |
| `nexus/qosd.sh` | 開機還原並套用；每 5 秒檢查變更旗標／ARP／WAN 介面變化重新套用；處理 `persist` 旗標。 |
| `etc/init0.d/S94likej_qos.sh` | 開機啟動 `qosd.sh`（`rootfs.list` 已含此項目）。 |

### 為何持久化要非同步

`api.php` 是透過 XMLDB runtime `get` 執行 `api.sh`；若在此 shell 內同步呼叫 `xmldbc`／`dbsave.sh`，會等待 XMLDB daemon 而與目前請求形成死結（所有後續 HTTP API 一起卡死）。因此：

- `qosctl.sh` 的 API 修改路徑只更新 TSV 並設定 `/var/run/likej_qos_persist` 旗標，不直接呼叫 `xmldbc`。
- `qosd.sh` 迴圈看到旗標時，於 daemon 自身 shell 呼叫 `qosctl.sh persist`，再透過 `xmldbc -s /device/likej_qos` 與 `/etc/scripts/dbsave.sh` 寫入持久化設定。
- 開機時由 `qosd.sh` 呼叫 `qosctl.sh restore` 從 `/device/likej_qos` 還原 TSV。

### iptables 與 tc 設計

- **下載**：對 LAN 橋接埠（`eth0`、`peth0`、`wlan0`、`wlan1`）掛上 HTB qdisc `1:`。
  - 根類別 `1:1`：速率／上限為全域下載 kbps。
  - 預設類別 `1:30`：速率為全域一半、上限為全域、優先權依埠別預設（`eth0`／`peth0` 使用有線優先權，`wlan0`／`wlan1` 使用 Wi-Fi 優先權）。
  - 每裝置類別 `1:cid`（`cid = 100 + idx*10`）：速率為裝置下載限制（未設限速時取 `max(100, 全域/10)`）、上限為裝置限制或全域、葉節點 `sfq perturb 10`。
  - 以 iptables mangle `POSTROUTING` 自訂鏈 `LIKEJ_QOS_DL` 的 `-d <ip>/32 -j CLASSIFY --set-class 1:cid` 分類下載封包（同時涵蓋本地與轉送流量）。先前曾嘗試 tc `u32` 以完整 IPv4 host 位址比對，但 MIPS 2.6.30.9 的 tc 會正規化位址導致無法正確分類，因此改用 mangle CLASSIFY。`PREROUTING` 不允許含 CLASSIFY 的跳轉，故使用 `POSTROUTING`。
- **上傳**：僅在設定上傳限制（`upk>0`）且找到非 LAN/lo 的預設路由 WAN 介面時，對該 WAN 介面掛 HTB；透過 `POSTROUTING` 的 `LIKEJ_QOS_UL` 鏈以 `-o <wandev> -s <ip> -j CLASSIFY --set-class 1:cid` 分類。WAN 未連線（無預設路由）時只套用下載設定。
- **加速路徑**：QoS 啟用時將 `/proc/alpha_fast_route` 設為 0，停用時還原為 1，確保 netfilter CLASSIFY 生效。
- **停用／套用失敗清理**：移除所有自訂跳轉、鏈與 LAN/WAN qdisc，還原 `alpha_fast_route`，並清除狀態檔的 active。

## 三、API 規格

所有 QoS API 皆走已登入的 `/likej/api.php?action=qos&target=...`（需 HNAP 授權，未登入回 `error=unauthorized`）；多個欄位以 `|` 分隔：

| target | 說明 |
|---|---|
| `status` | 回傳 `enabled=`、`up_kbps=`、`down_kbps=`、`wifi_priority=`、`lan_priority=`、`active=`、`wan_dev=`、`lan_devs=`、`bridge=`（1 表示目前為非路由器 layout、QoS 已停用），以及每筆 `device=<mac>|<name>|<down_kbps>|<up_kbps>|<prio>` 與 `DONE`。 |
| `list` | 只列出 `device=...` 與 `DONE`。 |
| `settings|<enabled>|<up_kbps>|<down_kbps>|<wifi_prio>|<lan_prio>` | 儲存全域設定並立即重新套用；成功回 `ok=1`。 |
| `device|<mac>|<name>|<down_kbps>|<up_kbps>|<prio>` | 新增或更新裝置規則；若 down=0、up=0、prio=3 則自動移除。名稱建議 URL 編碼。 |
| `remove|<mac>` | 移除指定裝置規則。 |

驗證範圍與錯誤碼：

- 全域：`enabled` 僅 0/1；`up_kbps`／`down_kbps` 0～10,000,000；啟用時必須 >0（`error=invalid_bandwidth`）；Wi-Fi／有線優先權 0～3（`invalid_wifi_priority`／`invalid_lan_priority`）。
- 裝置：MAC 需為 `xx:xx:xx:xx:xx:xx` 且不可為全零（`invalid_mac`）；下載／上傳 0～1,000,000 kbps（`invalid_down_kbps`／`invalid_up_kbps`）；優先權 0～3（`invalid_priority`）。
- 未知指令回 `error=unknown_qos_cmd`；併發衝突回 `error=busy`。

## 四、監控程式（WPF）整合

- `src/Likej.Hub.Core/Net/QosAdmin.cs`：以 HNAP 登入後的 session Cookie 呼叫 `/likej/api.php?action=qos&target=...`，實作狀態解析、名稱編碼／解碼、錯誤訊息對應。
- `src/Likej.Hub.Core/Routers/DlinkDir822Provider.cs`：加入 `RouterFeature.Qos`，實作 `LoadQosSettingsAsync`、`ApplyQosSettingsAsync`、`LoadDeviceLimitsAsync`、`SetDeviceLimitAsync`。
- 既有 WPF QoS 設定視窗（`QosSettingsWindow`）與裝置詳細視窗（`DeviceDetailWindow`）即可在 DIR-822 上讀寫全域與每裝置 QoS。

## 五、建置與雜湊（v13）

- 建置：`scripts/prepare_v13_build.py` 同步 17 個正式檔至 `extracted/rootfs/htdocs/web/likej/`，驗證 `rootfs.list` 與 `S94likej_qos.sh`；以 `SOURCE_DATE_EPOCH=1571907488`、gensquashfs `-f -q -c lzma -b 131072` 產生 squashfs，再執行 `pad_v5.py`、`build_mtd1_image.py`、`build_seama.py`、`make_plain.py`。
- 正式檔案大小：`app.js` 206386、`qrcode.js` 56694、`login.htm`／`login.html` 11286、`index.htm`／`index.html` 3813、`styles.css` 40487、`hmac_md5.js` 4682、`AES.js` 4057、`api.php` 3270、`api.sh` 5502、`blockctl.sh` 2531、`blockd.sh` 9722、`schedctl.sh` 3842、`qosctl.sh` 9394、`qosapply.sh` 10706、`qosd.sh` 995。
- 產物雜湊：
  - `extracted/r.bin`（5,492,736 bytes）MD5 `7f13c71d72011e53cb76b49e4b10bb8a`、SHA-256 `713261a7707d6f44ea9d9acbcf7c75949a170f1640b3d3760a9ce176b1fbbdd7`。
  - `extracted/up.bin`（7,864,320 bytes）MD5 `e7c4a023b99df0adaf8b952aa5bb32aa`、SHA-256 `947d6927a3ad104f17d8261869e167c715ae56514d4618fd8875ce669ed1814f`。
  - `extracted/custom_fixed.seama`（6,869,088 bytes）MD5 `777a3a38f733417acc2dc56155932d0b`、SHA-256 `4928a54aa8524207855b988b3f183d4a11761525e3b40fd6e5b7f4cbffd0a753`。
  - padded mtd1（custom_fixed.seama + `0xFF` 至 `0x780000`）MD5 `8896f3e935b3afbdc0d8b4fbaa457ac2`、SHA-256 `2a897f860d95c12a31ed0446d96f81c10c7cfdbf192d3ae3fc106d3e54b094c5`。
  - `firmware/DIR822C1_FW315WWb02_custom_plain.bin`（6,869,168 bytes）MD5 `389720cc6154e4a2016dff57ae7fb41e`、SHA-256 `16d7e7a9d5d3cdb3bbbc3ab3cf9953d827ab1271129b3a56bc158b8c0ee4561f`。
- 備份：`backup/custom_fixed_v13.seama`、`r_v13.bin`、`up_v13.bin`、`rootfs_nostock_v13.squashfs`、`rootfs.list.v13`、`DIR822C1_FW315WWb02_custom_plain_v13.bin`。

## 六、驗證結果

- `scripts/check_v13.py`：OVERALL PASS（靜態檔案、LikeJ／WPS／QR／QoS 標記、舊網址 404、HNAP 登入、API 認證、status／traffic／block／schedule／time、QoS API 驗證、裝置新增／更新／UTF-8 編碼名稱／純優先權／自動移除、啟用 active=1／停用 active=0、port 23／49152）。
- `scripts/ui_test_v13.py`：UI_OVERALL PASS（Headless Chrome：v7～v12 全部既有功能回歸，加上 QoS 頁面預設值、無效頻寬拒絕、全域設定儲存與狀態顯示、手動新增中文名稱裝置、編輯、刪除、無效 MAC 提示、停用清理、從連線裝置新增與移除、無 JS 例外）。
- 刷機實測：`fwupdater` 約 105.57 秒完成；開機後 `/dev/mtdblock/0` MD5 `7f13c71d72011e53cb76b49e4b10bb8a`、`/dev/mtdblock/1` MD5 `8896f3e935b3afbdc0d8b4fbaa457ac2`，與本機建置產物一致。
- 實機下載限速：對測試主機（`ec:9a:0c:11:fb:7c`／`192.168.0.250`）設定下載 5000 kbps、上傳 2000 kbps、優先權 0，全域啟用上傳 10000／下載 20000 kbps；`eth0` 出現 HTB `1:110`（rate/ceil 5000 Kbit）與 mangle `CLASSIFY --set-class 0001:0110`，實際下載速率約 4.8 Mbps，關閉後規則與 qdisc 全部清除、`/proc/alpha_fast_route` 還原。
- 重開機持久化：啟用 QoS 並保留裝置規則後重新開機，`qosd.sh` 自動還原 TSV／XMLDB 設定（`enabled=1`、`active=1`、裝置規則仍存在），tc HTB 與 iptables mangle 規則自動重新建立；停用後狀態回到 `enabled=0`、`active=0`，無殘留 qdisc／iptables 鏈。
- 監控程式（WPF）`DlinkDir822Provider` 實測：`RouterFeature.Qos` 回報 true；讀取預設 QoS、拒絕無效設定（0 頻寬啟用）、儲存全域設定、新增中文名稱裝置、自動移除規則（0/0/prio 3）皆正常。

## 七、限制與注意事項

- WAN 上傳整形需有預設路由 WAN 介面；目前實測環境 WAN 未接上游，因此上傳限制與上傳 CLASSIFY 鏈尚未以實際外網流量驗證。
- 全域 Wi-Fi／有線預設優先權差異目前只在實際 LAN 埠佇列（`wlan*` 對 `eth*`）的下載路徑生效；上傳路徑因無法由核心取得用戶端對應之無線／有線埠，預設類別使用有線優先權。
- 裝置名稱透過 ASCII URL 編碼儲存與傳輸，確保在舊 MIPS BusyBox awk 環境不被截成 7-bit；直接以未編碼 UTF-8 呼叫路由器 API 仍可能被舊 awk 破壞，請使用網頁介面或監控程式。
- QoS 啟用期間 `alpha_fast_route` 關閉，可能對純路由吞吐有些微影響；停用後會還原。
- 重開機後 WAN 未連線時，上傳設定會保存在 TSV／XMLDB，待 WAN 介面出現後由 `qosd.sh` 每 5 秒重試套用。

## 八、橋接 / AP 模式行為（v21）

- QoS 僅在路由器模式（`/device/layout=router`）套用。橋接 / AP 模式只是 L2 橋接：用戶端流量不經本機 IP 路由與 netfilter（核心亦無 `br_netfilter`），且沒有 WAN 預設路由，因此 HTB 下載／上傳限速與 `CLASSIFY` 優先權都無法正確作用。
- `qosd.sh` 開機時在 XMLDB 請求執行緒之外查詢 `/device/layout`，寫入 `/var/run/likej_qos_layout`；`qosapply.sh` 只讀取此檔（或備援讀取 `/var/run/likej_mode_status`），不在同步 API 路徑呼叫 `xmldbc`，避免單執行緒 XMLDB 死結。
- `qosapply.sh` 簽章加入 `layout`；當 layout 不是 `router` 時一律清除 `LIKEJ_QOS_DL`／`LIKEJ_QOS_UL` mangle 鏈、所有 LAN 埠與舊 WAN 的 tc qdisc，並將 `/proc/alpha_fast_route` 還原為 1；狀態寫入 `active=0`、`wan_dev=-`、`lan_devs=-`、`bridge=1`。
- 使用者在橋接模式仍可檢視或儲存 QoS 設定與裝置規則（與防火牆、連接埠轉送相同，設定會保留）；切回路由器模式重新開機後，`qosd.sh` 依保留的 XMLDB／TSV 設定自動重新套用。
- LikeJ Web UI 的 QoS 頁在橋接模式顯示警告橫幅、狀態摘要標示「橋接模式停用」與介面「不適用（橋接模式）」，儲存按鈕改為「儲存設定（切回路由器後生效）」；「運作模式」頁與切換確認視窗同步註明 QoS 僅路由器模式生效。
- v21 建置產物：`r.bin` MD5 `87b6b281b67a2d2c50a7b3993936ad1d`、`up.bin` MD5 `fbcdcf2f606d88c710007fb16bbc2269`、`custom_fixed.seama` MD5 `9172e06686c841e089a4d39507f59b4f`、`rootfs_nostock.squashfs` MD5 `6a60cb0a6a2c8ab0166f3a7b0135ba77`、明文救援包 MD5 `7d1a31b6593a0dab1a2289074ef59b42`；備份於 `backup/*_v21.*`。
- v21 實機驗證（橋接／AP 與路由器往返，全數 PASS）：路由器模式啟用 QoS（上傳 2000／下載 5000 kbps）→ `active=1`；切橋接重開機約 46 秒後 `active=0`、`bridge=1`，TSV／XMLDB 保留，`alpha_fast_route` 還原為 1，無殘留 tc HTB qdisc 或 `LIKEJ_QOS` mangle 鏈；切回路由器模式重開機後自動還原設定並 `active=1`；關閉 QoS（`settings|0|0|0|1|2`）後切回橋接模式，狀態 `enabled=0`、`active=0`、`bridge=1`，規則清除，裝置維持橋接模式管理位址 `192.168.1.2`。
