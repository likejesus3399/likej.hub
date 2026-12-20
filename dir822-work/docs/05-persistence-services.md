# 開機持久化與服務

## 持久化原則

DIR-822 執行時期的 <code>/var</code>、<code>/tmp</code> 多為記憶體檔案系統，重開機會消失；所有需要保留的檔案必須進到 squashfs rootfs（<code>/htdocs</code>、<code>/etc</code> 等），或由開機腳本在啟動時從 rootfs 還原。

已實作並實機驗證的持久化項目：

1. root telnet（TCP 23）開機自動可用
2. LikeJ 靜態目錄掛載與 symlink
3. 自訂 rootfs 內的網頁、API、腳本
4. Wi-Fi SSID 設定維持（<code>dlink-064C</code> / <code>dlink-064C-5GHz</code>）
5. HNAP、getcfg.php 備份、S20likej.sh、S80mfcd.sh 在重開機後仍生效
6. 橋接模式 WAN 埠與 LAN 同屬 VLAN 9/FID 0（<code>S81likej_bridge_vlan.sh</code>，v14）

## 關鍵開機腳本

### <code>/etc/init0.d/S80mfcd.sh</code>

原版 mfcd 參數加入 <code>-t 0</code> 以確保 console/telnet 行為持久：

~~~sh
#!/bin/sh
echo [$0]: $1 ... > /dev/console
if [ "$1" = "start" ]; then
	image_sign=`cat /etc/config/image_sign`
	mfcd -l /usr/sbin/login -u Alphanetworks:$image_sign -i br0 -t 0 &
else
	killall mfcd
fi
~~~

### <code>/etc/init0.d/S20likej.sh</code>

~~~sh
#!/bin/sh
if [ "$1" = "start" ]; then
  mkdir -p /var/htdocs/web
  rm -rf /var/htdocs/web/likej
  ln -s /htdocs/web/likej /var/htdocs/web/likej
fi
~~~

作用：

- httpd 的 web root 會看 <code>/var/htdocs/web</code>
- 真正 LikeJ 檔案放在 rootfs 的 <code>/htdocs/web/likej</code>
- 開機建立 symlink 後，<code>/likej/...</code> 與 <code>/docs/likej/...</code> 皆可用；舊 <code>/nexus/...</code> 不再存在

### <code>/etc/init0.d/S81likej_bridge_vlan.sh</code>

DIR-822 的 RTL865x 交換器在橋接模式下會把 WAN 埠（port 4）留在 VLAN 8/FID 1，且該 VLAN 沒有 CPU 埠，導致 WAN 上行雖有 link 但雙向 IP 不通。此腳本在 <code>S80vlan.sh</code> 之後、僅於持久化 layout 為 <code>bridge</code> 時執行，將 port 4 加入 VLAN 9（含 CPU port 8）並把 PVID 改為 9：

~~~sh
#!/bin/sh
echo [$0]: $1 ... > /dev/console
if [ "$1" = "start" ]; then
	layout=`xmldbc -g /device/layout 2>/dev/null`
	if [ "$layout" = "bridge" ] && [ -e /proc/rtl865x/vlan ]; then
		echo 'add 9 0x11f 0' > /proc/rtl865x/vlan 2>/dev/null
		echo '4 9' > /proc/rtl865x/pvid 2>/dev/null
	fi
fi
exit 0
~~~

橋接模式使用 WAN 埠上行時，`eth1` 需與 `eth0` 一起加入 `br0`，且 D-Link 的 dnsmasq 不提供 DHCP（只監聽 53 埠），DHCP 由 AX3000T 提供。

### <code>/etc/init0.d/S24sealpac.sh</code>

原廠多國語言包掛載腳本，會把語言 mtd 掛到 <code>/htdocs/web/js/localization</code>：

~~~sh
LANGMTD=`cat /etc/config/langpack`
if [ "$LANGMTD" != "" ]; then
	mount -t squashfs $LANGMTD /htdocs/web/js/localization
	...
fi
~~~

因此 <code>/htdocs/web/js/localization</code> 目錄必須保留，否則掛載點不存在可能造成錯誤。

## 舊 D-Link UI 移除後的保留端點

<code>/htdocs/web/</code> 只保留 LikeJ 專案所需後端與 symlink：

- <code>likej/</code>：LikeJ 靜態檔（含 WPS UI）與 api.php / api.sh / blockctl.sh / blockd.sh / schedctl.sh
- <code>hnap/</code>：HNAP XML 服務
- <code>getcfg.php</code>：設定備份
- <code>Index.html</code>、<code>info/Login.html</code>、<code>info/MobileLogin.html</code>：610-byte redirect 到 <code>/likej/login.htm</code>
- <code>docs</code> symlink（對應 /htdocs/web 等）
- 必要 <code>.cgi</code> symlink（captcha.cgi、fwup.cgi、fwupload.cgi、seama.cgi、service.cgi 等）
- 少量原廠 php：EULA.php、IndexHome.php、internetdecetive.php、onepage.php、version.php、vpnconfig.php、version.txt
- <code>js/localization</code>：語言包掛載點

已移除：舊靜態 HTML（約 50 個）、<code>css/</code>、<code>image/</code>、<code>js/</code>（除 localization）、<code>webaccess/</code>、<code>config/</code>。舊網址如 <code>/WiFi.html</code>、<code>/Admin.html</code>、<code>/css/style.css</code>、<code>/js/libajax.js</code> 都應回 404。

## 掛載與 runtime 注意

- 不要在 rootfs 建置時把 <code>/var/htdocs/web/likej</code> 當成實體目錄打包；由 S20likej.sh 每次開機建立 symlink 最穩定。
- 需要重開機才看得到新 rootfs 的 UI 變更；fwupdater 寫入後執行中的系統不會即時更新。
- 測試暫存目錄例如 <code>/var/htdocs/web/likejtest</code> 重開機後會消失；正式部署不能只放 /var。
