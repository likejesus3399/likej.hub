import pathlib
p=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\nexus\\app.js')
t=p.read_text(encoding='utf-8')
def rep(old,new,count=1):
    global t
    if old not in t:
        raise SystemExit('NOT FOUND: '+old[:80])
    t=t.replace(old,new,count)

rep("var opts = band === '5' ? [['0', '自動 (20/40/80 MHz)'], ['1', '自動 (20/40/80 MHz)'], ['2', '80 MHz']] : [['0', '自動 (20/40 MHz)'], ['1', '20 MHz'], ['2', '40 MHz']];",
    "var opts = band === '5' ? [['0', 'Auto 20/40 MHz'], ['1', 'Auto 20/40/80 MHz']] : [['20', '20 MHz'], ['0', 'Auto 20/40 MHz']];")

rep("<thead><tr><th>啟用</th><th>名稱</th><th>外部連接埠</th><th>內部 IP</th><th>內部連接埠</th><th style=\"text-align:right\">操作</th></tr></thead><tbody>' +",
    "<thead><tr><th>啟用</th><th>名稱</th><th>TCP 連接埠</th><th>UDP 連接埠</th><th>內部 IP</th><th style=\"text-align:right\">操作</th></tr></thead><tbody>' +")
rep("""      (state.forwarding.length ? state.forwarding.map(function (r, i) {
        var ext = [r.tcp ? 'TCP ' + r.tcp : '', r.udp ? 'UDP ' + r.udp : ''].filter(Boolean).join(' / ') || '—';
        var intp = '(' + r.ip + ')';
        return '<tr><td>' + switchHtml(!!r.enabled, 'forwarding.' + i + '.enabled') + '</td><td><strong>' + esc(r.desc || '未命名') + '</strong></td><td class="mono">' + esc(ext) + '</td><td class="mono">' + esc(r.ip || '—') + '</td><td>' + esc(intp) + '</td>' +""",
    """      (state.forwarding.length ? state.forwarding.map(function (r, i) {
        return '<tr><td>' + switchHtml(!!r.enabled, 'forwarding.' + i + '.enabled') + '</td><td><strong>' + esc(r.desc || '未命名') + '</strong></td><td class="mono">' + esc(r.tcp || '—') + '</td><td class="mono">' + esc(r.udp || '—') + '</td><td class="mono">' + esc(r.ip || '—') + '</td>' +""")

rep("['all', 'wired', 'wifi', 'blocked'].map(function (f) {\n        var label = { all: '全部', wired: '有線', wifi: 'Wi-Fi', blocked: '已封鎖' }[f];",
    "['all', 'wired', 'wifi'].map(function (f) {\n        var label = { all: '全部', wired: '有線', wifi: 'Wi-Fi' }[f];")

# orig LAN values for change detection
rep("state.network.rangeEndFull = prefix + '.' + (state.network.rangeEnd || '199');",
    "state.network.rangeEndFull = prefix + '.' + (state.network.rangeEnd || '199');\n    state.network._origIp = state.network.ip;\n    state.network._origMask = state.network.mask;")

old_lan = """  async function saveLan(btn) {
    var n = state.network;
    var rl = state.routerLan;
    if (!ipValid(n.ip) || !ipValid(n.mask)) { toast('LAN IP 或子網路遮罩格式不正確', 'error'); return; }
    var start = String(n.rangeStartFull || '').split('.').pop();
    var end = String(n.rangeEndFull || '').split('.').pop();
    if (!/^\\d+$/.test(start) || !/^\\d+$/.test(end)) { toast('DHCP 起訖 IP 格式不正確', 'error'); return; }
    var changed = (n.ip !== (state.routerLan._origIp || n.ip));
"""
new_lan = """  async function saveLan(btn, skipConfirm) {
    var n = state.network;
    var rl = state.routerLan;
    if (!ipValid(n.ip) || !ipValid(n.mask)) { toast('LAN IP 或子網路遮罩格式不正確', 'error'); return; }
    var start = String(n.rangeStartFull || '').split('.').pop();
    var end = String(n.rangeEndFull || '').split('.').pop();
    if (!/^\\d+$/.test(start) || !/^\\d+$/.test(end)) { toast('DHCP 起訖 IP 格式不正確', 'error'); return; }
    var ipChanged = (n.ip !== (state.network._origIp || n.ip)) || (n.mask !== (state.network._origMask || n.mask));
    if (ipChanged && !skipConfirm) {
      openModal('確認變更 LAN 位址', '變更 LAN IP 或子網路遮罩後，路由器可能會重新啟動網路服務，目前的管理連線可能中斷。',
        '<div class="modal-body"><div class="banner warn">新 LAN 位址：<strong>' + esc(n.ip) + ' / ' + esc(n.mask) + '</strong><br>儲存後請改用新位址連線（本機需同網段或重新取得 DHCP）。</div></div>' +
        '<div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">取消</button><button type="button" class="btn btn-danger" data-action="confirm-save-lan">' + icon('save') + '確認儲存</button></div>');
      return;
    }
"""
rep(old_lan,new_lan)

rep("    if (action === 'save-lan') { saveLan(el); return; }",
    "    if (action === 'save-lan') { saveLan(el, false); return; }\n    if (action === 'confirm-save-lan') { closeModal(); saveLan(el, true); return; }")

p.write_text(t, encoding='utf-8', newline='\n')
print('patched app.js', len(t))
