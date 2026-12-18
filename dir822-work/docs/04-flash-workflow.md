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

## 5. 透過 CVE 上傳與 detached 刷機

> 絕對不要用 telnet session 直接刷機；連線中斷會中止寫入，先前曾因此進入 emergency mode。

<code>dlink_run.py</code> 位置：

<code>C:\Users\likejesus\AppData\Local\Temp\opencode\dlink\dlink_run.py</code>

### 5.1 上傳檔案與腳本

建立 <code>extracted/up_vN.sh</code>：

~~~sh
echo UPLOAD_START
rm -f /var/firmware.seama
wget -q -O /var/firmware.seama http://192.168.0.250:8000/F/custom_fixed.seama
wget -q -O /var/run/doflash.sh http://192.168.0.250:8000/F/flash_body_v2.sh
ls -l /var/firmware.seama /var/run/doflash.sh
/usr/sbin/openssl md5 /var/firmware.seama
echo UPLOAD_END
~~~

執行：

~~~powershell
py -3 'C:\Users\likejesus\AppData\Local\Temp\opencode\dlink\dlink_run.py' --script 'G:\impl\likej.hub\dir822-work\extracted\up_vN.sh' --serve-dir 'G:\impl\likej.hub\dir822-work\extracted' --timeout 25 --chunks 12
~~~

確認路由器 <code>/var/firmware.seama</code> 的 MD5 等於本機 <code>custom_fixed.seama</code>。

### 5.2 啟動 detached 背景刷機

~~~powershell
py -3 'C:\Users\likejesus\AppData\Local\Temp\opencode\dlink\dlink_run.py' --cmd "(sh /var/run/doflash.sh > /var/run/flash.log 2>&1 < /dev/null &); echo LAUNCHED" --timeout 8 --chunks 2
~~~

看到 LAUNCHED 後等待約 135–140 秒（fwupdater 實測約 104–106 秒 + 檢查）。

<code>flash_body_v2.sh</code> 內容：

~~~sh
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

### 5.3 讀取 flash.log

~~~powershell
py -3 'C:\Users\likejesus\AppData\Local\Temp\opencode\dlink\dlink_run.py' --cmd "cat /var/run/flash.log" --timeout 30 --chunks 16
~~~

預期會看到：

- START
- firmware.seama MD5 與本機一致
- 舊的 mtdblock/1 MD5
- FWUPDATER: about to write 6869088 bytes data to /dev/mtdblock/1
- FWUPDATER: cost 約 104–106 seconds
- 可能出現 <code>fwupdate: unable to read SEAMA header!</code> 與 FWRC=1：這是原廠 fwupdater 讀回檢查的已知怪癖，不代表寫入失敗
- 檢查寫入後 mtdblock/1 MD5 應等於預期值
- cmp 可能出現 EOF on /var/firmware.seama（因 mtd1 0x780000 大於 SEAMA 0x68d060），CMPRC=1 可忽略
- 最後必須有 DONE

刷完後 fwupdater 不會自動重開機，UI 暫時仍是舊版本（rootfs 已改變但執行中掛載未更新）。

### 5.4 重開機

~~~powershell
py -3 'C:\Users\likejesus\AppData\Local\Temp\opencode\dlink\dlink_run.py' --cmd "(/bin/reboot >/dev/null 2>&1 &); echo REBOOTING" --timeout 8 --chunks 2
~~~

CVE 連線可能回報 <code>[TIMEOUT waiting for DONE]</code>，屬正常。若使用 <code>reboot</code> 後程序仍存活且 uptime 未歸零，代表 PATH 找不到指令；請改用 <code>/bin/reboot</code>（腳本內容為寫入 <code>/proc/system_reset</code>）。等待約 55–70 秒後驗證新版本。

## 6. 為什麼不能用 telnet 直接刷

- telnet 前景執行 <code>fwupdater</code> 時，工具連線若逾時或結束，shell 中斷可能讓寫入未完成
- 先前曾因而開機掉入 emergency mode，最後靠明文 wrapper 救回
- CVE 啟動 <code>(... &amp;)</code> detached 子程序，寫入過程獨立於 CVE 連線，可安全等待
