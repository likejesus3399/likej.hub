# 韌體封裝與刷機流程

## 1. 組出 mtd1 映像 up.bin

<code>scripts/build_mtd1_image.py</code> 邏輯：

- 讀 <code>backup/dir822-full-flash-8MB.bin</code>
- 取 mtd1 區段 <code>full[0x50000:0x7d0000]</code>（0x780000）
- 把 rootfs 放到 mtd1 相對偏移 <code>0x150060</code>（即完整 flash 0x1a0060）
- 寫出 <code>extracted/up.bin</code>
- 斷言 mtd1[0x150060:0x150064] == <code>hsqs</code>，且差異只在 rootfs 區段內

## 2. 產生 SEAMA

<code>scripts/build_seama.py</code> 邏輯：

- 讀 up.bin，解析 header：magic <code>5ea3a417</code>、meta_len <code>0x24</code>、payload_len <code>0x68d020</code>，結尾 <code>0x68d060</code>
- 取 payload = <code>up[0x40:0x68d060]</code>（header 0x40 之後）
- 重算 MD5 放入 header[0x0c:0x1c]
- 寫出 <code>extracted/custom_fixed.seama</code>（0x68d060 bytes）
- 同時抽出原始 <code>extracted/orig_fixed.seama</code>

## 3. 產生明文救援包

執行 <code>py -3 scripts/make_plain.py</code>，產生 <code>firmware/DIR822C1_FW315WWb02_custom_plain.bin</code>。

## 4. 計算預期 MD5

- rootfs：<code>r.bin</code> MD5
- mtd1 寫入後：<code>md5(custom_fixed.seama + b'\xff' * (0x780000 - len(seama)))</code>
- 找出目前 mtd1 舊 MD5、燒錄後預期新 MD5，方便 flash.log 驗證

## 5. 透過本機 HTTP 伺服器 + telnet detached 刷機（v16–v19 實測）

> 絕對不要用 telnet session 前景刷機；連線中斷會中止寫入。v16–v19 成功方式：在 PC 啟動本機 HTTP 伺服器（192.168.0.250:8000）供路由器 wget 下載 firmware 與 flash script，再由 telnet 以 detached 子程序啟動刷機。

### 5.1 啟動本機 HTTP 伺服器

Python <code>ThreadingHTTPServer(('0.0.0.0', 8000), SimpleHTTPRequestHandler)</code> 提供 <code>extracted/custom_fixed.seama</code> 與 <code>flash_body_v4.sh</code>；路由器需可連到 PC 的 <code>192.168.0.250:8000</code>（PC USB NIC 固定 192.168.0.250/24；Windows 防火牆需允許區網 8000 連線）。可參考臨時腳本 <code>C:\Users\likejesus\AppData\Local\Temp\opencode\dlink\run_flash_v19.py</code>（依裝置目前 IP 調整 telnet host 與 firmware URL）。

### 5.2 上傳韌體與腳本並驗證 MD5

telnet 登入後執行：

~~~sh
rm -f /var/firmware.seama /var/run/doflash.sh /var/run/flash.log
wget -O /var/firmware.seama http://192.168.0.250:8000/custom_fixed.seama
wget -O /var/run/doflash.sh http://192.168.0.250:8000/flash_body_v4.sh
ls -l /var/firmware.seama /var/run/doflash.sh
/usr/sbin/openssl md5 /var/firmware.seama
~~~

確認 <code>/var/firmware.seama</code> MD5 等於本機 <code>custom_fixed.seama</code>。

### 5.3 啟動 detached 刷機

<code>flash_body_v4.sh</code> 必須以數值 trap 開頭，否則 SSH/telnet 連線中斷時腳本會被 SIGHUP 殺掉：

~~~sh
trap '' 1 2 15
echo START
/usr/sbin/openssl md5 /var/firmware.seama
/usr/sbin/openssl md5 /dev/mtdblock/1
/usr/sbin/fwupdater -i /var/firmware.seama -t FIRMWARE
echo FWRC=$?
sleep 2
/usr/sbin/openssl md5 /dev/mtdblock/1
/usr/bin/cmp /dev/mtdblock/1 /var/firmware.seama
echo CMPRC=$?
sync
echo DONE
~~~

啟動 detached 子程序（不要前景執行）：

~~~sh
(sh /var/run/doflash.sh > /var/run/flash.log 2>&1 < /dev/null &)
echo LAUNCHED
~~~

等待約 135–145 秒後讀取 <code>/var/run/flash.log</code> 與 <code>/usr/sbin/openssl md5 /dev/mtdblock/1</code>：

- 預期看到 <code>FWUPDATER: about to write 6869088 bytes ...</code> 與 <code>cost 約 104–106 seconds</code>
- <code>fwupdate: unable to read SEAMA header!</code>／<code>FWRC=1</code> 為尾端 0xff padding 的已知現象，不代表寫入失敗
- <code>cmp: EOF on /var/firmware.seama</code>／<code>CMPRC=1</code> 可忽略
- <code>sync: not found</code> 為此韌體缺 applet，無害
- 最後必須有 <code>DONE</code>，且 mtdblock/1 MD5 等於本機預期值

### 5.4 重開機並驗證

telnet 執行 <code>/sbin/reboot</code> 後請讓連線維持約 5 秒再關閉（只送命令立刻斷線有時不會重開）。等待裝置重新啟動（實測橋接約 35–50 秒、路由器約 75–110 秒），確認 telnet／HTTP 與 LikeJ 狀態：

~~~sh
/usr/sbin/openssl md5 /etc/scripts/likej_mode.sh
cat /var/run/likej_mode_status
~~~

## 6. 為什麼不能用 telnet 直接刷

- telnet 前景執行 <code>fwupdater</code> 時，工具連線若逾時或結束，shell 中斷可能讓寫入未完成
- 先前曾因而開機掉入 emergency mode，最後靠明文 wrapper 救回
- 以 <code>(... &amp;)</code> detached 子程序啟動，並在腳本開頭加 <code>trap '' 1 2 15</code>；寫入過程獨立於 telnet 連線，可安全等待
