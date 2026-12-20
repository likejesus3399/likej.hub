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

### 運作模式切換（v15 起、v16–v19 完整實測）

- <code>/etc/scripts/likej_mode.sh</code>（0775，扁平 BusyBox sh）：<code>status</code> 輸出目前模式、IP/MASK、恢復 IP、下一模式與 <code>switch_ready</code>；<code>set router|bridge</code> 驗證 XMLDB 必要節點、寫入 layout/WirelessMode/disable_nat、inf/inet/dhcp 與 WAN NAT 等設定，呼叫 <code>dbsave.sh</code>（先清除 <code>/var/config.xml(.gz)</code>，不檢查其回傳碼），再 detached 重開機。
- 橋接模式：<code>layout=bridge</code>、<code>wirelessmode=WirelessBridge</code>、<code>disable_nat=1</code>、管理 IP <code>192.168.1.2/24</code>，另在 <code>br0:1</code> 保留 <code>192.168.0.50/24</code> USB/緊急恢復別名；DHCP 關閉，WAN 埠靠 <code>S81likej_bridge_vlan.sh</code> 合併進 VLAN 9。切回路由器模式時恢復 <code>192.168.0.1/24</code>、LAN DHCP（100–199）與 NAT。
- <code>/etc/init0.d/S94likej_mode_status.sh</code>（0775）：開機預先執行 <code>likej_mode.sh status</code> 寫入 <code>/var/run/likej_mode_status</code>，並啟動 <code>/etc/scripts/likej_mode_daemon.sh</code>。S94 位於原廠序列 <code>S95consolepwd</code> 之前，避免後續 init 被卡住而沒執行。
- <code>/etc/scripts/likej_mode_daemon.sh</code>（0775）：每秒檢查 <code>/var/run/likej_mode_req</code>，在 XMLDB runtime get 之外呼叫 <code>likej_mode.sh set &lt;target&gt;</code>，結果原子寫入 <code>/var/run/likej_mode_result</code>。
- LikeJ API（<code>/likej/api.php</code>）：
  - <code>action=mode</code>：只讀取 <code>/var/run/likej_mode_status</code>，未就緒回 <code>ok=0/error=status_pending</code>，不啟動任何巢狀 <code>xmldbc</code>（避免與單執行緒 XMLDB 死鎖）。
  - <code>action=mode_set&amp;target=router|bridge</code>：驗證 target 後寫入 <code>/var/run/likej_mode_req</code>，立即回 <code>ok=1/scheduled=1/target=...</code>。
  - <code>action=mode_result</code>：讀取 <code>/var/run/likej_mode_result</code>，網頁輪詢取得 <code>ok=1/reboot=1/mode=.../new_ip=.../recovery_ip=...</code> 或錯誤（如 <code>validation_failed</code>）。
- HNAP 行為：橋接模式下 <code>GetNetworkSettings</code>／<code>GetRouterLanSettings</code> 回報實際 runtime <code>192.168.1.2/24</code>、DHCP 關閉；<code>SetNetworkSettings</code>／<code>SetRouterLanSettings</code> 直接回 <code>ERROR_BRIDGE_MODE</code> 且不寫入；<code>SetOperationMode</code> 回 <code>ERROR_USE_LIKEJ_MODE_SWITCH</code>。
- 實測 v19 以 LikeJ API 完成 bridge → router → bridge 往返；路由器模式保留 Wi-Fi、NAT 與既有埠轉發規則，橋接模式保留 VLAN 9 與 <code>192.168.0.50</code> 恢復路徑。
- 橋接模式不透傳路由封包，且核心無 <code>br_netfilter</code>；本機 NAT／防火牆／連接埠轉送規則雖保留在設定中但不會套用到橋接流量（實機確認 iptables DNAT／FIREWALL 鏈無生效、無 default route）。對外轉送與防護由上游小米 AX3000T（<code>192.168.1.1</code>）負責，LikeJ 的連接埠轉送、防火牆與運作模式頁已加註橋接模式不生效，切回路由器模式才套用本機規則。
- QoS 僅路由器模式生效（v21）：<code>qosd.sh</code> 啟動時將 <code>/device/layout</code> 寫入 <code>/var/run/likej_qos_layout</code>（避免在同步 API 路徑呼叫 <code>xmldbc</code>）；<code>qosapply.sh</code> 讀取該檔或 <code>/var/run/likej_mode_status</code>，當 layout 非 <code>router</code> 時清除 <code>LIKEJ_QOS_*</code> mangle 鏈／tc qdisc、還原 <code>alpha_fast_route=1</code>，狀態寫入 <code>active=0</code>、<code>wan_dev=-</code>、<code>lan_devs=-</code>、<code>bridge=1</code>。QoS 設定與裝置規則保留在 TSV／XMLDB，切回路由器模式重新開機後自動重新套用；LikeJ QoS 頁與運作模式頁同步加註橋接模式停用與設定保留。

### 網站過濾空清單政策（v20 修正）

- 原廠 <code>SetWebFilterSettings.php</code> 在 <code>NumberOfEntry=0</code> 時只複製舊 webfilter 節點，不採用送來的 <code>WebFilterMethod</code>，因此「僅允許清單（ALLOW）」在沒有網域清單時送出後仍回到舊的 DENY。
- v20 overlay 修正零筆分支：建立空的 tmp webfilter 節點（seqno=1、count=0），依 <code>WebFilterMethod</code> 寫入 <code>ACCEPT</code>（ALLOW）或 <code>DROP</code>（DENY）後 <code>movc</code> 回 <code>/acl/accessctrl/webfilter</code>；零筆時 ACL 維持停用，有清單時照原流程啟用 QRS_ACL 網站過濾規則。已於實機以 HNAP 連續測試 ALLOW→DENY→ALLOW→DENY（0 筆）皆正確保存。

## 掛載與 runtime 注意

- 不要在 rootfs 建置時把 <code>/var/htdocs/web/likej</code> 當成實體目錄打包；由 S20likej.sh 每次開機建立 symlink 最穩定。
- 需要重開機才看得到新 rootfs 的 UI 變更；fwupdater 寫入後執行中的系統不會即時更新。
- 測試暫存目錄例如 <code>/var/htdocs/web/likejtest</code> 重開機後會消失；正式部署不能只放 /var。
