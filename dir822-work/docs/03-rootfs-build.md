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

1. <code>scripts/prepare_v14_build.py</code>（最新 v14；橋接模式 WAN 埠 VLAN 合併腳本 <code>S81likej_bridge_vlan.sh</code> 與 QoS 後端）：同步 17 個正式檔（含 QoS 後端 <code>qosctl.sh</code>／<code>qosapply.sh</code>／<code>qosd.sh</code>）、檢查 <code>rootfs.list</code> 路徑、<code>S81likej_bridge_vlan.sh</code>／<code>S94likej_qos.sh</code> 與 shell 腳本 LF-only（舊版為 <code>prepare_v13_build.py</code>／<code>prepare_v12_build.py</code>）。
2. 執行 gensquashfs（上方指令）。
3. <code>scripts/pad_v5.py</code>：補齊 r.bin。
4. <code>scripts/build_mtd1_image.py</code>：組出 up.bin。
5. <code>scripts/build_seama.py</code>：產生 custom_fixed.seama。
6. <code>scripts/make_plain.py</code>：產生最新 custom_plain 救援檔。

## 注意事項

- rootfs 內 <code>/htdocs/web/js/localization</code> 目錄必須存在（<code>S24sealpac.sh</code> 的 mount point）。
- 舊 D-Link 靜態 UI 已清除，只保留 LikeJ 與必要後端端點；重建時不要無意把舊 UI 帶回來。
- <code>/htdocs/web/likej</code> 是實體目錄；<code>/var/htdocs/web/likej</code> 由 <code>S20likej.sh</code> 在開機時建立 symlink。
- 清理 <code>/var/htdocs/web/likejtest</code> 等暫存部署，不要打包進 rootfs。
