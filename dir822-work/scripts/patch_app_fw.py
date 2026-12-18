import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
def rep(old,new):
    global t
    if old not in t: raise SystemExit('NOT FOUND: '+old[:100])
    t=t.replace(old,new,1)

rep("""      '<div class="field"><label>來源 IP（起始）</label><input name="srcStart" value="" placeholder="0.0.0.0"></div>' +
      '<div class="field"><label>來源 IP（結束）</label><input name="srcEnd" value="" placeholder="255.255.255.255"></div>' +
      '<div class="field"><label>目的 IP（起始）</label><input name="destStart" value="" placeholder="0.0.0.0"></div>' +
      '<div class="field"><label>協定</label><select name="protocol"><option value="Any">Any</option><option value="TCP">TCP</option><option value="UDP">UDP</option><option value="ICMP">ICMP</option></select></div>' +
      '<div class="field"><label>連接埠起始</label><input name="portStart" value="0"></div>' +
      '<div class="field"><label>連接埠結束</label><input name="portEnd" value="0"></div>' +""",
"""      '<div class="field"><label>來源 IP（起始）</label><input name="srcStart" value="' + esc(prefix + '.1') + '"></div>' +
      '<div class="field"><label>來源 IP（結束）</label><input name="srcEnd" value="' + esc(prefix + '.254') + '"></div>' +
      '<div class="field"><label>目的 IP（起始）</label><input name="destStart" value="' + esc(prefix + '.1') + '"></div>' +
      '<div class="field"><label>目的 IP（結束）</label><input name="destEnd" value="' + esc(prefix + '.254') + '"></div>' +
      '<div class="field"><label>協定</label><select name="protocol"><option value="Any">Any</option><option value="TCP">TCP</option><option value="UDP">UDP</option></select></div>' +
      '<div class="field"><label>連接埠起始（TCP/UDP 用）</label><input name="portStart" value="" placeholder="例如 80"></div>' +
      '<div class="field"><label>連接埠結束（TCP/UDP 用）</label><input name="portEnd" value="" placeholder="例如 80"></div>' +""")

# compute prefix before openAddFirewall HTML
rep("""  function openAddFirewall() {
    openModal('新增防火牆規則'""",
"""  function openAddFirewall() {
    var lanIp = String((state.network && state.network.ip) || '192.168.0.1');
    var prefix = lanIp.split('.').slice(0, 3).join('.');
    openModal('新增防火牆規則'""")

old_handler = """    if (kind === 'add-firewall') {
      var name = String(fd.get('name') || '').trim();
      if (!name) { toast('請輸入規則名稱', 'error'); return; }
      var srcStart = String(fd.get('srcStart') || '').trim() || '0.0.0.0';
      var srcEnd = String(fd.get('srcEnd') || '').trim() || '255.255.255.255';
      var destStart = String(fd.get('destStart') || '').trim() || '0.0.0.0';
      if (!ipValid(srcStart) || !ipValid(srcEnd) || !ipValid(destStart)) { toast('IP 位址格式不正確', 'error'); return; }
      state.firewall.rules.push({
        name: name,
        status: 'Enable',
        schedule: 'Always',
        srcInterface: String(fd.get('srcInterface') || 'WAN'),
        srcStart: srcStart,
        srcEnd: srcEnd,
        destInterface: String(fd.get('destInterface') || 'LAN'),
        destStart: destStart,
        destEnd: '255.255.255.255',
        protocol: String(fd.get('protocol') || 'Any'),
        portStart: String(fd.get('portStart') || '0') || '0',
        portEnd: String(fd.get('portEnd') || '0') || '0'
      });
      closeModal();
      await saveFirewall(false);
      return;
    }"""
new_handler = """    if (kind === 'add-firewall') {
      var name = String(fd.get('name') || '').trim();
      if (!name) { toast('請輸入規則名稱', 'error'); return; }
      var srcStart = String(fd.get('srcStart') || '').trim();
      var srcEnd = String(fd.get('srcEnd') || '').trim();
      var destStart = String(fd.get('destStart') || '').trim();
      var destEnd = String(fd.get('destEnd') || '').trim();
      if (!ipValid(srcStart) || !ipValid(srcEnd) || !ipValid(destStart) || !ipValid(destEnd)) { toast('IP 位址格式不正確', 'error'); return; }
      var badIp = [srcStart, srcEnd, destStart, destEnd].some(function (ip) { return ip === '0.0.0.0' || ip === '255.255.255.255'; });
      if (badIp) { toast('路由器不接受 0.0.0.0 或 255.255.255.255，請輸入實際 IP 範圍', 'error'); return; }
      var ipNum = function (ip) { return ip.split('.').reduce(function (a, b) { return a * 256 + Number(b); }, 0); };
      if (ipNum(srcStart) > ipNum(srcEnd)) { toast('來源 IP 起始不可大於結束', 'error'); return; }
      if (ipNum(destStart) > ipNum(destEnd)) { toast('目的 IP 起始不可大於結束', 'error'); return; }
      var proto = String(fd.get('protocol') || 'Any');
      var portStart = String(fd.get('portStart') || '').trim();
      var portEnd = String(fd.get('portEnd') || '').trim();
      if (proto === 'Any') { portStart = ''; portEnd = ''; }
      else if (portStart || portEnd) {
        if (!portStart) portStart = portEnd;
        if (!portEnd) portEnd = portStart;
        if (!/^\\d+$/.test(portStart) || !/^\\d+$/.test(portEnd)) { toast('連接埠格式不正確', 'error'); return; }
        if (Number(portStart) < 1 || Number(portEnd) > 65535 || Number(portStart) > Number(portEnd)) { toast('連接埠需介於 1–65535，且起始不可大於結束', 'error'); return; }
      }
      state.firewall.rules.push({
        name: name,
        status: 'Enable',
        schedule: 'Always',
        srcInterface: String(fd.get('srcInterface') || 'WAN'),
        srcStart: srcStart,
        srcEnd: srcEnd,
        destInterface: String(fd.get('destInterface') || 'LAN'),
        destStart: destStart,
        destEnd: destEnd,
        protocol: proto,
        portStart: portStart,
        portEnd: portEnd
      });
      closeModal();
      await saveFirewall(false);
      return;
    }"""
rep(old_handler, new_handler)

# buildIPv4FirewallInner fallback ports empty not 0
rep("""        '<PortRangeStart>' + xmlEsc(r.portStart || '0') + '</PortRangeStart>' +
        '<PortRangeEnd>' + xmlEsc(r.portEnd || r.portStart || '0') + '</PortRangeEnd></IPv4FirewallRule>';""",
"""        '<PortRangeStart>' + xmlEsc(r.portStart || '') + '</PortRangeStart>' +
        '<PortRangeEnd>' + xmlEsc(r.portEnd || r.portStart || '') + '</PortRangeEnd></IPv4FirewallRule>';""")

p.write_text(t, encoding='utf-8', newline='\n')
print('patched', len(t))
