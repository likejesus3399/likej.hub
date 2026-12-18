import pathlib, shutil
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
p=b/'nexus'/'app.js'
t=p.read_text(encoding='utf-8')
old='''    var finalSnap = null, sawDown = !beforeOnline, errorMsg = '', connectSent = false, onlineCount = 0;
    try {
      if (kind === 'pppoe') {
        setStatus('正在中斷 PPPoE 撥號…');
        await hnapSet('RenewWanConnection', '<Action>PPPoEDisconnect</Action>');
        await delay(2500);
        setStatus('正在重新撥號 PPPoE…');
        await hnapSet('RenewWanConnection', '<Action>PPPoEConnect</Action>');
        connectSent = true;
        sawDown = true;
        await delay(1500);
      } else {
        setStatus('正在重新啟動 WAN（DHCP）並重新取得租約…');
        await hnapSet('RenewWanConnection', '<Action>ReStart</Action>');
        connectSent = true;
        await delay(1500);
      }'''
new='''    var finalSnap = null, sawDown = !beforeOnline, errorMsg = '', connectSent = false, onlineCount = 0;
    function wanCmdDefinitiveError(e) {
      var m = String((e && e.message) || e || '');
      return m.indexOf('RenewWanConnection:') >= 0 || /unauthorized|^HTTP \\d|XML parse/i.test(m);
    }
    async function sendWanAction(action) {
      try {
        await hnapSet('RenewWanConnection', '<Action>' + action + '</Action>');
        return 'ok';
      } catch (se) {
        if (wanCmdDefinitiveError(se)) throw se;
        setStatus('已送出重新連線指令，但回應連線短暫中斷，繼續等待 WAN 恢復…');
        return 'lost';
      }
    }
    try {
      if (kind === 'pppoe') {
        setStatus('正在中斷 PPPoE 撥號…');
        await sendWanAction('PPPoEDisconnect');
        await delay(2500);
        setStatus('正在重新撥號 PPPoE…');
        await sendWanAction('PPPoEConnect');
        connectSent = true;
        sawDown = true;
        await delay(1500);
      } else {
        setStatus('正在重新啟動 WAN（DHCP）並重新取得租約…');
        var restartRes = await sendWanAction('ReStart');
        if (restartRes === 'ok') sawDown = true;
        connectSent = true;
        await delay(1500);
      }'''
assert t.count(old)==1, t.count(old)
t=t.replace(old,new,1)
p.write_text(t,encoding='utf-8',newline='\n')
print('app.js patched', p.stat().st_size)
# sync production files
dest=b/'extracted'/'rootfs'/'htdocs'/'web'/'nexus'
for f in ['app.js','styles.css','api.php','api.sh','blockctl.sh','blockd.sh','schedctl.sh']:
    shutil.copyfile(b/'nexus'/f,dest/f)
    print('synced',f,(dest/f).stat().st_size)
# fix doc typo + add grace note
d=b/'docs'/'11-scheduled-block-and-wan-ip.md'
dt=d.read_text(encoding='utf-8')
dt=dt.replace('要求曾经斷線','要求曾經斷線')
dt=dt.replace('送出指令後每 1.5 秒輪詢','送出指令後若 HTTP 回應因 WAN 重啟而短暫中斷，UI 會視為指令可能已送出並繼續輪詢，不會立即誤報失敗；每 1.5 秒輪詢')
dt=dt.replace('正式檔案大小：`app.js` 185709','正式檔案大小：`app.js` 185xxx')
d.write_text(dt,encoding='utf-8',newline='\n')
print('doc updated')