import pathlib, re
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
p=b/'app.js'
t=p.read_text(encoding='utf-8')
def rep(old,new,label):
    global t
    assert old in t, 'NOT FOUND: '+label
    t=t.replace(old,new,1)
    print('ok', label)

rep("    trafficMon: { conns: {}, totals: {}, rates: {}, history: {}, lastAt: 0, ready: false },\n    toolLog: loadToolLog(),",
    "    trafficMon: { conns: {}, totals: {}, rates: {}, history: {}, lastAt: 0, ready: false },\n    blocks: {},\n    toolLog: loadToolLog(),", 'state.blocks')

rep("  var trafficTimer = null;\n", "  var trafficTimer = null;\n  var blockTimer = null;\n", 'blockTimer var')

old_load = """  async function loadClients() {
    var results = await Promise.allSettled([
      hnap('GetClientInfo'),
      hnap('GetMACFilters2')
    ]);
    if (results[0].status === 'fulfilled') state.clients = parseClients(results[0].value);
    if (results[1].status === 'fulfilled') {
      var mf = results[1].value;
      state.macfilters = {
        enabled: boolOf(txt(mf, 'Enabled')),
        allow: boolOf(txt(mf, 'IsAllowList')),
        list: allByName(mf, 'MACInfo').map(function (n) {
          return { name: txt(n, 'DeviceName'), mac: txt(n, 'MacAddress') };
        }).filter(function (x) { return x.mac; })
      };
    }
  }
"""
new_load = """  async function loadClients() {
    var results = await Promise.allSettled([
      hnap('GetClientInfo'),
      hnap('GetMACFilters2'),
      apiCall('block', 'list')
    ]);
    if (results[0].status === 'fulfilled') state.clients = parseClients(results[0].value);
    if (results[1].status === 'fulfilled') {
      var mf = results[1].value;
      state.macfilters = {
        enabled: boolOf(txt(mf, 'Enabled')),
        allow: boolOf(txt(mf, 'IsAllowList')),
        list: allByName(mf, 'MACInfo').map(function (n) {
          return { name: txt(n, 'DeviceName'), mac: txt(n, 'MacAddress') };
        }).filter(function (x) { return x.mac; })
      };
    }
    if (results[2].status === 'fulfilled') state.blocks = parseBlockList(results[2].value);
  }
"""
rep(old_load,new_load,'loadClients')

block_helpers = """  function parseBlockList(text) {
    var out = {};
    var now = Date.now();
    String(text || '').split(/\\r?\\n/).forEach(function (line) {
      line = String(line).trim();
      if (line.indexOf('block=') !== 0) return;
      var parts = line.slice(6).split('|');
      var mac = String(parts[0] || '').toLowerCase();
      var sec = Number(parts[1]);
      if (!mac || !(sec > 0)) return;
      out[mac] = { sec: sec, ip: parts[2] || '', at: now };
    });
    return out;
  }
  function blockActiveKeys() {
    return Object.keys(state.blocks || {}).sort().join(',');
  }
  function blockRemaining(mac) {
    var b = state.blocks && state.blocks[String(mac || '').toLowerCase()];
    if (!b) return 0;
    var elapsed = Math.floor((Date.now() - b.at) / 1000);
    var rem = b.sec - Math.max(0, elapsed);
    return rem > 0 ? rem : 0;
  }
  function fmtBlockCountdown(sec) {
    sec = Math.max(0, Math.floor(Number(sec) || 0));
    var h = Math.floor(sec / 3600);
    var m = Math.floor((sec % 3600) / 60);
    var s = sec % 60;
    return (h > 0 ? h + ':' : '') + ('0' + m).slice(-2) + ':' + ('0' + s).slice(-2);
  }
  async function loadBlocks() {
    var before = blockActiveKeys();
    var raw = await apiCall('block', 'list');
    state.blocks = parseBlockList(raw);
    if (state.page === 'clients') {
      if (blockActiveKeys() !== before) updateClientsTable();
      updateBlockCountdown();
    }
  }
  function updateBlockCountdown() {
    if (state.page !== 'clients') return;
    var els = document.querySelectorAll('[data-block-remaining]');
    for (var i = 0; i < els.length; i++) {
      var mac = els[i].getAttribute('data-block-remaining');
      var rem = blockRemaining(mac);
      if (rem > 0) els[i].textContent = '\\u5269\\u9918 ' + fmtBlockCountdown(rem);
      else els[i].textContent = '\\u5373\\u5c07\\u89e3\\u9664';
    }
  }
  function startBlockTicker() {
    stopBlockTicker();
    blockTimer = setInterval(function () {
      if (state.page === 'clients' && !document.hidden) updateBlockCountdown();
    }, 1000);
  }
  function stopBlockTicker() {
    if (blockTimer) {
      clearInterval(blockTimer);
      blockTimer = null;
    }
  }

"""
rep("  function newTrafficMon() {", block_helpers + "  function newTrafficMon() {", 'block helpers')

# Replace renderClients function block using boundaries
start = t.index("  function renderClients() {")
end = t.index("  /* ================= Internet ================= */", start)
new_render = """  function renderClientRow(c, cidx) {
    var blocked = state.macfilters.list.some(function (m) { return m.mac.toLowerCase() === c.mac.toLowerCase(); });
    var macKey = String(c.mac || '').toLowerCase();
    var rem = blockRemaining(macKey);
    var netBlocked = rem > 0 && state.blocks && state.blocks[macKey];
    var badges = '';
    if (blocked) badges += ' \\u00b7 <span class="badge amber">MAC \\u5c01\\u9396\\u4e2d</span>';
    if (netBlocked) badges += ' \\u00b7 <span class="badge red">\\u4e0a\\u7db2\\u5c01\\u9396\\u4e2d</span>';
    var blockAction = '';
    if (netBlocked) {
      blockAction = '<span class="badge amber"><span data-block-remaining="' + esc(macKey) + '">\\u5269\\u9918 ' + fmtBlockCountdown(rem) + '</span></span>' +
        '<button class="btn btn-sm btn-ghost" data-action="unblock-client" data-index="' + cidx + '">\\u89e3\\u9664\\u5c01\\u9396</button>';
    } else {
      blockAction = '<button class="btn btn-sm btn-ghost" data-action="block-client" data-index="' + cidx + '">\\u66ab\\u6642\\u5c01\\u9396</button>';
    }
    return '<tr><td><div style="display:flex;align-items:center;gap:10px"><div class="wifi-band-icon">' + icon(clientIcon(c)) + '</div><div><strong>' + esc(c.nickname || c.deviceName || c.mac) + '</strong><div style="color:var(--muted,#94a3b8);font-size:12px">' + esc(c.deviceName || '\\u672a\\u77e5\\u88dd\\u7f6e') + badges + '</div></div></div></td>' +
      '<td class="mono">' + esc(c.ip || '\\u2014') + '</td><td class="mono">' + esc(c.mac) + '</td><td>' + esc(clientConn(c)) + '</td><td>' + esc(clientSignal(c)) + '</td><td class="mono">' + esc(c.reserveIP || '\\u2014') + '</td>' +
      '<td style="text-align:right"><div style="display:inline-flex;align-items:center;gap:6px;flex-wrap:wrap;justify-content:flex-end">' + blockAction +
      '<button class="btn btn-sm btn-ghost" data-action="edit-client" data-index="' + cidx + '">' + icon('save') + '\\u7de8\\u8f2f</button></div></td></tr>';
  }

  function updateClientsTable() {
    var body = document.getElementById('clientsBody');
    if (!body) return;
    var list = clientFiltered();
    body.innerHTML = list.length ? list.map(function (c) {
      return renderClientRow(c, state.clients.indexOf(c));
    }).join('') : '<tr><td colspan="7" style="text-align:center;padding:30px;color:var(--muted,#94a3b8)">\\u6c92\\u6709\\u7b26\\u5408\\u7684\\u88dd\\u7f6e</td></tr>';
  }

  function renderClients() {
    var list = clientFiltered();
    var html = '<div class="page">';
    html += pageHead('\\u9023\\u7dda\\u88dd\\u7f6e', '\\u8def\\u7531\\u5668\\u770b\\u5230\\u7684\\u7528\\u6236\\u7aef\\u6e05\\u55ae\\uff0c\\u53ef\\u8a2d\\u5b9a\\u986f\\u793a\\u540d\\u7a31\\u8207\\u975c\\u614b IP \\u4fdd\\u7559', '<button class="btn" data-action="refresh">' + icon('refresh') + '\\u91cd\\u65b0\\u6574\\u7406</button>');
    html += '<div class="card traffic-card"><div class="card-head"><div><h3 class="card-title">' + icon('activity') + '\\u88dd\\u7f6e\\u6d41\\u91cf\\u76e3\\u63a7</h3><p class="card-sub">\\u6bcf\\u53f0\\u7528\\u6236\\u7aef\\u7684\\u5373\\u6642\\u4e0a\\u50b3\\uff0f\\u4e0b\\u8f09\\u901f\\u7387\\u3001\\u672c\\u6b21\\u7d2f\\u8a08\\u6d41\\u91cf\\u8207\\u8da8\\u52e2</p></div>' +
      '<div class="card-actions"><button class="btn btn-sm" data-action="reset-traffic">\\u91cd\\u8a2d\\u7d2f\\u8a08</button></div></div>' +
      '<div class="card-body"><div class="table-wrap"><table class="table traffic-table"><thead><tr><th>\\u88dd\\u7f6e</th><th>\\u4e0a\\u50b3\\u901f\\u7387</th><th>\\u4e0b\\u8f09\\u901f\\u7387</th><th>\\u672c\\u6b21\\u7d2f\\u8a08\\uff08\\u4e0a\\u50b3\\uff0f\\u4e0b\\u8f09\\uff09</th><th>\\u8da8\\u52e2\\uff08<span style="color:#67e8f9">\\u4e0b\\u8f09</span>\\uff0f<span style="color:#86efac">\\u4e0a\\u50b3</span>\\uff09</th></tr></thead><tbody id="trafficBody"><tr><td colspan="5" class="traffic-empty">\\u7b49\\u5f85\\u7b2c\\u4e00\\u6b21\\u53d6\\u6a23\\u2026</td></tr></tbody></table></div><p class="traffic-hint" id="trafficMeta">\\u4ee5 conntrack \\u9023\\u7dda\\u8a08\\u6578\\u4f30\\u7b97\\uff0c\\u7d04\\u6bcf 2 \\u79d2\\u66f4\\u65b0\\uff1b\\u6975\\u77ed\\u9023\\u7dda\\u53ef\\u80fd\\u6f0f\\u8a08\\u3002</p></div></div>';
    html += '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('users') + '\\u7528\\u6236\\u7aef\\u6e05\\u55ae</h3><p class="card-sub">\\u5171 ' + state.clients.length + ' \\u53f0 \\u00b7 \\u76ee\\u524d\\u986f\\u793a ' + list.length + ' \\u53f0</p></div>' +
      '<div class="card-actions"><div class="input-wrap"><span class="input-icon">' + icon('search') + '</span><input class="input" id="clientSearch" placeholder="\\u641c\\u5c0b\\u540d\\u7a31\\u3001IP \\u6216 MAC" value="' + esc(state.filters.search) + '"></div></div></div>' +
      '<div class="card-body"><div class="chips" style="margin-bottom:14px">' +
      ['all', 'wired', 'wifi'].map(function (f) {
        var label = { all: '\\u5168\\u90e8', wired: '\\u6709\\u7dda', wifi: 'Wi-Fi' }[f];
        return '<button class="chip ' + (state.filters.clients === f ? 'active' : '') + '" data-action="filter-clients" data-filter="' + f + '">' + label + '</button>';
      }).join('') +
      '</div>' +
      '<div class="table-wrap"><table class="table"><thead><tr><th>\\u88dd\\u7f6e</th><th>IP \\u4f4d\\u5740</th><th>MAC \\u4f4d\\u5740</th><th>\\u9023\\u7dda</th><th>\\u8a0a\\u865f</th><th>\\u4fdd\\u7559 IP</th><th style="text-align:right">\\u64cd\\u4f5c</th></tr></thead><tbody id="clientsBody">' +
      (list.length ? list.map(function (c) {
        return renderClientRow(c, state.clients.indexOf(c));
      }).join('') : '<tr><td colspan="7" style="text-align:center;padding:30px;color:var(--muted,#94a3b8)">\\u6c92\\u6709\\u7b26\\u5408\\u7684\\u88dd\\u7f6e</td></tr>') +
      '</tbody></table></div></div></div></div>';
    return html;
  }

"""
t = t[:start] + new_render + t[end:]
print('ok renderClients')

# Input handler replace
start = t.index("  document.addEventListener('input', function (ev) {")
end = t.index("  document.addEventListener('submit', async function (ev) {", start)
new_input = """  document.addEventListener('input', function (ev) {
    var el = ev.target;
    if (el && el.id === 'clientSearch') {
      state.filters.search = el.value;
      if (state.page === 'clients') updateClientsTable();
    }
  });

"""
t = t[:start] + new_input + t[end:]
print('ok input listener')

# start/stop traffic polling replace
old_poll = """  function startTrafficPolling() {
    stopTrafficPolling();
    var mon = state.trafficMon || (state.trafficMon = newTrafficMon());
    mon.conns = {};
    mon.ready = false;
    mon.lastAt = 0;
    mon.rates = {};
    loadTraffic().catch(function () {});
    trafficTimer = setInterval(async function () {
      if (state.page !== 'clients' || document.hidden) return;
      try {
        await loadTraffic();
      } catch (e) {
        // keep silent while router is busy / unreachable
      }
    }, 2000);
  }
  function stopTrafficPolling() {
    if (trafficTimer) {
      clearInterval(trafficTimer);
      trafficTimer = null;
    }
    if (state.trafficMon) {
      state.trafficMon.conns = {};
      state.trafficMon.ready = false;
      state.trafficMon.lastAt = 0;
      state.trafficMon.rates = {};
    }
  }
"""
new_poll = """  function startTrafficPolling() {
    stopTrafficPolling();
    var mon = state.trafficMon || (state.trafficMon = newTrafficMon());
    mon.conns = {};
    mon.ready = false;
    mon.lastAt = 0;
    mon.rates = {};
    loadTraffic().catch(function () {});
    loadBlocks().catch(function () {});
    trafficTimer = setInterval(function () {
      if (state.page !== 'clients' || document.hidden) return;
      Promise.allSettled([loadTraffic(), loadBlocks()]);
    }, 2000);
    startBlockTicker();
  }
  function stopTrafficPolling() {
    if (trafficTimer) {
      clearInterval(trafficTimer);
      trafficTimer = null;
    }
    stopBlockTicker();
    if (state.trafficMon) {
      state.trafficMon.conns = {};
      state.trafficMon.ready = false;
      state.trafficMon.lastAt = 0;
      state.trafficMon.rates = {};
    }
  }
"""
rep(old_poll,new_poll,'traffic polling')

# Click actions insert
rep("    if (action === 'edit-client') {\n      openEditClient(Number(el.getAttribute('data-index')));\n      return;\n    }",
    "    if (action === 'block-client') {\n      openBlockClient(Number(el.getAttribute('data-index')));\n      return;\n    }\n    if (action === 'unblock-client') {\n      await doUnblockClient(el, Number(el.getAttribute('data-index')));\n      return;\n    }\n    if (action === 'edit-client') {\n      openEditClient(Number(el.getAttribute('data-index')));\n      return;\n    }", 'click block actions')

# Insert block modal functions before openAddLease
block_fn = """  function openBlockClient(index) {
    var c = state.clients[index];
    if (!c) return;
    var name = c.nickname || c.deviceName || c.mac;
    openModal('\\u66ab\\u6642\\u5c01\\u9396\\u4e0a\\u7db2', esc(name) + ' \\u00b7 ' + esc(c.mac) + (c.ip ? ' \\u00b7 ' + esc(c.ip) : ''), '<form data-form="block-client" data-index="' + index + '"><div class="modal-body">' +
      '<div class="banner warn"><strong>\\u53ea\\u5c01\\u9396\\u5c0d\\u5916\\u7db2\\u969b\\u7db2\\u8def\\u3002</strong><br>\\u5c01\\u9396\\u671f\\u9593\\u6b64\\u88dd\\u7f6e\\u4ecd\\u53ef\\u9023\\u7dda\\u5340\\u7db2\\uff08LAN\\uff09\\u8207\\u8def\\u7531\\u5668\\u7ba1\\u7406\\u9801\\uff1b\\u8def\\u7531\\u5668\\u6703\\u4ee5 MAC \\u4f4d\\u5740\\u963b\\u64cb\\u5b83\\u7684\\u8f49\\u9001\\u6d41\\u91cf\\uff0c\\u5230\\u671f\\u81ea\\u52d5\\u89e3\\u9664\\u3002\\u8b8a\\u66f4\\u6216\\u507d\\u9020 MAC \\u4f4d\\u5740\\u53ef\\u9080\\u904e\\u3002</div>' +
      '<div class="form-grid" style="margin-top:14px"><div class="field span-2"><label>\\u5c01\\u9396\\u6642\\u9593</label><div style="display:flex;gap:8px;flex-wrap:wrap">' +
      '<button type="submit" name="duration" value="600" class="btn">10 \\u5206\\u9418</button>' +
      '<button type="submit" name="duration" value="1800" class="btn">30 \\u5206\\u9418</button>' +
      '<button type="submit" name="duration" value="3600" class="btn">1 \\u5c0f\\u6642</button></div></div>' +
      '<div class="field span-2"><label>\\u81ea\\u8a02\\uff08\\u5206\\u9418\\uff0c1\\u201310080\\uff09</label><div style="display:flex;gap:8px;align-items:center"><input type="number" name="customMinutes" min="1" max="10080" placeholder="\\u4f8b\\u5982 120" style="max-width:160px"><button type="submit" name="duration" value="custom" class="btn btn-primary">\\u81ea\\u8a02\\u5c01\\u9396</button></div></div></div>' +
      '<p class="traffic-hint" style="margin-top:10px">\\u4e0a\\u9650 7 \\u5929\\uff0810080 \\u5206\\u9418\\uff09\\u3002\\u5c01\\u9396\\u72c0\\u614b\\u6703\\u5beb\\u5165\\u8def\\u7531\\u5668\\u8a2d\\u5b9a\\uff0c\\u91cd\\u958b\\u6a5f\\u5f8c\\u4ecd\\u6703\\u7dad\\u6301\\u3002</p></div>' +
      '<div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">\\u53d6\\u6d88</button></div></form>');
  }
  async function doBlockClient(index, seconds, btn) {
    var c = state.clients[index];
    if (!c || !c.mac) { toast('\\u627e\\u4e0d\\u5230\\u88dd\\u7f6e', 'error'); return; }
    if (!(seconds > 0) || seconds > 604800 || Math.floor(seconds) !== seconds) { toast('\\u5c01\\u9396\\u6642\\u9593\\u9700\\u4ecb\\u65bc 1 \\u5206\\u9418\\u5230 7 \\u5929', 'error'); return; }
    if (btn) busy(btn, true, '\\u8a2d\\u5b9a\\u4e2d\\u2026');
    try {
      var res = await apiCall('block', 'add:' + c.mac.toLowerCase() + ':' + seconds + ':' + (c.ip || '-'));
      if (String(res).indexOf('ok=1') < 0) {
        var msg = String(res);
        if (msg.indexOf('invalid_mac') >= 0) msg = 'MAC \\u4f4d\\u5740\\u683c\\u5f0f\\u4e0d\\u6b63\\u78ba';
        else if (msg.indexOf('invalid_minutes') >= 0) msg = '\\u5c01\\u9396\\u6642\\u9593\\u4e0d\\u6b63\\u78ba';
        else if (msg.indexOf('busy') >= 0) msg = '\\u8def\\u7531\\u5668\\u5fd9\\u7dda\\u4e2d\\uff0c\\u8acb\\u7a0d\\u5f8c\\u518d\\u8a66';
        toast('\\u5c01\\u9396\\u5931\\u6557\\uff1a' + msg, 'error');
        if (btn) busy(btn, false);
        return;
      }
      closeModal();
      await loadBlocks();
      if (state.page === 'clients') updateClientsTable();
      var mins = Math.round(seconds / 60);
      addEvent('\\u5df2\\u66ab\\u6642\\u5c01\\u9396 ' + (c.nickname || c.deviceName || c.mac) + ' \\u4e0a\\u7db2 ' + mins + ' \\u5206\\u9418', 'warn');
      toast('\\u5df2\\u5c01\\u9396 ' + (c.nickname || c.deviceName || c.mac) + ' \\u4e0a\\u7db2\\uff0c' + mins + ' \\u5206\\u9418\\u5f8c\\u81ea\\u52d5\\u89e3\\u9664', 'ok');
    } catch (e) {
      toast('\\u5c01\\u9396\\u5931\\u6557\\uff1a' + (e.message || e), 'error');
      if (btn) busy(btn, false);
    }
  }
  async function doUnblockClient(btn, index) {
    var c = state.clients[index];
    if (!c || !c.mac) return;
    if (btn) busy(btn, true, '\\u89e3\\u9664\\u4e2d\\u2026');
    try {
      var res = await apiCall('block', 'remove:' + c.mac.toLowerCase());
      if (String(res).indexOf('ok=1') < 0) {
        toast('\\u89e3\\u9664\\u5c01\\u9396\\u5931\\u6557\\uff1a' + String(res), 'error');
        if (btn) busy(btn, false);
        return;
      }
      await loadBlocks();
      if (state.page === 'clients') updateClientsTable();
      addEvent('\\u5df2\\u89e3\\u9664 ' + (c.nickname || c.deviceName || c.mac) + ' \\u4e0a\\u7db2\\u5c01\\u9396', 'ok');
      toast('\\u5df2\\u89e3\\u9664\\u4e0a\\u7db2\\u5c01\\u9396', 'ok');
    } catch (e) {
      toast('\\u89e3\\u9664\\u5c01\\u9396\\u5931\\u6557\\uff1a' + (e.message || e), 'error');
      if (btn) busy(btn, false);
    }
  }
"""
rep("  function openAddLease() {", block_fn + "  function openAddLease() {", 'block modal functions')

# Submit handler branch
rep("    if (kind === 'edit-client') {\n      var idx = Number(form.getAttribute('data-index'));",
    "    if (kind === 'block-client') {\n      var bi = Number(form.getAttribute('data-index'));\n      var dur = String(fd.get('duration') || '');\n      var sec = 0;\n      if (dur === 'custom') {\n        var mins = Number(String(fd.get('customMinutes') || '').trim());\n        if (!isFinite(mins) || Math.floor(mins) !== mins || mins < 1 || mins > 10080) { toast('\\u81ea\\u8a2d\\u5206\\u9418\\u6578\\u9700\\u70ba 1\\u201310080 \\u7684\\u6574\\u6578', 'error'); return; }\n        sec = mins * 60;\n      } else if (dur === '600' || dur === '1800' || dur === '3600') {\n        sec = Number(dur);\n      } else {\n        toast('\\u8acb\\u9078\\u64c7\\u6216\\u8f38\\u5165\\u5c01\\u9396\\u6642\\u9593', 'error'); return;\n      }\n      await doBlockClient(bi, sec, ev.submitter || null);\n      return;\n    }\n    if (kind === 'edit-client') {\n      var idx = Number(form.getAttribute('data-index'));", 'submit block-client')

p.write_text(t,encoding='utf-8',newline='\n')
print('app.js written', len(t.encode('utf-8')))
