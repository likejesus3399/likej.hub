# 驗證清單與排錯

## 每次刷機後的標準驗證

### 1. HTTP 與頁面

- <code>/</code>、<code>/info/Login.html</code>、<code>/info/MobileLogin.html</code>：HTTP 200、610 bytes、內容含 <code>/likej/login.htm</code> 導向
- <code>/likej/login.htm</code> 與 <code>/docs/likej/login.htm</code>：HTTP 200（11286 bytes）、UTF-8 中文經文存在、英文完整存在、<code>login-verse hero-verse</code> 存在、十字架 SVG path 存在、LikeJ 品牌存在、無舊 <code>NEXUS</code>
- <code>/likej/index.htm</code>：HTTP 200（3813 bytes）、十字架 path 存在、LikeJ 品牌存在、含 <code>qrcode.js</code>、無舊 <code>NEXUS</code>
- <code>/likej/styles.css</code>：HTTP 200（40487 bytes）、新的規則存在（v5 的 <code>.login-hero .login-verse</code>、v6 的 <code>.traffic-card</code>、WPS 卡片樣式、v12 的 <code>.wifi-qr-grid</code> 等）
- <code>/likej/app.js</code>：HTTP 200（v13 206386 bytes）、含 <code>wps-pair</code>／<code>confirm-wps</code>／<code>SetTriggerWPS</code>／<code>GetWPSStatus</code>／<code>wifiQrPayload</code>／<code>renderWifiQrCard</code>／<code>LIKEJ_BLOCK</code>，以及 QoS 的 <code>mbpsToKbps</code>／<code>parseQosStatus</code>／<code>qosDecodeName</code>／<code>applyDeviceLimit</code>／<code>removeDeviceLimit</code>／<code>apiCall('qos'</code>／<code>qosErrorText</code> 等字樣
- <code>/likej/qrcode.js</code> 與 <code>/docs/likej/qrcode.js</code>：HTTP 200（56694 bytes）
- <code>/likej/qosctl.sh</code>（9394 bytes）、<code>/likej/qosapply.sh</code>（10706 bytes）、<code>/likej/qosd.sh</code>（995 bytes）：HTTP 200 且可執行（<code>0775</code>）
- 舊網址 <code>/nexus/login.htm</code>、<code>/nexus/index.htm</code>、<code>/nexus/app.js</code>、<code>/nexus/api.php</code>、<code>/WiFi.html</code>、<code>/Admin.html</code>、<code>/css/style.css</code>、<code>/js/libajax.js</code>：全部 404

### 2. HNAP 與 API

- <code>py -3 scripts/hnap_get.py GetDeviceSettings</code>：Result OK、Model DIR-822、Hardware C1
- 未登入 <code>/likej/api.php?action=status</code>：回 <code>error=unauthorized</code>
- 登入後 <code>/likej/api.php?action=status</code>：正常輸出 uptime/loadavg/net 等
- 登入後 <code>/likej/api.php?action=traffic</code>：200、回傳 conntrack 記錄（數 KB）
- 登入後 <code>/likej/api.php?action=qos&amp;target=status</code>：200，含 <code>enabled=</code>／<code>up_kbps=</code>／<code>down_kbps=</code>／<code>wifi_priority=</code>／<code>lan_priority=</code>／<code>active=</code>／<code>DONE</code>
- QoS API 驗證：無效頻寬／優先權／MAC 回 <code>error=invalid_*</code>；新增、更新、純優先權、自動移除裝置（down=0、up=0、prio=3）；裝置名稱以 URL 編碼（如 <code>%E6%B8%AC%E8%A9%A6</code>）儲存與還原；啟用後 <code>active=1</code>，停用後 <code>active=0</code> 且清除 tc／iptables 規則
- ping、dns、wifi_restart、dns_restart 各測一次

### 3. 服務與網路

- telnet 192.168.0.1:23 可登入 root，執行 <code>iwconfig wlan1</code> 顯示 SSID <code>dlink-064C</code>，<code>iwconfig wlan0</code> 顯示 <code>dlink-064C-5GHz</code>
- <code>ps | grep hostapd</code> 有 hostapd；httpd、dnsmasq 正常
- CVE port 49152 可連線

### 4. 雜湊

透過 telnet 檢查：

~~~sh
/usr/sbin/openssl md5 /dev/mtdblock/0
/usr/sbin/openssl md5 /dev/mtdblock/1
ls -l /var/htdocs/web/likej/login.htm
ls -l /var/htdocs/web/likej/api.php /var/htdocs/web/likej/app.js
~~~

預期：

- mtd0 MD5 = 本機最新 <code>extracted/r.bin</code> MD5（v13：<code>7f13c71d72011e53cb76b49e4b10bb8a</code>）
- mtd1 MD5 = <code>md5(custom_fixed.seama + FF padding 到 0x780000)</code>（v13：<code>8896f3e935b3afbdc0d8b4fbaa457ac2</code>）
- 檔案大小與專案正式檔一致（v13：login.htm 11286、index.htm 3813、app.js 206386、qrcode.js 56694、api.php 3270、api.sh 5502、styles.css 40487、qosctl.sh 9394、qosapply.sh 10706、qosd.sh 995；原始碼目錄沿用 <code>nexus/</code>）
- <code>/var/htdocs/web/likej</code> 為指向 <code>/htdocs/web/likej</code> 的 symlink；<code>blockd.sh</code> 執行 <code>/htdocs/web/likej/blockd.sh</code>

### 5. 進階 UI 測試（headless Chrome）

階段部署或正式版都可測：

~~~powershell
chrome.exe --headless=new --disable-gpu --no-sandbox --virtual-time-budget=12000 --dump-dom http://192.168.0.1/docs/likejtest/test_traffic.htm --user-data-dir=C:\Users\likejesus\AppData\Local\Temp\opencode\chrometest
~~~

檢查 DOM 是否渲染出標題、表格、流量列與 SVG。

## 常見問題排錯

### 刷機後網頁還是舊版

- fwupdater 只寫 mtd1，不會自動重開機
- 請確認已送 reboot，等 55–70 秒再驗證
- 瀏覽器可能快取，按 Ctrl+F5

### flash.log 出現 FWRC=1 / unable to read SEAMA header

- 這是原廠 fwupdater 的讀回檢查怪癖，不代表寫入失敗
- 關鍵是 log 中寫入後的 <code>/dev/mtdblock/1</code> MD5 等於預期，且有 DONE

### cmp 回 EOF / CMPRC=1

- 因為 /dev/mtdblock/1 是 0x780000 bytes 而 SEAMA 只有 0x68d060 bytes，尾端 0xFF padding，屬正常

### 刷機過程中 HTTP / CVE 無回應

- 寫入期間服務可能短暫受影響，等待即可，不要重複啟動刷機
- 完成後再重開機，避免從執行中的舊 rootfs 再觸發一次寫入

### 登入頁顯示亂碼或舊經文

- 確認 login.htm 以 UTF-8 無 BOM 儲存、HTML 宣告 charset utf-8
- 用 <code>.encode('utf-8') in r.content</code> 驗證實機 bytes，不要只看 <code>r.text</code>
- 確認已把 17 個正式檔同步進 rootfs 再重建，勿直接改 extracted 內副本而忘記原始碼目錄 <code>nexus/</code> 原檔

### /docs/likej/ 404（或舊 /nexus/ 404）

- 確認 <code>S20likej.sh</code> 在 rootfs 且 <code>/etc/init0.d</code> 有執行權限
- 確認 <code>/htdocs/web/likej</code> 實體目錄存在，且開機建立了 <code>/var/htdocs/web/likej</code> symlink
- 檢查 /docs symlink 指向

### 舊網址仍可打開

- 表示舊靜態 UI 檔案仍被包進 rootfs，或在建置時又複製回去
- 清除舊 HTML/css/image/js 後重建，只保留必要後端與 js/localization 空目錄

### 手機版看不到經文

- 早期 CSS 在 @media (max-width: 1020px) 把 .login-hero 設為 display:none
- v4 起已改成 display:flex 顯示，並有各自字體縮放規則；避免後續覆蓋規則又把 hero 隱藏

### 裝置流量監控沒有數字或只有 0

- 確認目前頁面是「連線裝置」且分頁可見
- 確認 api.php traffic 回傳非空；若 WAN 未連，只有 LAN 流量可看，可能出現 0 速率
- 確認 parseConntrack 有做 use=N 邊界補換行；否則多筆記錄黏在一起會解析成 1 筆或失敗
- 確認用戶端 IP 在 state.clients 內，且 tuple 方向歸因正確

### 修改 rootfs 後開機異常 / 時間錯誤

- 檢查 gensquashfs 是否使用 <code>SOURCE_DATE_EPOCH=1571907488</code>、<code>-c lzma -b 131072</code>
- 不要更動 r.bin 的 0x53d000 長度與 mtd1 0x150060 放置偏移
- 確認備份可用，必要時用舊 SEAMA 或明文救援包復原

### Emergency 救援失敗

- 確認上傳的是明文 wrapper（<code>dec_b02.bin</code> 或最新 <code>custom_plain.bin</code>），不是官方加密 .bin，也不是早期過期的 custom.bin

## 回報前快速檢查腳本

- <code>scripts/check_v13.py</code>：v13 完整靜態／API／埠檢查（LikeJ、WPS、Wi-Fi QR 與 QoS 後端標記、QoS API 驗證與裝置 CRUD、舊網址 404、封鎖與排程）
- <code>scripts/ui_test_v13.py</code>：v13 Headless Chrome UI、WPS／Wi-Fi QR／QoS 頁與裝置限速新增編輯刪除測試
- <code>scripts/check_v12.py</code>／<code>ui_test_v12.py</code>：v12 歷史版本檢查（回歸保留）
- <code>scripts/check_v11.py</code>／<code>ui_test_v11.py</code>：v11 歷史版本檢查（回歸保留）
- <code>scripts/live_v11_test.py</code>：v11 實機排程／封鎖／重開機持久化驗證
- <code>scripts/ui_wan_live_v11.py</code>：v11 實機 DHCP WAN 強制換 IP UI 驗證
- <code>scripts/check_v5_quick.py</code>：v5 版本檢查範本（歷史）
- <code>scripts/check_v2.py</code>：基本首頁/redirect/port 檢查
- <code>scripts/check_verse_live.py</code>：經文 bytes 檢查
- <code>scripts/hnap_get.py</code>：HNAP GetDeviceSettings
- <code>scripts/router_exec.py</code>：telnet 執行檢查指令（勿用於刷機）
