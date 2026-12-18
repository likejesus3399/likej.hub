# 硬體與 Flash 佈局

## 平台

- 型號：D-Link DIR-822 C1
- 平台字串：RTL8197D（見登入頁 metrics 與原廠系統）
- 原廠韌體：3.15B02（下載原廠檔 <code>DIR-822_REVC_FIRMWARE_v3.15B02.zip</code>、<code>dec_b02.bin</code>，並另存 3.15B03 hotfix 作參考）
- 無線：2.4G wlan1、5G wlan0；測試 SSID 為 <code>dlink-064C</code> 與 <code>dlink-064C-5GHz</code>
- Flash 容量：8MiB（8,388,608 bytes）

## 觀測到的 Flash 位置

以下由 <code>backup/dir822-full-flash-8MB.bin</code> 分析所得：

| 項目 | 完整 Flash 偏移 | 長度 | 說明 |
|---|---:|---:|---|
| mtd1  Firmware 分割 | <code>0x50000</code> | <code>0x780000</code> | 7,864,320 bytes；up.bin 完整內容 |
| SEAMA 容器 | mtd1 內偏移 0 | <code>0x68d060</code> | 6,869,088 bytes；custom_fixed.seama 長度 |
| 根檔案系統 rootfs | 完整 Flash <code>0x1a0060</code>；mtd1 相對 <code>0x150060</code> | <code>0x53d000</code> | 5,492,736 bytes；squashfs lzma |
| mtd0 檢視 | <code>0x1a0060</code> | <code>0x53d000</code> | <code>/dev/mtdblock/0</code> 的 MD5 等於 r.bin MD5 |

補充：

- SEAMA header：magic <code>5ea3a417</code>、meta_len <code>0x24</code>、payload_len <code>0x68d020</code>，結尾 <code>0x68d060</code>。
- SEAMA header 偏移 <code>0x0c..0x1b</code>（16 bytes）為 payload MD5，封裝時需重算。
- rootfs 在 r.bin / mtd0 開頭為 <code>hsqs</code>（squashfs little-endian magic）。
- mtd1 寫入以 SEAMA 開頭；fwupdater 會把 <code>/var/firmware.seama</code> 寫入 <code>/dev/mtdblock/1</code> 並花約 104–106 秒。

## 檢查目前 partition 與 MD5

透過 root telnet（<code>scripts/router_exec.py</code>）：

~~~sh
/usr/sbin/openssl md5 /dev/mtdblock/0
/usr/sbin/openssl md5 /dev/mtdblock/1
ls -l /var/htdocs/web/likej/login.htm
~~~

比對原則：

- <code>/dev/mtdblock/0</code> MD5 應等於本機 <code>extracted/r.bin</code>
- <code>/dev/mtdblock/1</code> MD5 應等於 <code>custom_fixed.seama</code> 尾端補 <code>0xFF</code> 至 <code>0x780000</code> 的 MD5
- 實測刷完後 mtd1 長度視野為 0x780000，尾端 <code>0xFF</code> padding 與原廠一致

## 版本紀錄（重要雜湊）

| 版本 | rootfs r.bin MD5 | mtd1 MD5 | 重點 |
|---|---|---|---|
| v3 | <code>882c476dd4d5309e7e466cb68f921e0d</code> | <code>3ed1b9eb1fdba51b9932b2a9bae2b8c4</code> | 登入頁中英文約翰福音 3:16 |
| v4 | <code>5e2d22a276b47831b2bbc4ef876b15d5</code> | <code>76d46b46edf3db45e83f78af7618684d</code> | 左側經文主視覺、移除舊 NEXUS 品牌（v11 改為 LikeJ） |
| v5 | <code>7e26a21c6b2692f729024fcf2112e274</code> | <code>443cedfe24d50d0edff3a046e2ab47b2</code> | 十字架 Logo、持久化上線 |
| v6 | 建置後另行記錄 | 建置後另行記錄 | 裝置流量監控（conntrack） |
| v11 | <code>22db295bd2a709dc4904bf03b96d7076</code> | <code>9de6b27ced9126929d7aa4a3816ff6fe</code> | LikeJ 完整改名、WPS PBC 快速配對 |
| v12 | <code>799b4fc213a653a2f68a920a6ed6f958</code> | <code>2fbf81ac30cd6cf89c5a882ae6c9d4a4</code> | 管理介面 Wi-Fi QR Code 掃碼連線 |
| v13 | <code>7f13c71d72011e53cb76b49e4b10bb8a</code> | <code>8896f3e935b3afbdc0d8b4fbaa457ac2</code> | 每裝置 QoS 流量限制與優先權 |

> 雜湊只是該次建置的驗證值；只要 rootfs 或檔案內容改變，數值就會改變。
