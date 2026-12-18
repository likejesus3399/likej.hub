import pathlib, re, shutil
base = pathlib.Path(r'G:\impl\likej.hub\dir822-work')
nexus = base / 'nexus'
# ---------- api.sh ----------
p = nexus / 'api.sh'
t = p.read_text(encoding='utf-8')
if 'cmd" = "traffic"' not in t:
    needle = 'cmd="$1"\n'
    assert needle in t
    ins = needle + '''if [ "$cmd" = "traffic" ]; then
  cat /proc/net/ip_conntrack 2>/dev/null || cat /proc/net/nf_conntrack 2>/dev/null
  exit 0
fi
'''
    t = t.replace(needle, ins, 1)
    p.write_text(t, encoding='utf-8', newline='\n')
print('api.sh traffic branch:', '"traffic"' in t)

# ---------- api.php ----------
p = nexus / 'api.php'
t = p.read_text(encoding='utf-8')
if 'action == "traffic"' not in t:
    needle = '''  if ($action == "diagnostics") {'''
    assert needle in t
    block = '''  if ($action == "traffic") {
    setattr("/runtime/nexus_api", "get", "sh /var/htdocs/web/nexus/api.sh traffic 2>&1");
    $out = get("", "/runtime/nexus_api");
    del("/runtime/nexus_api");
    echo $out;
  }
'''
    t = t.replace(needle, block + needle, 1)
    p.write_text(t, encoding='utf-8', newline='\n')
print('api.php traffic branch:', 'action == "traffic"' in t)

# ---------- app.js ----------
p = nexus / 'app.js'
t = p.read_text(encoding='utf-8')

# 1) state.trafficMon + trafficTimer
if 'trafficMon:' not in t:
    needle = "    traffic: [],\n"
    assert needle in t
    t = t.replace(needle, needle + "    trafficMon: { conns: {}, totals: {}, rates: {}, history: {}, lastAt: 0, ready: false },\n", 1)
if 'var trafficTimer' not in t:
    needle = "  var pollTimer = null;\n"
    assert needle in t
    t = t.replace(needle, needle + "  var trafficTimer = null;\n", 1)

# 2) fmtBytes after fmtRateShort
if 'function fmtBytes(' not in t:
    needle = "  function fmtMbps(bps) {"
    assert needle in t
    fmt = '''  function fmtBytes(bytes) {
    bytes = Number(bytes) || 0;
    if (bytes < 1024) return bytes.toFixed(0) + ' B';
    if (bytes < 1048576) return (bytes / 1024).toFixed(1) + ' KB';
    if (bytes < 1073741824) return (bytes / 1048576).toFixed(2) + ' MB';
    return (bytes / 1073741824).toFixed(2) + ' GB';
  }
  function newTrafficMon() {
    return { conns: {}, totals: {}, rates: {}, history: {}, lastAt: 0, ready: false };
  }
  function parseConntrack(text) {
    var out = [];
    String(text || '').split(/\\r?\\n/).forEach(function (line) {
      if (!line || line.indexOf('src=') < 0) return;
      var pm = line.match(/^\\s*(\\S+)/);
      var proto = pm ? pm[1] : '?';
      if (proto === 'ipv4' || proto === 'ipv6') {
        var p2 = line.match(/^\\s*(?:ipv4|ipv6)\\s+\\d+\\s+(\\S+)/);
        if (p2) proto = p2[1];
      }
      var tuples = [];
      var rx = /src=(\\d{1,3}(?:\\.\\d{1,3}){3})\\s+dst=(\\d{1,3}(?:\\.\\d{1,3}){3})([^\\n]*?)packets=(\\d+)\\s+bytes=(\\d+)/g;
      var m;
      while ((m = rx.exec(line)) !== null) {
        var extra = m[3] || '';
        var pm2 = extra.match(/sport=(\\d+)\\s+dport=(\\d+)/);
        tuples.push({
          src: m[1],
          dst: m[2],
          sport: pm2 ? pm2[1] : '',
          dport: pm2 ? pm2[2] : '',
          packets: Number(m[4]) || 0,
          bytes: Number(m[5]) || 0
        });
      }
      if (!tuples.length) return;
      var f = tuples[0];
      var key = proto + '|' + f.src + '>' + f.dst + ':' + f.sport + '>' + f.dport;
      out.push({ key: key, tuples: tuples });
    });
    return out;
  }
'''
    t = t.replace(needle, fmt + needle, 1)

# 3) Traffic loader + UI update functions before renderClients
if 'async function loadTraffic(' not in t:
    needle = "  function renderClients() {"
    assert needle in t
    block = '''  async function loadTraffic() {
    var raw = await apiCall('traffic');
    var now = Date.now();
    var mon = state.trafficMon || (state.trafficMon = newTrafficMon());
    var byIp = {};
    state.clients.forEach(function (c) { if (c.ip) byIp[c.ip] = c; });
    var parsed = parseConntrack(raw);
    var prev = mon.conns || {};
    var nextConns = {};
    var dUp = {}, dDown = {};
    function addUp(ip, n) { if (ip && byIp[ip]) dUp[ip] = (dUp[ip] || 0) + n; }
    function addDown(ip, n) { if (ip && byIp[ip]) dDown[ip] = (dDown[ip] || 0) + n; }
    parsed.forEach(function (conn) {
      var old = prev[conn.key];
      var deltas = conn.tuples.map(function (tp, idx) {
        if (!mon.ready) return 0;
        var pb = old && old.bytes && idx < old.bytes.length ? old.bytes[idx] : null;
        if (pb == null) return tp.bytes;
        return tp.bytes >= pb ? tp.bytes - pb : tp.bytes;
      });
      conn.tuples.forEach(function (tp, idx) {
        var d = deltas[idx];
        if (!d) return;
        var counted = false;
        if (byIp[tp.src]) { addUp(tp.src, d); counted = true; }
        if (byIp[tp.dst]) { addDown(tp.dst, d); counted = true; }
        if (!counted) {
          if (idx > 0 && conn.tuples[0] && byIp[conn.tuples[0].src]) addDown(conn.tuples[0].src, d);
          else if (idx === 0 && conn.tuples[1] && byIp[conn.tuples[1].src]) addDown(conn.tuples[1].src, d);
        }
      });
      nextConns[conn.key] = { bytes: conn.tuples.map(function (tp) { return tp.bytes; }) };
    });
    var elapsed = mon.lastAt ? Math.max(0.2, (now - mon.lastAt) / 1000) : 2;
    var rates = {};
    Object.keys(byIp).forEach(function (ip) {
      var up = dUp[ip] || 0, down = dDown[ip] || 0;
      rates[ip] = mon.ready ? { up: up / elapsed, down: down / elapsed } : { up: 0, down: 0 };
      if (!mon.totals[ip]) mon.totals[ip] = { up: 0, down: 0 };
      mon.totals[ip].up += up;
      mon.totals[ip].down += down;
      if (!mon.history[ip]) mon.history[ip] = [];
      mon.history[ip].push(rates[ip]);
      if (mon.history[ip].length > 30) mon.history[ip] = mon.history[ip].slice(-30);
    });
    mon.conns = nextConns;
    mon.rates = rates;
    mon.lastAt = now;
    mon.ready = true;
    updateTrafficUI();
  }

  function trafficSparkline(hist) {
    var h = (hist || []).slice(-30);
    if (h.length < 2) return '<span class="traffic-nodata">—</span>';
    var max = 1;
    h.forEach(function (p) { max = Math.max(max, Number(p.down) || 0, Number(p.up) || 0); });
    function pts(key) {
      return h.map(function (p, i) {
        var x = 2 + (i / (h.length - 1)) * 116;
        var y = 28 - Math.min(1, (Number(p[key]) || 0) / max) * 25;
        return x.toFixed(1) + ',' + y.toFixed(1);
      }).join(' ');
    }
    return '<svg class="traffic-spark" viewBox="0 0 120 30" preserveAspectRatio="none" aria-hidden="true">' +
      '<polyline fill="none" stroke="#22d3ee" stroke-width="1.5" stroke-linejoin="round" points="' + pts('down') + '"/>' +
      '<polyline fill="none" stroke="#34d399" stroke-width="1.5" stroke-linejoin="round" points="' + pts('up') + '"/>' +
      '</svg>';
  }

  function updateTrafficUI() {
    var body = document.getElementById('trafficBody');
    if (!body) return;
    var mon = state.trafficMon || {};
    var totals = mon.totals || {};
    var rates = mon.rates || {};
    var history = mon.history || {};
    if (!state.clients.length) {
      body.innerHTML = '<tr><td colspan="5" class="traffic-empty">目前沒有連線裝置可監控</td></tr>';
    } else {
      body.innerHTML = state.clients.map(function (c) {
        var ip = c.ip || '';
        var r = rates[ip] || { up: 0, down: 0 };
        var tt = totals[ip] || { up: 0, down: 0 };
        var name = c.nickname || c.deviceName || c.mac || ip || '未知裝置';
        return '<tr><td><strong>' + esc(name) + '</strong><div class="mono traffic-ip">' + esc(ip || '—') + '</div></td>' +
          '<td><span class="traffic-rate up">' + fmtRate(r.up) + '</span></td>' +
          '<td><span class="traffic-rate down">' + fmtRate(r.down) + '</span></td>' +
          '<td><div class="traffic-total"><span><b class="up">↑</b> ' + fmtBytes(tt.up) + '</span><span><b class="down">↓</b> ' + fmtBytes(tt.down) + '</span></div></td>' +
          '<td>' + trafficSparkline(history[ip]) + '</td></tr>';
      }).join('');
    }
    var meta = document.getElementById('trafficMeta');
    if (meta) {
      var tm = mon.lastAt ? new Date(mon.lastAt).toLocaleTimeString('zh-TW', { hour12: false }) : '';
      meta.textContent = '以 conntrack 連線計數估算，約每 2 秒更新' + (tm ? ' · 上次取樣 ' + tm : ' · 等待第一次取樣…') + '；極短連線可能漏計。';
    }
  }

'''
    t = t.replace(needle, block + needle, 1)

# 4) renderClients insert traffic card
if 'traffic-card' not in t:
    needle = "    html += '<div class=\"card\"><div class=\"card-head\"><div><h3 class=\"card-title\">' + icon('users')"
    assert needle in t
    card = '''    html += '<div class="card traffic-card"><div class="card-head"><div><h3 class="card-title">' + icon('activity') + '裝置流量監控</h3><p class="card-sub">每台用戶端的即時上傳／下載速率、本次累計流量與趨勢</p></div>' +
      '<div class="card-actions"><button class="btn btn-sm" data-action="reset-traffic">重設累計</button></div></div>' +
      '<div class="card-body"><div class="table-wrap"><table class="table traffic-table"><thead><tr><th>裝置</th><th>上傳速率</th><th>下載速率</th><th>本次累計（上傳／下載）</th><th>趨勢（<span style="color:#67e8f9">下載</span>／<span style="color:#86efac">上傳</span>）</th></tr></thead><tbody id="trafficBody"><tr><td colspan="5" class="traffic-empty">等待第一次取樣…</td></tr></tbody></table></div><p class="traffic-hint" id="trafficMeta">以 conntrack 連線計數估算，約每 2 秒更新；極短連線可能漏計。</p></div></div>';
'''
    t = t.replace(needle, card + needle, 1)

# 5) renderPage update ui for clients
if 'updateTrafficUI();' not in t.split('function renderPage()')[1].split('async function navigate')[0]:
    needle = "    if (state.page === 'tools') updateTerminal();\n"
    assert needle in t
    t = t.replace(needle, "    if (state.page === 'clients') updateTrafficUI();\n" + needle, 1)

# 6) navigate start/stop traffic polling
if 'startTrafficPolling();' not in t:
    needle = "    if (page === 'dashboard') startPolling(); else stopPolling();\n  }\n\n  function refreshPage()"
    assert needle in t
    t = t.replace(needle, "    if (page === 'dashboard') startPolling(); else stopPolling();\n    if (page === 'clients') startTrafficPolling(); else stopTrafficPolling();\n  }\n\n  function refreshPage()", 1)

# 7) define traffic polling functions after stopPolling
if 'function startTrafficPolling()' not in t:
    needle = "  /* ================= Save / Actions ================= */"
    assert needle in t
    funcs = '''  function startTrafficPolling() {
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

'''
    t = t.replace(needle, funcs + needle, 1)

# 8) reset action
if "action === 'reset-traffic'" not in t:
    needle = "    if (action === 'refresh') { refreshPage(); return; }\n"
    assert needle in t
    t = t.replace(needle, needle + "    if (action === 'reset-traffic') { state.trafficMon = newTrafficMon(); updateTrafficUI(); if (state.page === 'clients') startTrafficPolling(); toast('裝置流量累計已重設', 'success'); return; }\n", 1)

p.write_text(t, encoding='utf-8', newline='\n')
print('app.js patched len', len(t), 'trafficMon', t.count('trafficMon'), 'startTraffic', t.count('startTrafficPolling'))

# ---------- styles.css ----------
p = nexus / 'styles.css'
t = p.read_text(encoding='utf-8')
if '.traffic-spark' not in t:
    t += '''
/* ===== Per-device traffic monitor ===== */
.traffic-card { margin-bottom: 16px; }
.traffic-table { min-width: 760px; }
.traffic-table td { vertical-align: middle; }
.traffic-ip { font-size: 11px; color: var(--faint); margin-top: 3px; }
.traffic-rate { font-family: var(--mono); font-size: 12.5px; font-weight: 600; white-space: nowrap; }
.traffic-rate.up { color: #86efac; }
.traffic-rate.down { color: #67e8f9; }
.traffic-total { display: flex; flex-direction: column; gap: 3px; font-family: var(--mono); font-size: 11.5px; white-space: nowrap; }
.traffic-total .up { color: #86efac; }
.traffic-total .down { color: #67e8f9; }
.traffic-spark { display: block; width: 130px; height: 30px; }
.traffic-nodata { color: var(--faint); font-size: 11px; }
.traffic-empty { text-align: center; padding: 24px; color: var(--muted); }
.traffic-hint { margin: 10px 0 0; font-size: 11.5px; color: var(--faint); }
'''
    p.write_text(t, encoding='utf-8', newline='\n')
print('styles len', len(t))
