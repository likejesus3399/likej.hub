# 指令速查表

## 本機 Python

~~~powershell
# 建置流程
py -3 scripts\prepare_v13_build.py
# 執行 gensquashfs（見 03-rootfs-build.md）
py -3 scripts\pad_v5.py
py -3 scripts\build_mtd1_image.py
py -3 scripts\build_seama.py
py -3 scripts\make_plain.py

# 計算雜湊與預期 mtd1 MD5
py -3 scripts\v4_sums.py
~~~

## 上傳與刷機（CVE）

~~~powershell
# 上傳 firmware.seama 與 doflash.sh 到路由器
py -3 'C:\Users\likejesus\AppData\Local\Temp\opencode\dlink\dlink_run.py' --script 'G:\impl\likej.hub\dir822-work\extracted\up_vN.sh' --serve-dir 'G:\impl\likej.hub\dir822-work\extracted' --timeout 25 --chunks 12

# 啟動 detached 背景刷機
py -3 'C:\Users\likejesus\AppData\Local\Temp\opencode\dlink\dlink_run.py' --cmd "(sh /var/run/doflash.sh > /var/run/flash.log 2>&1 < /dev/null &); echo LAUNCHED" --timeout 8 --chunks 2

# 等待 135 秒後讀 log
py -3 'C:\Users\likejesus\AppData\Local\Temp\opencode\dlink\dlink_run.py' --cmd "cat /var/run/flash.log" --timeout 30 --chunks 16

# 重開機（使用 /bin/reboot；直接執行 reboot 可能因 PATH 找不到而不會重開）
py -3 'C:\Users\likejesus\AppData\Local\Temp\opencode\dlink\dlink_run.py' --cmd "(/bin/reboot >/dev/null 2>&1 &); echo REBOOTING" --timeout 8 --chunks 2

# 清除測試部署
py -3 'C:\Users\likejesus\AppData\Local\Temp\opencode\dlink\dlink_run.py' --cmd "rm -rf /var/htdocs/web/likejtest; echo CLEANED" --timeout 15 --chunks 4
~~~

## 驗證

~~~powershell
python -m py_compile scripts\check_v5_quick.py  # 或直接執行
py -3 scripts\check_v13.py
py -3 scripts\ui_test_v13.py
py -3 scripts\check_v12.py  # v12 歷史回歸
py -3 scripts\ui_test_v12.py
py -3 scripts\live_v11_test.py
py -3 scripts\ui_wan_live_v11.py
py -3 scripts\hnap_get.py GetDeviceSettings
py -3 scripts\router_exec.py "iwconfig wlan1" "iwconfig wlan0" "/usr/sbin/openssl md5 /dev/mtdblock/0" "/usr/sbin/openssl md5 /dev/mtdblock/1"

node --check nexus\app.js  # 原始碼目錄仍為 dir822-work\nexus；rootfs 部署路徑為 likej
~~~

## 路由器端檢查（透過 router_exec.py 或 CVE，不用於刷機）

~~~sh
/usr/sbin/openssl md5 /dev/mtdblock/0
/usr/sbin/openssl md5 /dev/mtdblock/1
iwconfig wlan1
iwconfig wlan0
ps | grep hostapd
ps | grep httpd
ps | grep dnsmasq
cat /proc/net/ip_conntrack
awk '{print}' /proc/net/ip_conntrack
~~~

## 重要本機路徑

- 工作目錄：<code>G:\impl\likej.hub\dir822-work</code>
- CVE 工具：<code>C:\Users\likejesus\AppData\Local\Temp\opencode\dlink\dlink_run.py</code>
- 暫存目錄：<code>C:\Users\likejesus\AppData\Local\Temp\opencode</code>
- rootfs 輸出：<code>extracted\rootfs_nostock.squashfs</code>、<code>extracted\r.bin</code>
- mtd1 封裝：<code>extracted\up.bin</code>、<code>extracted\custom_fixed.seama</code>
- 救援包：<code>firmware\DIR822C1_FW315WWb02_custom_plain.bin</code>
