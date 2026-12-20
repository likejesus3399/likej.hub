# PLANEX BLW-54MF AP 設定

- 型號：PLANEX BLW-54MF（韌體 1.00，2007-06-11）
- 模式：AP 模式（機身後方 AP/Router 切換開關置於 AP；Web UI is_ap_mode=0）
- 管理 IP：192.168.1.3/24（子網路遮罩 255.255.255.0）
- 管理網址：http://192.168.1.3/
- DHCP：關閉
- Wi-Fi SSID：Planex-BLW54MF
- 無線模式：802.11g AP、2.4 GHz、通道 6
- 加密：WPA2-PSK / AES（CCMP）
- WDS：關閉；SSID 廣播：開啟；AP 啟用：是
- 管理帳號／密碼與 Wi-Fi 密碼：只保存在本機忽略檔 router-blw54mf/credentials.local.md，不提交到 git

## 接線

- 小米 AX3000T 的 LAN 埠 → BLW-54MF 的 LAN1～LAN4 任一孔（建議 LAN1）
- BLW-54MF 的 WAN 孔留空；原廠 AP 模式 WAN 是否可橋接尚未實測
- 若要測試 WAN 孔：從小米 LAN 接 BLW WAN，再用 BLW LAN 孔或 Wi-Fi 連線測試能否上網

## 小米 AX3000T 端

- 不需要在小米 AX3000T 加靜態保留或變更設定
- 小米 2.4G 目前通道 1，與 BLW-54MF 通道 6 不重疊
- 小米 DHCP 發放範圍為 192.168.1.100–249，不包含 AP 的 192.168.1.3

## 備註

- 原廠預設 admin/admin 已停用
- 設定日期：2026-12-21
