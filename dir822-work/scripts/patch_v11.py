import pathlib, shutil, re, os
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
nex=base/'nexus'
root=base/'extracted'/'rootfs'

bak=base/'backup'/'nexus_v10'
if not bak.exists():
    shutil.copytree(nex,bak)
    print('saved source backup',bak)

# 1. rename internal identifiers in source files
for p in sorted(nex.iterdir()):
    if not p.is_file(): continue
    try: t=p.read_text(encoding='utf-8')
    except Exception: continue
    orig=t
    t=t.replace('NEXUS','LIKEJ').replace('nexus','likej').replace('Nexus','LikeJ')
    if t!=orig:
        p.write_text(t,encoding='utf-8',newline='\n')
        print('renamed identifiers',p.name)

# 2. Branding in index.htm / login.htm
p=nex/'index.htm'
t=p.read_text(encoding='utf-8')
t=t.replace('<title>DIR-822 C1 · 控制中心</title>','<title>LikeJ · 控制中心</title>')
t=t.replace('<div class="brand-text"><strong>DIR-822 C1</strong><span>路由器管理介面</span></div>','<div class="brand-text"><strong>LikeJ</strong><span>DIR-822 C1 管理介面</span></div>')
p.write_text(t,encoding='utf-8',newline='\n')

p=nex/'login.htm'
t=p.read_text(encoding='utf-8')
t=t.replace('<title>DIR-822 C1 · 登入</title>','<title>LikeJ · 登入</title>')
t=t.replace('<div class="brand-text"><strong>DIR-822 C1</strong><span>路由器管理介面</span></div>','<div class="brand-text"><strong>LikeJ</strong><span>DIR-822 C1 管理介面</span></div>')
t=t.replace('<p class="login-note">Firmware v3.15B02-custom · DIR-822 C1 · RTL8197D</p>','<p class="login-note">LikeJ · Firmware v3.15B02-custom · DIR-822 C1 · RTL8197D</p>')
p.write_text(t,encoding='utf-8',newline='\n')

# 3. app.js branding + WPS UI
p=nex/'app.js'
t=p.read_text(encoding='utf-8')
assert "document.title = 'DIR-822 C1 · ' + PAGE_META[state.page][0];" in t
t=t.replace("document.title = 'DIR-822 C1 · ' + PAGE_META[state.page][0];","document.title = 'LikeJ · ' + PAGE_META[state.page][0];")
t=t.replace("DIR-822 C1 診斷主控台已就緒。選擇上方工具執行測試。","LikeJ 診斷主控台已就緒。選擇上方工具執行測試。")
t=t.replace("addEvent('DIR-822 C1 控制台已登入', 'ok');","addEvent('LikeJ 控制台已登入', 'ok');")

old="  var blockTimer = null;\n  var navSeq = 0;"
new="  var blockTimer = null;\n  var wpsTimer = null;\n  var wpsActive = false;\n  var wpsPolling = false;\n  var wpsStartedAt = 0;\n  var wpsDeadline = 0;\n  var navSeq = 0;"
assert old in t
t=t.replace(old,new,1)

old="  function openModal(title, desc, body) {\n    modalRoot.innerHTML = '<div class=\"modal\"><div class=\"modal-head\"><div><h3>' + esc(title) + '</h3>' + (desc ? '<p>' + esc(desc) + '</p>' : '') + '</div><button class=\"btn btn-sm btn-icon btn-ghost\" data-action=\"close-modal\">' + icon('x') + '</button></div>' + body + '</div>';\n    modalRoot.classList.add('open');\n  }\n  function closeModal() {\n    modalRoot.innerHTML = '';\n    modalRoot.classList.remove('open');\n  }"
new="  function openModal(title, desc, body) {\n    stopWpsPairing();\n    modalRoot.innerHTML = '<div class=\"modal\"><div class=\"modal-head\"><div><h3>' + esc(title) + '</h3>' + (desc ? '<p>' + esc(desc) + '</p>' : '') + '</div><button class=\"btn btn-sm btn-icon btn-ghost\" data-action=\"close-modal\">' + icon('x') + '</button></div>' + body + '</div>';\n    modalRoot.classList.add('open');\n  }\n  function closeModal() {\n    stopWpsPairing();\n    modalRoot.innerHTML = '';\n    modalRoot.classList.remove('open');\n  }"
assert old in t
t=t.replace(old,new,1)

anchor="  function renderWifi() {\n"
wps_funcs = r"""  /* ================= WPS quick pairing ================= */
  function stopWpsTimer() {
    if (wpsTimer) {
      clearInterval(wpsTimer);
      wpsTimer = null;
    }
  }
  function stopWpsPairing() {
    stopWpsTimer();
    wpsActive = false;
    wpsPolling = false;
  }
  function openWpsConfirmModal() {
    openModal('WPS 快速配對', '讓支援 WPS 按鈕配對的裝置在約 2 分鐘內免輸入 Wi-Fi 密碼連線', '<div class="modal-body">' +
      '<div class="banner warn">配對視窗開啟後約 2 分鐘內，附近支援 WPS 的裝置可能可以免密碼加入。請只在要連線的裝置旁操作，完成後關閉此視窗；主 Wi-Fi 的 WPA2 密碼不會改變。</div>' +
      '<div class="info-list">' +
      '<div class="info-row"><span>配對方式</span><span>按鈕設定（PBC）</span></div>' +
      '<div class="info-row"><span>配對視窗</span><span>約 2 分鐘</span></div>' +
      '<div class="info-row"><span>支援頻段</span><span>2.4 GHz / 5 GHz</span></div>' +
      '</div></div>' +
      '<div class="modal-foot"><button class="btn btn-ghost" data-action="close-modal">取消</button><button class="btn btn-primary" data-action="confirm-wps">' + icon('wifi') + '開始配對</button></div>');
  }
  function openWpsProgressModal() {
    openModal('WPS 快速配對', '正在等待裝置透過 WPS 按鈕配對', '<div class="modal-body">' +
      '<div class="banner violet" id="wpsBanner">等待裝置配對中…</div>' +
      '<div class="info-list">' +
      '<div class="info-row"><span>剩餘時間</span><span id="wpsCountdown" class="mono">02:00</span></div>' +
      '<div class="info-row"><span>2.4 GHz 狀態</span><span id="wpsState24">等待裝置配對中…</span></div>' +
      '<div class="info-row"><span>5 GHz 狀態</span><span id="wpsState5">等待裝置配對中…</span></div>' +
      '</div>' +
      '<div class="banner" style="margin-top:16px">請在配對視窗內於裝置上選擇 WPS 按鈕／WPS 連線。配對成功後裝置會自動連上目前的 Wi-Fi，不需要輸入密碼；主 Wi-Fi 密碼與其他已連線裝置不受影響。</div>' +
      '</div><div class="modal-foot"><button class="btn btn-ghost" data-action="close-modal">關閉</button></div>');
    wpsActive = true;
    wpsPolling = false;
    wpsStartedAt = Date.now();
    wpsDeadline = wpsStartedAt + 120000;
    updateWpsCountdown();
    stopWpsTimer();
    wpsTimer = setInterval(wpsTick, 1000);
    setTimeout(wpsTick, 500);
  }
  function updateWpsCountdown() {
    var el = document.getElementById('wpsCountdown');
    if (!el) return 0;
    var rem = Math.max(0, Math.ceil((wpsDeadline - Date.now()) / 1000));
    el.textContent = ('0' + Math.floor(rem / 60)).slice(-2) + ':' + ('0' + (rem % 60)).slice(-2);
    return rem;
  }
  function wpsStatusText(s) {
    var u = String(s || '').toUpperCase();
    if (u === 'WPS_SUCCESS') return '配對成功';
    if (u === 'WPS_IN_PROGRESS') return '等待裝置配對中…';
    if (u === 'WPS_ERROR' || u === 'WPS_NONE' || u === 'WPS_OVERLAP' || u === 'ERROR') return '未完成／已停止';
    return u || '等待裝置配對中…';
  }
  function finishWps(kind) {
    if (!wpsActive) return;
    stopWpsPairing();
    var cd = document.getElementById('wpsCountdown');
    var banner = document.getElementById('wpsBanner');
    var s24 = document.getElementById('wpsState24');
    var s5 = document.getElementById('wpsState5');
    if (kind === 'success') {
      if (cd) cd.textContent = '完成';
      if (banner) { banner.className = 'banner'; banner.textContent = '配對成功！裝置應已自動連線，不需要輸入密碼。'; }
      if (s24) s24.textContent = '配對成功';
      if (s5) s5.textContent = '配對成功';
      toast('WPS 配對成功，裝置已免密碼連線', 'success');
      addEvent('WPS 快速配對成功', 'ok');
    } else if (kind === 'timeout') {
      if (cd) cd.textContent = '00:00';
      if (banner) { banner.className = 'banner warn'; banner.textContent = '配對已逾時。請確認裝置支援 WPS 按鈕配對後重新開始。'; }
      toast('WPS 配對已逾時，請重新嘗試', 'error');
      addEvent('WPS 快速配對已逾時', 'warn');
    } else {
      if (cd) cd.textContent = '已停止';
      if (banner) { banner.className = 'banner warn'; banner.textContent = '配對未成功或已停止，請確認裝置支援 WPS 並重新嘗試。'; }
      toast('WPS 配對未成功或已停止', 'error');
      addEvent('WPS 快速配對未成功', 'warn');
    }
  }
  async function wpsTick() {
    if (!wpsActive) return;
    if (!document.getElementById('wpsCountdown')) { stopWpsPairing(); return; }
    var rem = updateWpsCountdown();
    if (rem <= 0) { finishWps('timeout'); return; }
    if (wpsPolling) return;
    wpsPolling = true;
    try {
      var res = await hnap('GetWPSStatus', '');
      if (!wpsActive || !document.getElementById('wpsCountdown')) return;
      var nodes = res && res.getElementsByTagName ? res.getElementsByTagName('WPSStatus') : [];
      var statuses = [];
      for (var i = 0; i < nodes.length; i++) {
        var radio = txt(nodes[i], 'RadioID');
        var st = String(txt(nodes[i], 'Status') || '').toUpperCase();
        statuses.push(st);
        var target = document.getElementById(/5/i.test(radio) ? 'wpsState5' : 'wpsState24');
        if (target) target.textContent = wpsStatusText(st);
      }
      if (statuses.some(function (s) { return s === 'WPS_SUCCESS'; })) { finishWps('success'); return; }
      var allErr = statuses.length > 0 && statuses.every(function (s) { return s === 'ERROR' || s === 'WPS_ERROR' || s === 'WPS_NONE' || s === 'WPS_OVERLAP'; });
      if (allErr && Date.now() - wpsStartedAt >= 5000) { finishWps('failed'); return; }
    } catch (e) {
      if (!wpsActive || !document.getElementById('wpsCountdown')) return;
      var b = document.getElementById('wpsBanner');
      if (b) { b.className = 'banner warn'; b.textContent = '暫時無法讀取配對狀態，將自動重試…'; }
    } finally {
      wpsPolling = false;
    }
  }
  async function startWpsPairing(btn) {
    if (wpsActive) { openWpsProgressModal(); return; }
    busy(btn, true, '正在啟動配對…');
    try {
      var res = await hnap('SetTriggerWPS', '<ACTION>PBC</ACTION><PIN></PIN>');
      var result = txt(res, 'SetTriggerWPSResult') || '';
      if (result !== 'OK') {
        var msg = result === 'ERROR_ACTION' ? '路由器不支援按鈕配對（PBC）' : (result === 'ERROR_PIN' ? 'PIN 驗證失敗' : '路由器回應 ' + (result || '未知錯誤'));
        throw new Error(msg);
      }
      openWpsProgressModal();
      addEvent('已啟動 WPS 快速配對（按鈕模式，約 2 分鐘）', 'info');
      toast('已啟動 WPS 快速配對', 'success');
    } catch (e) {
      toast('啟動 WPS 配對失敗：' + (e.message || e), 'error');
      if (btn && document.body.contains(btn)) busy(btn, false);
    }
  }

"""
assert anchor in t
t=t.replace(anchor,wps_funcs+anchor,1)

old="    html += pageHead('Wi-Fi 設定', '編輯 2.4 GHz / 5 GHz 無線電台與訪客網路；儲存後密碼會以 AES 加密傳送', '<button class=\"btn\" data-action=\"refresh\">' + icon('refresh') + '重新整理</button>');\n    html += '<div class=\"grid cols-2\">'"
new="    html += pageHead('Wi-Fi 設定', '編輯 2.4 GHz / 5 GHz 無線電台與訪客網路；儲存後密碼會以 AES 加密傳送', '<button class=\"btn\" data-action=\"refresh\">' + icon('refresh') + '重新整理</button>');\n    html += '<div class=\"card\" style=\"margin-bottom:16px\"><div class=\"card-head\"><div><h3 class=\"card-title\">' + icon('wifi') + 'WPS 快速配對</h3><p class=\"card-sub\">讓支援 WPS 按鈕配對（PBC）的裝置在約 2 分鐘內免輸入 Wi-Fi 密碼完成連線</p></div><span class=\"badge cyan\">免密碼配對</span></div>' +\n      '<div class=\"card-body\"><div class=\"banner violet\">按下「開始 WPS 配對」後，路由器會開啟約 2 分鐘的配對視窗。請在裝置上選擇 WPS 按鈕／WPS 連線；主 Wi-Fi 仍維持 WPA2 加密，密碼不會改變。配對期間請留在裝置旁，避免讓附近不明裝置趁機配對。</div>' +\n      '<div class=\"card-actions\" style=\"margin-top:16px\"><button class=\"btn btn-primary\" data-action=\"wps-pair\">' + icon('wifi') + '開始 WPS 配對</button><span class=\"card-sub\" style=\"margin-left:4px\">僅使用按鈕配對（PBC），不使用 WPS PIN。</span></div></div></div>';\n    html += '<div class=\"grid cols-2\">'"
assert old in t
t=t.replace(old,new,1)

old="    if (action === 'save-wifi') { saveWifi(el.getAttribute('data-key')); return; }\n    if (action === 'wifi-restart') {"
new="    if (action === 'save-wifi') { saveWifi(el.getAttribute('data-key')); return; }\n    if (action === 'wps-pair') { openWpsConfirmModal(); return; }\n    if (action === 'confirm-wps') { await startWpsPairing(el); return; }\n    if (action === 'wifi-restart') {"
assert old in t
t=t.replace(old,new,1)
p.write_text(t,encoding='utf-8',newline='\n')
print('app.js patched size',p.stat().st_size)

# 4. Rootfs rename
old_dir=root/'htdocs'/'web'/'nexus'
new_dir=root/'htdocs'/'web'/'likej'
if old_dir.exists():
    if new_dir.exists(): shutil.rmtree(new_dir)
    old_dir.rename(new_dir)
    print('renamed rootfs htdocs/web/nexus -> likej')
elif not new_dir.exists():
    new_dir.mkdir(parents=True)

prod=['login.htm','login.html','index.htm','index.html','styles.css','hmac_md5.js','AES.js','app.js','api.php','api.sh','blockctl.sh','blockd.sh','schedctl.sh']
for f in prod:
    shutil.copyfile(nex/f,new_dir/f)

for rel in ['htdocs/web/Index.html','htdocs/web/info/Login.html','htdocs/web/info/MobileLogin.html']:
    p=root/rel
    t=p.read_text(encoding='utf-8')
    t=t.replace('/nexus/','/likej/').replace('NEXUS','LikeJ')
    p.write_text(t,encoding='utf-8',newline='\n')

old20=root/'etc/init0.d/S20nexus.sh'
new20=root/'etc/init0.d/S20likej.sh'
if old20.exists(): old20.unlink()
new20.write_text('#!/bin/sh\nif [ "$1" = "start" ]; then\n  mkdir -p /var/htdocs/web\n  rm -rf /var/htdocs/web/likej\n  ln -s /htdocs/web/likej /var/htdocs/web/likej\nfi\n',encoding='utf-8',newline='\n')
old94=root/'etc/init0.d/S94nexus_block.sh'
new94=root/'etc/init0.d/S94likej_block.sh'
if old94.exists(): old94.unlink()
new94.write_text('#!/bin/sh\n# DIR-822 C1 LikeJ: start timed block daemon before stock S95consolepwd.sh blocks rcS\nDAEMON=/htdocs/web/likej/blockd.sh\nPIDFILE=/var/run/likej_blockd.pid\nif [ "$1" = "start" ]; then\n  mkdir -p /var/run\n  running=0\n  if [ -f "$PIDFILE" ]; then\n    oldpid=`cat "$PIDFILE" 2>/dev/null`\n    if [ -n "$oldpid" ] && [ -d "/proc/$oldpid" ]; then running=1; fi\n  fi\n  if [ "$running" = "0" ]; then\n    rm -f "$PIDFILE"\n    sh "$DAEMON" >/dev/null 2>&1 < /dev/null &\n  fi\nfi\nif [ "$1" = "stop" ]; then\n  if [ -f "$PIDFILE" ]; then\n    oldpid=`cat "$PIDFILE" 2>/dev/null`\n    if [ -n "$oldpid" ]; then kill "$oldpid" 2>/dev/null; fi\n    rm -f "$PIDFILE"\n  fi\nfi\n',encoding='utf-8',newline='\n')

for p in [new94,new20,new_dir/'blockctl.sh',new_dir/'blockd.sh',new_dir/'schedctl.sh']:
    os.chmod(p,0o775)

lst=base/'extracted'/'rootfs.list'
lines=lst.read_text(encoding='utf-8').splitlines()
out=[]
for l in lines:
    nl=l.replace('htdocs/web/nexus','htdocs/web/likej').replace('S20nexus.sh','S20likej.sh').replace('S94nexus_block.sh','S94likej_block.sh')
    out.append(nl)
lst.write_text('\n'.join(out)+'\n',encoding='utf-8',newline='\n')
print('rootfs.list updated; old nexus refs remaining:',sum(1 for l in out if 'nexus' in l.lower()))

print('production sizes:',{f:(nex/f).stat().st_size for f in prod})
print('rootfs likej files:',sorted(p.name for p in new_dir.iterdir()))