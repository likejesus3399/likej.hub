# 備份、回滾與緊急救援

## 備份檔案

<code>backup/</code> 內保存：

- <code>dir822-full-flash-8MB.bin</code>：原始完整 8MiB Flash，最終保命底稿
- <code>custom_fixed_prev.seama</code>、<code>custom_fixed_v1.seama</code> 至 <code>custom_fixed_v4.seama</code>：各版本可刷 SEAMA
- <code>r_prev_working.bin</code>、<code>r_v1.bin</code> 至 <code>r_v4.bin</code>：各版本 rootfs 映像
- <code>rootfs_nexus_v1.squashfs</code>、<code>rootfs_nostock_v2.squashfs</code> 至 <code>_v4.squashfs</code>：各版本 squashfs（備份檔名保留當時命名；v11 起部署目錄為 <code>likej</code>）
- <code>mtdblock2.bin</code>、<code>mtdblock3.bin</code>、<code>mtdblock4.bin</code>、<code>mtdblock4-after-mod.bin</code>、<code>mtdblock5.bin</code>、<code>mtdblock6.bin</code>、<code>mtdblock8.bin</code>：其他分割備份
- <code>rootfs.list.v1</code>：v1 pack list

每次準備新版本前，先把目前 <code>extracted/custom_fixed.seama</code>、<code>extracted/r.bin</code>、<code>extracted/rootfs_nostock.squashfs</code> 複製為 <code>backup/custom_fixed_vN.seama</code>、<code>backup/r_vN.bin</code>、<code>backup/rootfs_nostock_vN.squashfs</code>。

## 回滾方式

### 方式 A：CVE 重新刷入舊版 SEAMA（推薦）

將舊版 <code>custom_fixed_vN.seama</code> 放進可提供的目錄，用刷機流程上傳到路由器 <code>/var/firmware.seama</code>，再執行 detached <code>doflash.sh</code>；fwupdater 只寫 mtd1，寫完後再送 reboot。

注意：舊版 SEAMA 的 mtd1 寫入後，登入頁、舊 UI 移除狀態與經文都會回到該版本。

### 方式 B：Emergency Web Server

當系統無法正常開機、httpd 起不來或刷壞時：

1. 進入路由器 Emergency Web Server 模式（依 DIR-822 救援流程操作）。
2. 上傳**明文 wrapper**：原廠 <code>firmware/dec_b02.bin</code> 或自訂 <code>firmware/DIR822C1_FW315WWb02_custom_plain.bin</code>。
3. Emergency Web Server **不接受官方 AES 加密 .bin**，也不接受舊版錯誤封裝。
4. 救援成功後再重新刷入最新 SEAMA 與驗證。

## 明文 wrapper 的結構

原廠 <code>dec_b02.bin</code>（6,869,168 bytes）：

- 前 <code>0x34</code> bytes：外層 header（含簽章相關資訊）
- 中間 <code>0x68d060</code> bytes：內層 SEAMA（即 custom_fixed.seama）
- 最後 <code>0x68d094</code> 到檔尾：footer

<code>scripts/make_plain.py</code> 就是：

~~~python
plain = orig[:0x34] + custom_fixed_seama + orig[0x68d094:]
~~~

產生 <code>firmware/DIR822C1_FW315WWb02_custom_plain.bin</code>。

## 重要警告

- <code>firmware/DIR822C1_FW315WWb02_custom.bin</code> 是早期自訂加密 wrapper，**未跟著 v3/v4/v5/v6 更新，不可拿去救援或刷機**。
- 救援時優先用最新 <code>DIR822C1_FW315WWb02_custom_plain.bin</code>，若仍有問題改用原廠 <code>dec_b02.bin</code>。
- 完整 8MB flash 備份不要覆蓋。
