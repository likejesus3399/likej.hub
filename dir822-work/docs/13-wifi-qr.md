# v12：LikeJ 管理介面 Wi-Fi 掃碼連線（QR Code）

v12 以 v11 為基礎，在「Wi-Fi 設定」頁最上方新增「Wi-Fi 掃碼連線」卡片，讓手機相機或 Google Lens 直接掃描 QR Code 連上 2.4 GHz／5 GHz Wi-Fi，不需手動輸入密碼。同時保留 v11 全部功能（LikeJ 完整改名與舊網址 404、登入頁經文與十字架、WPS PBC 快速配對、每週排程封鎖、暫時限時封鎖、強制更換外網 IP、root telnet、Wi-Fi、HNAP、設定備份、重開機持久化）。

## 一、使用方式

1. 登入 LikeJ 管理介面，進入「Wi-Fi」頁。
2. 最上方卡片的「5 GHz」與「2.4 GHz」面板各自顯示目前 SSID、加密狀態與 QR Code。
3. 手機（例如 Pixel 8a）開啟相機或 Google Lens 掃描 QR Code，確認加入網路即可連線，不需輸入密碼。
4. 修改 SSID、密碼或加密設定並儲存後，重新載入 Wi-Fi 頁就會依最新設定重新產生 QR Code。

### 顯示狀態

- 正常 WPA2：白色卡片內顯示 QR Code、SSID 與「WPA2 加密」標籤。
- 開放網路（安全性停用或類型 NONE／OPEN）：QR Code 使用 <code>WIFI:T:nopass;S:&lt;SSID&gt;;;</code>，標籤為「開放網路」。
- 頻段停用：顯示「已停用」與「此頻段目前未啟用」，不產生可掃描 QR。
- 未設定 SSID 或 WPA 密碼：顯示對應繁體中文提示，不產生無效 QR。
- 卡片下方固定提示「QR Code 內含目前 Wi-Fi 密碼；更換 SSID 或密碼後會自動更新。請勿將畫面公開分享。」

## 二、QR Code 技術實作

- 前端套件：<code>nexus/qrcode.js</code>（qrcode-generator 1.4.4，Kazuhiko Arase，MIT，56,694 bytes），內嵌於韌體，不連任何外部服務。
- 載入順序：<code>index.htm</code>／<code>index.html</code> 先載入 <code>AES.js</code>，再載入 <code>qrcode.js</code>，最後載入 <code>app.js</code>。
- <code>app.js</code> 新增 <code>wifiQrEscape</code>、<code>wifiQrPayload</code>、<code>wifiQrSvg</code>、<code>wifiQrPanel</code>、<code>renderWifiQrCard</code>：
  - 資料來源為 <code>loadWifi()</code> 由 HNAP 取得的 <code>state.wifi.r24</code>／<code>state.wifi.r5</code> 的 <code>radio.ssid</code>、<code>radio.enabled</code>、<code>sec.type</code>、<code>sec.enabled</code>、<code>sec.key</code>。
  - 標準 Wi-Fi QR payload：<code>WIFI:T:WPA;S:&lt;SSID&gt;;P:&lt;password&gt;;;</code>；開放網路為 <code>WIFI:T:nopass;S:&lt;SSID&gt;;;</code>。
  - SSID／密碼中的 <code>\ ; , : "</code> 以反斜線跳脫。
  - 以 qrcode-generator 的 <code>createSvgTag({ cellSize: 8, margin: 32, scalable: true })</code> 產生 SVG（含 viewBox 與白色 quiet zone），直接內嵌於頁面，離線可用。
- 樣式：<code>styles.css</code> 新增 <code>.wifi-qr-card</code>、<code>.wifi-qr-grid</code>、<code>.wifi-qr-panel</code>、<code>.wifi-qr-code</code>、<code>.wifi-qr-ssid</code> 等；窄螢幕小於 720px 時改單欄。
- 原始碼目錄仍沿用 <code>dir822-work/nexus/</code>；部署至 rootfs 的 <code>/htdocs/web/likej/</code>。正式檔共 14 個，<code>rootfs.list</code> 新增 <code>qrcode.js</code> 項目。

## 三、限制與安全提醒

- 手機相機掃描 Wi-Fi QR 屬系統功能，不需要路由器端 Wi-Fi 套件支援；比 WPS 更適合不支援 WPS 的 Pixel 8a。
- 若手機已儲存過同 SSID 但密碼不同的舊設定，掃碼後可能仍連不上，請在手機「忘記此網路」後再掃一次。
- 若 SSID 為隱藏（不廣播），目前 QR 未加入 <code>H:true</code>，且部分手機系統不支援掃 QR 加入隱藏網路；可改由系統 Wi-Fi 設定手動加入。
- 畫面會顯示目前 Wi-Fi 密碼對應的 QR；勿在公共場合或螢幕分享時公開。
- 不同手機系統對 <code>WIFI:</code> QR 格式支援略有差異；已以標準格式與實際 Pixel 8a 掃碼驗證。
- 本機暫存 QR 圖檔（<code>dir822-work/wifi-qr/</code>）僅供離線掃描，已由 <code>.git/info/exclude</code> 排除，不提交、也不打包進韌體。

## 四、v12 建置與雜湊

- 建置：<code>scripts/prepare_v12_build.py</code> 同步 14 個正式檔至 <code>extracted/rootfs/htdocs/web/likej/</code>，並驗證 <code>rootfs.list</code> 的 likej/qrcode.js 項目；以 <code>SOURCE_DATE_EPOCH=1571907488</code>、gensquashfs <code>-f -q -c lzma -b 131072</code> 產生 squashfs，再執行 <code>pad_v5.py</code>、<code>build_mtd1_image.py</code>、<code>build_seama.py</code>、<code>make_plain.py</code>。
- 正式檔案大小：<code>app.js</code> 197640、<code>qrcode.js</code> 56694、<code>login.htm</code>／<code>login.html</code> 11286、<code>index.htm</code>／<code>index.html</code> 3813、<code>styles.css</code> 40487、<code>hmac_md5.js</code> 4682、<code>AES.js</code> 4057、<code>api.php</code> 3010、<code>api.sh</code> 5342、<code>blockctl.sh</code> 2531、<code>blockd.sh</code> 9722、<code>schedctl.sh</code> 3842。
- <code>extracted/r.bin</code>：5,492,736 bytes（<code>0x53d000</code>），MD5 <code>799b4fc213a653a2f68a920a6ed6f958</code>。
- <code>extracted/up.bin</code>：7,864,320 bytes（<code>0x780000</code>），SHA-256 <code>782299e8cf3e124f1b805185401945bfc878be970f5956eb4554517e508b4737</code>。
- <code>extracted/custom_fixed.seama</code>：6,869,088 bytes（<code>0x68d060</code>），MD5 <code>cfe0151bdd6dc9bf9b64ab65a8ffa57b</code>、SHA-256 <code>a9ae59bf40307196a9a48f87daf04a3b27453a232201d4582dd91fedf7c6fcb6</code>。
- 寫入 mtd1 後預期 MD5（SEAMA 後補 <code>0xFF</code> 至 <code>0x780000</code>）：<code>2fbf81ac30cd6cf89c5a882ae6c9d4a4</code>。
- 明文救援包 <code>firmware/DIR822C1_FW315WWb02_custom_plain.bin</code> SHA-256：<code>e4c5b812e7b0e840a52d2745a9b370d75d6f7ee8830ab698ae0957e26d56f552</code>。
- 刷入 v12 並以 <code>/bin/reboot</code> 重開機後實機 MD5：mtd0 <code>799b4fc213a653a2f68a920a6ed6f958</code>、mtd1 <code>2fbf81ac30cd6cf89c5a882ae6c9d4a4</code>；mtd0 與本機 r.bin 一致。
- 備份：<code>backup/custom_fixed_v12.seama</code>、<code>r_v12.bin</code>、<code>up_v12.bin</code>、<code>rootfs_nostock_v12.squashfs</code>、<code>rootfs.list.v12</code>、<code>DIR822C1_FW315WWb02_custom_plain_v12.bin</code>。

## 五、驗證結果

- <code>scripts/check_v12.py</code>：OVERALL PASS。包含 LikeJ 與舊網址 404、<code>index.htm</code> 3813 bytes 含 qrcode.js、<code>styles.css</code> 40487 bytes 含 <code>.wifi-qr-grid</code>、<code>app.js</code> 197640 bytes 含 <code>wifiQrPayload</code>／<code>renderWifiQrCard</code> 與繁體中文 QR 標題、<code>qrcode.js</code> 56694 bytes 可取得、HNAP 登入、API 認證／status／traffic／block／schedule／time／sync_time、封鎖與排程 API、port 23／49152。
- <code>scripts/ui_test_v12.py</code>：UI_OVERALL PASS（Headless Chrome）。除保留 v11 全部封鎖／排程／WAN／WPS 測試外，新增檢查 Wi-Fi 頁 QR 卡片可見、兩個面板與兩個 SVG 存在、SSID 與狀態文字正確、每個面板的 SVG path 與目前 HNAP 設定的 SSID／WPA2 密碼所產生之預期 QR 完全一致、qrcode 全域函式存在，且無 JS 例外。
- 實機：刷入 v12 後 mtd0／mtd1 MD5 與建置值一致，<code>/htdocs/web/likej/qrcode.js</code> 與 <code>/var/htdocs/web/likej/qrcode.js</code> 為 56694 bytes，<code>blockd.sh</code>／hostapd／httpd 正常，無殘留 WPS <code>wpatalk</code>，無封鎖或排程殘留。

## 六、與 v11 的差異

- 新增 <code>qrcode.js</code> 正式檔。
- <code>index.htm</code>／<code>index.html</code> 增加 <code>&lt;script src="qrcode.js"&gt;&lt;/script&gt;</code>。
- <code>app.js</code> 新增 Wi-Fi QR 產生與渲染。
- <code>styles.css</code> 新增 QR 卡片樣式。
- 其餘 v11 功能、URL、品牌、HNAP／API、持久化與 WPS 行為不變。
