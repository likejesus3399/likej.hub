# 登入頁設計、十字架 Logo 與裝置流量監控

## 登入頁最終設計（v5 起）

- 頁面標題：<code>LikeJ · 登入</code>
- 左側 hero 區域：
  - 品牌標題：<strong>LikeJ</strong> / DIR-822 C1 管理介面
  - 大型經文卡片（hero 中央主視覺）
  - 三項 metrics：DIR-822 C1（D-Link 無線路由器）、2.4G + 5G（雙頻 Wi-Fi）、HNAP（加密登入驗證）
- 右側登入表單
- v11 起登入頁、側邊欄與標題品牌全面顯示 LikeJ（DIR-822 C1 管理介面），不再顯示舊 NEXUS 字樣
- 手機版（<=1020px、<=720px）hero 不再隱藏，經文字體縮小但仍顯示

### 經文（約翰福音 3:16）

中文（使用者指定）：

> 神愛世人，甚至將獨生子賜給他們，叫一切信他的不至滅亡，反得永生

英文（KJV）：

> For God so loved the world, that he gave his only begotten Son, that whosoever believeth in him should not perish, but have everlasting life.

標示：<code>約翰福音 3:16 · John 3:16</code>

HTML 結構在 <code>login-hero</code> 內的：

~~~html
&lt;figure class="login-verse hero-verse" aria-label="約翰福音 3:16"&gt;
  &lt;figcaption&gt;約翰福音 3:16 · John 3:16&lt;/figcaption&gt;
  &lt;blockquote lang="zh-Hant"&gt;神愛世人，甚至將獨生子賜給他們，叫一切信他的不至滅亡，反得永生&lt;/blockquote&gt;
  &lt;p class="verse-en" lang="en"&gt;For God so loved the world, that he gave his only begotten Son, that whosoever believeth in him should not perish, but have everlasting life.&lt;/p&gt;
&lt;/figure&gt;
~~~

### CSS 重點

- <code>.login-hero .login-verse blockquote</code>：<code>font-size: clamp(22px, 2.35vw, 29px)</code>，白色粗體、行高 1.75
- <code>.login-hero .login-verse .verse-en</code>：13.5px 斜體、淡藍色 <code>#b9c8dd</code>、上方細分隔線
- 卡片：左側 3px 青色邊線、雙色半透明漸層、圓角 20px、大陰影
- 響應式：<=1020px 英雄區改上下排列且不隱藏；<=720px 經文 17px

### 十字架 Logo

登入頁與側邊欄的 <code>.brand-mark</code> SVG 原本中心圓已改為發光十字架：

~~~html
&lt;path d="M24 12.5v21M17.5 19.5h13" stroke="url(#lg1)" stroke-width="5" stroke-opacity=".22" stroke-linecap="round"/&gt;
&lt;path d="M24 12.5v21M17.5 19.5h13" stroke="url(#lg1)" stroke-width="2.6" stroke-linecap="round"/&gt;
~~~

- index 頁的 gradient id 可能是 <code>bg1</code>，login 頁使用 <code>lg1</code>
- 修改品牌時注意保留 SVG defs 的 gradient id 對應

## WPS 快速配對（v11）

Wi-Fi 頁新增 WPS PBC 快速配對卡片與確認／進度視窗，使用原廠 HNAP <code>SetTriggerWPS</code>／<code>GetWPSStatus</code>，不改 WPA2 密碼。完整流程、限制與測試見 [v11：LikeJ 完整改名與 WPS 快速配對](12-wps-and-likej-rename.md)。

## 裝置流量監控（conntrack 方案）

使用者選擇 conntrack（推薦）方案，不改防火牆規則。

### 資料來源

路由器 <code>/proc/net/ip_conntrack</code> 或 <code>/proc/net/nf_conntrack</code> 每條記錄包含每個 tuple 的 <code>packets=N bytes=M</code>：

~~~text
tcp 6 86399 ESTABLISHED src=192.168.0.250 dst=192.168.0.1 sport=52025 dport=23 packets=6 bytes=358 src=192.168.0.1 dst=192.168.0.250 sport=23 dport=52025 packets=6 bytes=449 [ASSURED] mark=0 use=2
~~~

### 後端

<code>api.sh</code> 新增分支：

~~~sh
if [ "$cmd" = "traffic" ]; then
  awk '{print}' /proc/net/ip_conntrack 2>/dev/null || awk '{print}' /proc/net/nf_conntrack 2>/dev/null
  exit 0
fi
~~~

<code>api.php</code> 新增 action traffic，呼叫 <code>api.sh traffic</code> 並輸出。

### 前端

- <code>parseConntrack(text)</code>：解析每個 tuple 的 src/dst/src/dport、packets、bytes；key 為「協定|原 tuple src>dst:sport>dport」；同時處理 <code>use=N</code> 黏在一起沒有換行的情況
- <strong>重要坑</strong>：api.php 透過 HTTP 回傳時，多筆 conntrack 記錄會被串接成沒有換行的字串，即使 shell 內每行都有換行。解析前必須正規化：

~~~js
txt = txt.replace(/use=(\d+)(?=\s*(?:tcp|udp|icmp|unknown|ipv4|ipv6)\b)/g, 'use=$1\n');
~~~

- <code>loadTraffic()</code>：呼叫 <code>apiCall('traffic')</code>，以每個 tuple 的 bytes 差值計算速率
  - 第一次只建立 baseline，差值為 0
  - bytes 變小視為計數器重置，delta = 目前 bytes
  - 新連線在 ready 後直接計入目前 bytes
  - 上傳歸因：tuple 的 src 是已連線用戶端 IP
  - 下載歸因：tuple 的 dst 是用戶端 IP
  - NAT 回程 fallback：reply tuple 的 src/dst 對應原 tuple，仍能歸給原用戶端
  - 更新 session 累計 totals、rates（bytes/sec，最小 elapsed 0.2 秒）、history（每台最多 30 點）
- <code>updateTrafficUI()</code>：畫出每台裝置的即時上/下載速率、本次累計、上/下載 sparkline（SVG 170x30）；無資料顯示提示
- 輪詢：僅在 <code>state.page === 'clients'</code> 且頁面可見時，每 2000ms 執行一次；離開頁面清除 timer
- 「重設累計」按鈕：<code>data-action="reset-traffic"</code>，重建 <code>trafficMon</code> 並重新開始 baseline
- 資料表欄位：裝置、上傳速率、下載速率、本次累計（上傳／下載）、趨勢（下載／上傳）

### 限制與注意

- conntrack 為取樣式觀測，極短連線可能在兩次輪詢之間結束而漏計
- 未改 iptables 規則，不會攔截封包；設定頁的防火牆與 QoS 功能不受影響
- conntrack 表與累計在路由器重開機後清除；本次累計存在瀏覽器記憶體，重新整理頁面亦會重新開始
- 目前測試時 WAN 未接上游，流量監控以 LAN 管理流量與本機實機測試驗證正常

### 實機階段測試方法

- 可先把測試檔部署到 <code>/var/htdocs/web/likejtest/</code>
- 測試頁 <code>test_traffic.htm</code> 注入假 sessionStorage Cookie/PrivateKey 與 document.cookie uid，再自動點擊導向 clients 頁
- 用 headless Chrome：
  <code>chrome.exe --headless=new --disable-gpu --no-sandbox --virtual-time-budget=12000 --dump-dom http://192.168.0.1/docs/likejtest/test_traffic.htm --user-data-dir=&lt;temp&gt;</code>
- 確認輸出 DOM 內有 trafficBody、裝置名稱/IP、速率、累計、SVG sparkline
- 測完務必透過 CVE 執行 <code>rm -rf /var/htdocs/web/likejtest</code> 清除
