import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
def rep(old,new):
    global t
    if old not in t: raise SystemExit('NOT FOUND: '+old[:120])
    t=t.replace(old,new,1)

# helper parse adv inserted before loadDevice
rep("""  /* ================= Data loaders ================= */
  async function loadDevice() {""",
"""  /* ================= Data loaders ================= */
  function parseAdvNetwork(resp) {
    if (!resp) return;
    state.advNetwork = {
      UPNP: boolOf(txt(resp, 'UPNP')),
      MulticastIPv4: boolOf(txt(resp, 'MulticastIPv4')),
      MulticastIPv6: boolOf(txt(resp, 'MulticastIPv6')),
      WANPortSpeed: txt(resp, 'WANPortSpeed') || 'Auto'
    };
  }
  async function loadDevice() {""")

rep("""      hnap('GetWanStatus'),
      hnap('GetFirmwareSettings')
    ]);""",
"""      hnap('GetWanStatus'),
      hnap('GetFirmwareSettings'),
      hnap('GetAdvNetworkSettings')
    ]);""")

rep("""    var fw = results[6].status === 'fulfilled' ? results[6].value : null;
    if (d) {""",
"""    var fw = results[6].status === 'fulfilled' ? results[6].value : null;
    if (results[7] && results[7].status === 'fulfilled') parseAdvNetwork(results[7].value);
    if (d) {""")

# loadLan add fetch
rep("""      hnap('GetGuestZoneRouterSettings'),
      hnap('GetClientInfo')
    ]);
    if (results[0].status === 'fulfilled') {""",
"""      hnap('GetGuestZoneRouterSettings'),
      hnap('GetClientInfo'),
      hnap('GetAdvNetworkSettings')
    ]);
    if (results[0].status === 'fulfilled') {""")

rep("""    if (results[3].status === 'fulfilled') state.clients = parseClients(results[3].value);
    var prefix = (state.network.ip || '192.168.0.1').split('.').slice(0, 3).join('.');""",
"""    if (results[3].status === 'fulfilled') state.clients = parseClients(results[3].value);
    if (results[4] && results[4].status === 'fulfilled') parseAdvNetwork(results[4].value);
    var prefix = (state.network.ip || '192.168.0.1').split('.').slice(0, 3).join('.');""")

# renderLan fields
rep("""      '<div class="field"><label>廣播（Broadcast）</label>' + switchHtml(!!net.broadcast, 'network.broadcast') + '</div>' +
      '</div>' +""",
"""      '<div class="field"><label>廣播（Broadcast）</label>' + switchHtml(!!net.broadcast, 'network.broadcast') + '</div>' +
      '</div>' +
      '<div class="card-sub" style="margin:16px 0 8px;font-weight:600">進階網路設定（SetAdvNetworkSettings）</div>' +
      '<div class="form-grid">' +
      '<div class="field"><label>UPnP</label>' + switchHtml(!!((state.advNetwork || {}).UPNP), 'advNetwork.UPNP') + '</div>' +
      '<div class="field"><label>Multicast IPv4</label>' + switchHtml(!!((state.advNetwork || {}).MulticastIPv4), 'advNetwork.MulticastIPv4') + '</div>' +
      '<div class="field"><label>Multicast IPv6</label>' + switchHtml(!!((state.advNetwork || {}).MulticastIPv6), 'advNetwork.MulticastIPv6') + '</div>' +
      '<div class="field"><label>WAN 連接埠速度</label><select data-model="advNetwork.WANPortSpeed">' +
        ['Auto', '100Mbps', '10Mbps'].map(function (o) { return '<option value="' + o + '"' + (((state.advNetwork || {}).WANPortSpeed || 'Auto') === o ? ' selected' : '') + '>' + o + '</option>'; }).join('') +
      '</select></div>' +
      '</div>' +""")

# saveLan payloads
rep("""    var inner1 = '<IPAddress>' + xmlEsc(n.ip) + '</IPAddress><SubnetMask>' + xmlEsc(n.mask) + '</SubnetMask>' +""",
"""    var adv = state.advNetwork || { UPNP: true, MulticastIPv4: true, MulticastIPv6: true, WANPortSpeed: 'Auto' };
    var inner0 = '<UPNP>' + (adv.UPNP ? 'true' : 'false') + '</UPNP><MulticastIPv4>' + (adv.MulticastIPv4 ? 'true' : 'false') + '</MulticastIPv4>' +
      '<MulticastIPv6>' + (adv.MulticastIPv6 ? 'true' : 'false') + '</MulticastIPv6><WANPortSpeed>' + xmlEsc(adv.WANPortSpeed || 'Auto') + '</WANPortSpeed>';
    var inner1 = '<IPAddress>' + xmlEsc(n.ip) + '</IPAddress><SubnetMask>' + xmlEsc(n.mask) + '</SubnetMask>' +""")

rep("""    try {
      await hnapSet('SetNetworkSettings', inner1);
      await hnapSet('SetRouterLanSettings', inner2);
      addEvent('已儲存 LAN / DHCP 設定', 'ok');
      toast('LAN 設定已儲存；若變更了 IP 位址，請改用新 IP 連線', 'ok');
      await loadLan();
      renderPage();""",
"""    try {
      await hnapSet('SetAdvNetworkSettings', inner0);
      await hnapSet('SetNetworkSettings', inner1);
      await hnapSet('SetRouterLanSettings', inner2);
      if (ipChanged) {
        try { await hnapSet('Reboot', ''); } catch (e) { /* Reboot 可能直接中斷連線 */ }
      }
      addEvent('已儲存 LAN / DHCP 設定', 'ok');
      toast(ipChanged ? 'LAN 設定已儲存，路由器正在重新啟動' : 'LAN 設定已儲存', 'ok');
      if (!ipChanged) { await loadLan(); renderPage(); }""")

p.write_text(t, encoding='utf-8', newline='\n')
print('patched', len(t))
