# DIR-822 C1 自訂韌體與管理介面改機指引

本目錄整理 DIR-822 C1（D-Link，硬體 C1，原廠韌體 3.15B02 基底）從原廠系統改造成繁體中文 DIR-822 管理介面的完整經驗，包含備份、rootfs 重建、封裝、刷機、持久化、管理介面架構、登入頁設計、裝置流量監控、裝置限時上網封鎖、每週排程封鎖、強制更換外網 IP、v11 LikeJ 完整改名與 WPS 快速配對、v12 管理介面 Wi-Fi 掃碼連線（QR Code）、v13 每裝置 QoS 流量限制與優先權。

## 閱讀順序

1. [硬體與 Flash 佈局](01-flash-layout.md)
2. [備份、回滾與緊急救援](02-backup-recovery.md)
3. [自訂 rootfs 建置](03-rootfs-build.md)
4. [韌體封裝與刷機流程](04-flash-workflow.md)
5. [開機持久化與服務](05-persistence-services.md)
6. [DIR-822 LikeJ 管理介面架構](06-likej-web.md)
7. [登入頁、十字架 Logo 與裝置流量監控](07-login-branding-traffic.md)
8. [驗證清單與排錯](08-verification-troubleshooting.md)
9. [常用指令速查](09-command-cheatsheet.md)
10. [裝置限時上網封鎖](10-timed-device-block.md)
11. [排程封鎖與強制更換外網 IP](11-scheduled-block-and-wan-ip.md)
12. [v11：LikeJ 完整改名與 WPS 快速配對](12-wps-and-likej-rename.md)
13. [v12：LikeJ 管理介面 Wi-Fi 掃碼連線（QR Code）](13-wifi-qr.md)
14. [v13：每裝置 QoS 流量限制與優先權](14-qos.md)

## 裝置與環境座標

- 路由器：<code>192.168.0.1</code>，DIR-822 C1，原廠 3.15B02 基底
- 管理員密碼：<code>59203399</code>（文件中範例；請依實機設定）
- root telnet：TCP 23（僅管理與檢查用，勿用來直接刷機）
- CVE 命令介面：TCP 49152，由 <code>C:\Users\likejesus\AppData\Local\Temp\opencode\dlink\dlink_run.py</code> 操作
- 本機測試端：<code>192.168.0.250</code>，<code>dlink_run.py</code> 會從本機 8000 埠提供 <code>/F/&lt;檔名&gt;</code>
- 韌體版本代號：v1 原介面整合、v2 NEXUS-only、v3 登入頁經文、v4 登入頁改版、v5 十字架 Logo、v6 裝置流量監控、v7 裝置限時上網封鎖、v8 封鎖死結與開機順序修正、v9 導覽競態與封鎖 UI 修正、v10 每週排程封鎖與強制更換外網 IP、v11 LikeJ 完整改名與 WPS 快速配對、v12 管理介面 Wi-Fi QR Code、v13 每裝置 QoS 流量限制與優先權

## 不可破壞的環境

- 主網路：AX3000T <code>192.168.1.1</code> 不可變更
- 本機 USB 網卡介面 iface 4：<code>192.168.0.250/24</code>
- 路由器 LAN：<code>192.168.0.1/24</code>
- 不覆蓋 <code>C:\Users\likejesus\AppData\Local\Likej\Hub\settings.json</code>
- 不改動 repo 中原有未提交的 CameraClient / CameraView / CameraViewModel 修改

## 目錄導覽

- <code>docs/</code>：本指引
- <code>backup/</code>：完整 8MB flash 備份、各版本 SEAMA 與 rootfs 備份
- <code>extracted/</code>：rootfs 展開樹、rootfs.list、建置輸出（rootfs_nostock.squashfs、r.bin、up.bin、custom_fixed.seama）
- <code>firmware/</code>：原廠封裝檔、明文救援包與最新 custom_plain
- <code>nexus/</code>：現行前端與後端原始檔（本機來源目錄沿用舊名；rootfs 部署與執行期路徑為 <code>likej</code>）
- <code>scripts/</code>：建置、封裝、驗證、HNAP、telnet、CVE 輔助腳本

## 最重要的安全規則

1. 任何刷機都走 CVE 49152 啟動 detached 背景腳本，不可用 telnet 前景執行。
2. Emergency Web Server 只接受明文 wrapper（<code>dec_b02.bin</code> 格式），不接受官方 AES 加密 .bin。
3. 每次刷機前先備份上一版 <code>custom_fixed.seama</code>、<code>r.bin</code>、<code>rootfs_nostock.squashfs</code>。
4. 保留 <code>/htdocs/web/js/localization</code> 目錄作為 <code>S24sealpac.sh</code> 掛載點。
5. 不要把本地測試檔（login.php、test1.sh、test2.sh、test_traffic.htm）複製進正式 rootfs。
6. 修改後先做本機與暫存部署測試，再重建、刷機與重開機驗證。
