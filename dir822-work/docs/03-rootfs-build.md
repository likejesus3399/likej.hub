# 自訂 rootfs 建置

## 目錄與檔案

- <code>extracted/rootfs/</code>：展開後的 rootfs 樹
- <code>extracted/rootfs.list</code>：gensquashfs pack file（v5 約 1794 行）
- <code>extracted/rootfs_nostock.squashfs</code>：gensquashfs 直接輸出
- <code>extracted/r.bin</code>：squashfs 補零至 <code>0x53d000</code>
- <code>nexus/</code>：正式前端與後端原始檔（本機來源目錄沿用舊名；rootfs 部署與執行期路徑為 <code>likej</code>）

## 正式 LikeJ 檔案（17 個；v13 起含 QoS 後端）

要複製到 <code>extracted/rootfs/htdocs/web/likej/</code> 的正式檔：

1. login.htm
2. login.html
3. index.htm
4. index.html
5. styles.css
6. hmac_md5.js
7. AES.js
8. qrcode.js
9. app.js
10. api.php
11. api.sh
12. blockctl.sh
13. blockd.sh
14. schedctl.sh
15. qosctl.sh
16. qosapply.sh
17. qosd.sh

<code>blockctl.sh</code>、<code>blockd.sh</code>、<code>schedctl.sh</code>、<code>qosctl.sh</code>、<code>qosapply.sh</code>、<code>qosd.sh</code> 在 rootfs 內須為可執行檔（<code>0775</code>），且 <code>rootfs.list</code> 必須包含對應的 <code>file /htdocs/web/likej/schedctl.sh 0775 0 0 htdocs/web/likej/schedctl.sh</code> 項目，以及開機腳本 <code>etc/init0.d/S94likej_qos.sh</code>（LF-only）。

不要複製：<code>login.php</code>、<code>test1.sh</code>、<code>test2.sh</code>、任何截圖或測試頁。

## 建置指令（PowerShell）

~~~powershell
$env:SOURCE_DATE_EPOCH='1571907488'
& 'G:\impl\likej.hub\dir822-work\tools\sqfsng\squashfs-tools-ng-1.3.2-mingw64\bin\gensquashfs.exe' -f -q -c lzma -b 131072 -F 'G:\impl\likej.hub\dir822-work\extracted\rootfs.list' -D 'G:\impl\likej.hub\dir822-work\extracted\rootfs' 'G:\impl\likej.hub\dir822-work\extracted\rootfs_nostock.squashfs'
~~~

關鍵參數：

- <code>SOURCE_DATE_EPOCH=1571907488</code>：固定 mtime（2019-10-24），對齊原廠 rootfs 時間，避免 squashfs superblock/inode mtime 異常與開機掛載問題。
- <code>-c lzma -b 131072</code>：與原廠相同的壓縮與 block size。
- 用 <code>squashfs-tools-ng 1.3.2 mingw64</code> 的 gensquashfs；不要用其他版本或不同參數。

## 補齊 r.bin

squashfs 通常小於 <code>0x53d000</code>（例如 v5 為 0x357000），尾端補 <code>0x00</code> 到 <code>0x53d000</code>：

~~~python
import pathlib, hashlib, struct
b = pathlib.Path(r'G:\impl\likej.hub\dir822-work')
sq = (b/'extracted'/'rootfs_nostock.squashfs').read_bytes()
used = struct.unpack('<Q', sq[40:48])[0]
assert len(sq) <= 0x53d000 and used <= 0x53d000
rbin = sq + b'\x00' * (0x53d000 - len(sq))
(b/'extracted'/'r.bin').write_bytes(rbin)
print('r.bin md5', hashlib.md5(rbin).hexdigest())
~~~

## 固定流程腳本

1. <code>scripts/prepare_v15_build.py</code>（v15 起持續使用至 v20，為目前最新建置準備腳本）：同步 17 個正式 LikeJ 檔，並將 <code>rootfs-overlay/</code> 的 11 個檔案部署到 rootfs：
   - <code>htdocs/webinc/config.php</code>（補 <code>$BR1 = "BRIDGE-1"</code>，保留原 CRLF）
   - <code>etc/scripts/likej_mode.sh</code>（運作模式狀態／切換，0775）
   - <code>etc/scripts/likej_mode_daemon.sh</code>（非同步切換佇列常駐腳本，0775）
   - <code>etc/init0.d/S94likej_mode_status.sh</code>（開機預產狀態快取並啟動 daemon，0775）
   - <code>etc/templates/hnap/</code> 的 <code>GetNetworkSettings.php</code>、<code>GetRouterLanSettings.php</code>、<code>GetWanStatus.php</code>、<code>SetNetworkSettings.php</code>、<code>SetRouterLanSettings.php</code>、<code>SetOperationMode.php</code>、<code>SetWebFilterSettings.php</code>（v20：空清單也保留 ALLOW／DENY 政策）
2. 腳本會更新 <code>extracted/rootfs.list</code> 的 mode 腳本／daemon／S94 init 項目（移除舊 S99 項目）、檢查 <code>S81likej_bridge_vlan.sh</code>／<code>S94likej_qos.sh</code>、overlay 必要檔案與 LF-only；<code>config.php</code> 為唯一保留原 CRLF 的例外。
3. 執行 gensquashfs（上方指令）。
4. <code>scripts/pad_v5.py</code>：補齊 r.bin。
5. <code>scripts/build_mtd1_image.py</code>：組出 up.bin。
6. <code>scripts/build_seama.py</code>：產生 custom_fixed.seama。
7. <code>scripts/make_plain.py</code>：產生最新 custom_plain 救援檔。

## 自訂 shell／PHP 相容性注意

- 此版 BusyBox v1.14.1 ash **不支援 shell function 定義**（<code>f() { ...; }</code> 直接 syntax error），沒有 <code>printf</code> applet，也不要用 <code>$(...)</code>；rootfs 內自訂 shell 請用扁平寫法、反引號與數值 trap（<code>trap '' 1 2 15</code>）。
- 韌體自訂 PHP-like 解譯器不支援三元運算子 <code>?:</code> 或分組括號條件；模板請用 <code>if</code> 拆解。<code>config.php</code> 保留原檔 CRLF。
- 修改 overlay／nexus 後先跑 <code>prepare_v15_build.py</code>，再重新製作 squashfs 與映像。

## 注意事項

- rootfs 內 <code>/htdocs/web/js/localization</code> 目錄必須存在（<code>S24sealpac.sh</code> 的 mount point）。
- 舊 D-Link 靜態 UI 已清除，只保留 LikeJ 與必要後端端點；重建時不要無意把舊 UI 帶回來。
- <code>/htdocs/web/likej</code> 是實體目錄；<code>/var/htdocs/web/likej</code> 由 <code>S20likej.sh</code> 在開機時建立 symlink。
- 清理 <code>/var/htdocs/web/likejtest</code> 等暫存部署，不要打包進 rootfs。
