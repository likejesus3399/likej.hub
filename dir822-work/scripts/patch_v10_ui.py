import pathlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
p=base/'nexus'/'app.js'
t=p.read_text(encoding='utf-8')
orig_len=len(t)

def rep(old,new,cnt=1):
    global t
    c=t.count(old)
    assert c==cnt, (c,cnt,old[:120])
    t=t.replace(old,new,1)

# A state
rep("    blocks: {},\n    toolLog: loadToolLog(),",
    "    blocks: {},\n    schedules: [],\n    scheduleActive: {},\n    routerTime: '',\n    routerEpoch: 0,\n    toolLog: loadToolLog(),")

# B helpers after stopBlockTicker
anchor_stop = """  function stopBlockTicker() {
    if (blockTimer) {
      clearInterval(blockTimer);
      blockTimer = null;
    }
  }
"""
helpers = r"""  function stopBlockTicker() {
    if (blockTimer) {
      clearInterval(blockTimer);
      blockTimer = null;
    }
  }

  function pad2(n) { n = Number(n) || 0; return (n < 10 ? '0' : '') + n; }
  function parseScheduleList(text) {
    var list = [], active = {}, time = '', epoch = 0;
    String(text || '').split(/\r?\n/).forEach(function (line) {
      line = String(line).trim();
      if (line.indexOf('schedule=') === 0) {
        var p = line.slice(9).split('|');
        var id = Number(p[0]);
        var mac = String(p[1] || '').toLowerCase();
        var days = String(p[2] || '');
        var st = Number(p[3]), en = Number(p[4]), on = Number(p[5]);
        if (!(id > 0) || !/^([0-9a-f]{2}:){5}[0-9a-f]{2}$/.test(mac)) return;
        if (!/^[1-7]+$/.test(days)) return;
        if (!(st >= 0 && st <= 1439) || !(en >= 0 && en <= 1439) || st === en) return;
        list.push({ id: id, mac: mac, days: days, start: st, end: en, enabled: on === 1 });
      } else if (line.indexOf('active=') === 0) {
        var ap = line.slice(7).split('|');
        var am = String(ap[1] || '').toLowerCase();
        if (am) active[am] = true;
      } else if (line.indexOf('time=') === 0) {
        time = line.slice(5);
      } else if (line.indexOf('epoch=') === 0) {
        epoch = Number(line.slice(6)) || 0;
      }
    });
    return { list: list, active: active, time: time, epoch: epoch };
  }
  function scheduleActiveFor(mac) { return !!(state.scheduleActive && state.scheduleActive[String(mac || '').toLowerCase()]); }
  function scheduleActiveKeys() { return Object.keys(state.scheduleActive || {}).sort().join(','); }
  function scheduleListKeys() {
    return (state.schedules || []).map(function (s) {
      return s.id + ':' + s.mac + ':' + s.days + ':' + s.start + ':' + s.end + ':' + (s.enabled ? 1 : 0);
    }).join(',');
  }
  async function loadSchedules() {
    var beforeA = scheduleActiveKeys(), beforeL = scheduleListKeys();
    var raw = await apiCall('schedule', 'list');
    var parsed = parseScheduleList(raw);
    state.schedules = parsed.list;
    state.scheduleActive = parsed.active;
    state.routerTime = parsed.time;
    state.routerEpoch = parsed.epoch;
    if (state.page === 'clients' && document.getElementById('clientsBody')) {
      if (scheduleActiveKeys() !== beforeA || scheduleListKeys() !== beforeL) {
        renderPage();
      } else {
        var rt = document.getElementById('routerTimeText');
        if (rt) rt.textContent = state.routerTime || '未知';
      }
    }
  }
  var WEEKDAY_NAMES = { 1: '週一', 2: '週二', 3: '週三', 4: '週四', 5: '週五', 6: '週六', 7: '週日' };
  function fmtScheduleDays(days) {
    var arr = String(days || '').split('').filter(function (d) { return /^[1-7]$/.test(d); });
    if (arr.length === 7) return '每天';
    if (arr.join('') === '12345') return '週一至週五';
    if (arr.join('') === '67') return '週六、週日';
    return arr.map(function (d) { return WEEKDAY_NAMES[d] || d; }).join('、');
  }
  function fmtMinutes(m) { m = Number(m) || 0; return pad2(Math.floor(m / 60) % 24) + ':' + pad2(m % 60); }
  function parseTimeMinutes(str) {
    var m = /^([01]\d|2[0-3]):([0-5]\d)$/.exec(String(str || '').trim());
    return m ? Number(m[1]) * 60 + Number(m[2]) : -1;
  }
  function scheduleDeviceLabel(mac) {
    var key = String(mac || '').toLowerCase();
    for (var i = 0; i < state.clients.length; i++) {
      if (String(state.clients[i].mac || '').toLowerCase() === key) return state.clients[i].nickname || state.clients[i].deviceName || key;
    }
    return key;
  }
  function scheduleCardHtml() {
    var list = (state.schedules || []).slice().sort(function (a, b) { return a.id - b.id; });
    var rows = list.map(function (s) {
      var active = scheduleActiveFor(s.mac) && s.enabled;
      return '<tr><td><div style="display:flex;flex-direction:column;gap:2px"><strong>' + esc(scheduleDeviceLabel(s.mac)) + '</strong><span class="mono" style="font-size:11px;color:var(--muted,#94a3b8)">' + esc(s.mac) + '</span></div></td>' +
        '<td>' + esc(fmtScheduleDays(s.days)) + '</td>' +
        '<td class="mono">' + esc(fmtMinutes(s.start)) + '–' + esc(fmtMinutes(s.end)) + (s.start > s.end ? ' <span class="badge amber">跨日</span>' : '') + '</td>' +
        '<td>' + (s.enabled ? '<span class="badge green">啟用</span>' : '<span class="badge gray">停用</span>') + (active ? ' <span class="badge red">封鎖中</span>' : '') + '</td>' +
        '<td style="text-align:right"><div style="display:inline-flex;gap:6px;justify-content:flex-end;flex-wrap:wrap">' +
        '<button class="btn btn-sm btn-ghost" data-action="toggle-schedule" data-id="' + s.id + '">' + (s.enabled ? '停用' : '啟用') + '</button>' +
        '<button class="btn btn-sm btn-ghost" data-action="delete-schedule" data-id="' + s.id + '">刪除</button></div></td></tr>';
    }).join('');
    return '<div class="card" id="schedulesCard"><div class="card-head"><div><h3 class="card-title">' + icon('shield') + '排程封鎖</h3>' +
      '<p class="card-sub">每週固定時段只封鎖對外網路（依 MAC）；裝置仍可連線 LAN 與路由器管理頁</p></div>' +
      '<div class="card-actions"><button class="btn btn-sm btn-ghost" data-action="sync-router-time">' + icon('refresh') + '同步路由器時間</button></div></div>' +
      '<div class="card-body"><div class="banner violet" style="margin-bottom:14px">路由器時間：<strong id="routerTimeText">' + esc(state.routerTime || '讀取中…') + '</strong>' +
      '（排程依此時鐘判斷；WAN 未連線時 NTP 可能無法同步，請按右上方「同步路由器時間」校正。）</div>' +
      (rows ? '<div class="table-wrap"><table class="table"><thead><tr><th>裝置</th><th>星期</th><th>時段</th><th>狀態</th><th style="text-align:right">操作</th></tr></thead><tbody>' + rows + '</tbody></table></div>'
        : '<div style="text-align:center;padding:22px;color:var(--muted,#94a3b8)">尚未建立排程。請在裝置列點「排程」新增每週封鎖時段。</div>') +
      '</div></div>';
  }
  function wanActualKind() {
    var t = String((state.wan && state.wan.type) || '').toLowerCase();
    if (t.indexOf('pppoe') >= 0) return 'pppoe';
    if (t.indexOf('static') >= 0) return 'static';
    return 'dhcp';
  }
  function wanKindLabel(kind) { return kind === 'pppoe' ? 'PPPoE 撥號' : kind === 'static' ? '固定 IP' : 'DHCP 自動取得'; }
  function delay(ms) { return new Promise(function (resolve) { setTimeout(resolve, ms); }); }
  function wanSnapshotOnline(snap) {
    var s = String((snap && snap.wanStatus) || '').toUpperCase();
    var i = String((snap && snap.internetStatus) || '').toUpperCase();
    if (s === 'DISCONNECTED' || s === 'CONNECTING' || s === '') return false;
    if (i.indexOf('NOTCONNECTED') >= 0) return false;
    return s === 'CONNECTED' || i === 'OK' || i === 'CONNECTED';
  }
  async function getWanSnapshot() {
    var res = await Promise.all([hnap('GetWanSettings'), hnap('GetCurrentInternetStatus'), hnap('GetWanStatus')]);
    var wan = res[0], is = res[1], ws = res[2];
    var ir = findResultNode(is), wr = findResultNode(ws);
    return {
      type: txt(wan, 'Type') || (state.wan && state.wan.type) || 'DHCP',
      ip: txt(wan, 'IPAddress') || '',
      wanStatus: txt(ws, 'Status') || (wr ? String(wr.textContent || '').trim() : ''),
      internetStatus: (ir ? String(ir.textContent || '').trim() : '') || txt(is, 'Status') || ''
    };
  }
  function routerUtcStamp(d) {
    d = d || new Date();
    return d.getUTCFullYear() + '.' + pad2(d.getUTCMonth() + 1) + '.' + pad2(d.getUTCDate()) + '-' + pad2(d.getUTCHours()) + ':' + pad2(d.getUTCMinutes()) + ':' + pad2(d.getUTCSeconds());
  }
"""
rep(anchor_stop, helpers)

# C loadClients
rep("""    var results = await Promise.allSettled([
      hnap('GetClientInfo'),
      hnap('GetMACFilters2'),
      apiCall('block', 'list')
    ]);""",
"""    var results = await Promise.allSettled([
      hnap('GetClientInfo'),
      hnap('GetMACFilters2'),
      apiCall('block', 'list'),
      apiCall('schedule', 'list')
    ]);""")
rep("    if (results[2].status === 'fulfilled') state.blocks = parseBlockList(results[2].value);\n  }",
"""    if (results[2].status === 'fulfilled') state.blocks = parseBlockList(results[2].value);
    if (results[3] && results[3].status === 'fulfilled') {
      var sp = parseScheduleList(results[3].value);
      state.schedules = sp.list;
      state.scheduleActive = sp.active;
      state.routerTime = sp.time;
      state.routerEpoch = sp.epoch;
    }
  }""")

# D polling
rep("    loadTraffic().catch(function () {});\n    loadBlocks().catch(function () {});",
    "    loadTraffic().catch(function () {});\n    loadBlocks().catch(function () {});\n    loadSchedules().catch(function () {});")
rep("      Promise.allSettled([loadTraffic(), loadBlocks()]);",
    "      Promise.allSettled([loadTraffic(), loadBlocks(), loadSchedules()]);")

# E renderClientRow badges and buttons
rep(r"""    if (netBlocked) badges += ' \u00b7 <span class="badge red">\u4e0a\u7db2\u5c01\u9396\u4e2d</span>';""",
    r"""    if (netBlocked) badges += ' \u00b7 <span class="badge red">\u4e0a\u7db2\u5c01\u9396\u4e2d</span>';
    if (scheduleActiveFor(macKey)) badges += ' · <span class="badge violet">排程封鎖中</span>';""")
rep("    return '<tr><td><div style=\"display:flex;align-items:center;gap:10px\"><div class=\"wifi-band-icon\">' + icon(clientIcon(c))",
    "    var scheduleBtn = '<button class=\"btn btn-sm btn-ghost\" data-action=\"schedule-client\" data-index=\"' + cidx + '\">' + icon('clock') + '排程</button>';\n    return '<tr><td><div style=\"display:flex;align-items:center;gap:10px\"><div class=\"wifi-band-icon\">' + icon(clientIcon(c))")
rep("      '<td style=\"text-align:right\"><div style=\"display:inline-flex;align-items:center;gap:6px;flex-wrap:wrap;justify-content:flex-end\">' + blockAction +",
    "      '<td style=\"text-align:right\"><div style=\"display:inline-flex;align-items:center;gap:6px;flex-wrap:wrap;justify-content:flex-end\">' + blockAction + scheduleBtn +")

# F renderClients tail (unique occurrence after clientsBody)
old_f = "      '</tbody></table></div></div></div></div>';\n    return html;"
new_f = "      '</tbody></table></div></div></div>';\n    html += scheduleCardHtml();\n    html += '</div>';\n    return html;"
_idx = t.index('id="clientsBody"')
_pos = t.index(old_f, _idx)
t = t[:_pos] + new_f + t[_pos+len(old_f):]

# G renderInternet
rep("    var online = wanIsOnline();\n    var html = '<div class=\"page\">';",
    "    var online = wanIsOnline();\n    var actualKind = wanActualKind();\n    var html = '<div class=\"page\">';")
rep("    html += (online ? '' : '<div class=\"banner warn\">目前 WAN 狀態：未連線（' + esc(state.internetStatus || state.wanStatus || 'DISCONNECTED') + '）。若 DIR-822 接在主路由器後方，請改用 LAN 管理位址，或將 WAN 接上上游網路。') + '</div>';",
    "    html += (online ? '' : '<div class=\"banner warn\">目前 WAN 狀態：未連線（' + esc(state.internetStatus || state.wanStatus || 'DISCONNECTED') + '）。若 DIR-822 接在主路由器後方，請改用 LAN 管理位址，或將 WAN 接上上游網路。') + '</div>';\n    if (actualKind === 'static') html += '<div class=\"banner warn\">目前 WAN 使用固定 IP（Static），由上游固定指派，無法透過重新連線更換外網 IP；此功能僅支援 DHCP 與 PPPoE。</div>';")
rep("""      (type === 'dhcp' ? '<button class="btn btn-ghost" data-action="renew-wan">' + icon('refresh') + '重新取得 DHCP</button>' : '') + '</div></div></div>';""",
"""    html += '<p class="traffic-hint" style="margin-top:16px">「強制更換外網 IP」會依路由器目前已套用的 WAN 類型（' + esc(wanKindLabel(actualKind)) + '）重新連線；' + (actualKind === 'static' ? '固定 IP 無法更換。' : '僅 PPPoE／DHCP 可用，WAN 會短暫中斷。') + '</p>';
    html += '<div class="card-actions" style="margin-top:12px"><button class="btn btn-primary" data-action="save-internet">' + icon('save') + '儲存 WAN 設定</button>' +
      (actualKind === 'static'
        ? '<button class="btn btn-ghost" disabled title="固定 IP 無法透過重新連線更換">' + icon('lock') + '固定 IP 不支援更換外網 IP</button>'
        : '<button class="btn btn-ghost" data-action="change-wan-ip">' + icon('refresh') + '強制更換外網 IP</button>') + '</div></div></div>';""")
rep("        ['連線類型', esc(w.type || 'DHCP')],",
    "        ['實際 WAN 類型', esc(w.type || 'DHCP') + '（' + esc(wanKindLabel(actualKind)) + '）'],")
rep("      '<p>WAN 設定儲存後可能會短暫重新連線，但不會影響 LAN 管理介面。若切換為固定 IP 或 PPPoE，請確認上游線路與帳密正確。</p></div></div></div>';",
    "      '<p>WAN 設定儲存後可能會短暫重新連線，但不會影響 LAN 管理介面。若切換為固定 IP 或 PPPoE，請確認上游線路與帳密正確。</p>' +\n      '<p>「強制更換外網 IP」：PPPoE 會中斷後重新撥號；DHCP 會重新啟動 WAN 取得租約；固定 IP 不支援。ISP 可能仍分配相同 IP，WAN 重新連線時會短暫中斷但通常不影響 LAN 管理。</p></div></div></div>';")

# H add action/modal functions after saveInternet
anchor_savewan = """    } finally { busy(btn, false); }
  }

  async function saveLan(btn, skipConfirm) {"""
new_funcs = r"""    } finally { busy(btn, false); }
  }

  function openChangeWanIpModal() {
    var kind = wanActualKind();
    if (kind === 'static') {
      toast('固定 IP 由上游固定指派，無法透過重新連線更換外網 IP', 'warn');
      return;
    }
    var w = state.wan || {};
    var ip = w.ipaddr && w.ipaddr !== '0.0.0.0' ? w.ipaddr : '尚未取得';
    var onlineTxt = wanIsOnline() ? '已連線' : '未連線';
    var how = kind === 'pppoe'
      ? '路由器會先中斷 PPPoE 撥號，再重新撥號取得新的連線與 IP。'
      : '路由器會重新啟動 WAN 連線，重新取得 DHCP 租約與 IP。';
    openModal('強制更換外網 IP', '重新連線 WAN（' + wanKindLabel(kind) + '）以嘗試取得新的外網 IP',
      '<div class="modal-body">' +
      '<div class="banner warn"><strong>WAN 會短暫中斷，LAN 管理頁面通常仍可連線。</strong><br>' + esc(how) + '<br>ISP 可能仍分配相同 IP；若 IP 未變更，可稍候再試或聯絡 ISP。</div>' +
      '<div class="info-list" style="margin-top:14px">' +
      '<div class="info-row"><span>實際 WAN 類型</span><span><strong>' + esc(wanKindLabel(kind)) + '</strong></span></div>' +
      '<div class="info-row"><span>目前 WAN 狀態</span><span>' + esc((state.wanStatus || '未知') + ' / ' + (state.internetStatus || '未知') + '（' + onlineTxt + '）') + '</span></div>' +
      '<div class="info-row"><span>目前 WAN IP</span><span class="mono">' + esc(ip) + '</span></div>' +
      '</div>' +
      '<p class="traffic-hint" style="margin-top:12px">此動作使用路由器目前已套用的 WAN 類型，不是上方尚未儲存的編輯分頁；不會修改 WAN 設定。</p>' +
      '</div>' +
      '<div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">取消</button>' +
      '<button type="button" class="btn btn-primary" data-action="confirm-change-wan-ip">' + icon('refresh') + '確認重新連線</button></div>');
  }

  async function doChangeWanIp(btn) {
    var kind = wanActualKind();
    if (kind === 'static') { toast('固定 IP 無法透過重新連線更換外網 IP', 'error'); return; }
    var beforeIp = state.wan && state.wan.ipaddr && state.wan.ipaddr !== '0.0.0.0' ? state.wan.ipaddr : '';
    var beforeOnline = wanIsOnline();
    if (btn) busy(btn, true, '重新連線中…');
    openModal('正在更換外網 IP', 'WAN（' + wanKindLabel(kind) + '）重新連線中，請稍候…',
      '<div class="modal-body"><div class="banner violet" id="wanChangeStatus">正在送出 WAN 重新連線指令…</div>' +
      '<p class="traffic-hint" style="margin-top:12px">重新連線期間 WAN 可能短暫中斷，LAN 管理頁面通常仍可連線；完成後會顯示取得的 IP。</p></div>' +
      '<div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">關閉視窗（背景繼續）</button></div>');
    function setStatus(text) {
      var el = document.getElementById('wanChangeStatus');
      if (el) el.textContent = text;
    }
    var finalSnap = null, sawDown = !beforeOnline, errorMsg = '', connectSent = false, onlineCount = 0;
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
      }
      var started = Date.now(), maxMs = 35000;
      while (connectSent && Date.now() - started < maxMs) {
        var waited = Math.round((Date.now() - started) / 1000);
        setStatus('等待 WAN 重新連線… 已等待 ' + waited + ' 秒');
        try {
          var snap = await getWanSnapshot();
          if (!wanSnapshotOnline(snap)) {
            sawDown = true;
            onlineCount = 0;
            setStatus('等待 WAN 重新連線… 已等待 ' + waited + ' 秒（目前：' + (snap.wanStatus || '未知') + '）');
          } else {
            onlineCount++;
            var changed = !beforeIp || (snap.ip && snap.ip !== '0.0.0.0' && snap.ip !== beforeIp);
            if (!beforeOnline || (sawDown && onlineCount >= 2) || changed) {
              finalSnap = snap;
              break;
            }
            setStatus('等待 WAN 重新連線… 已等待 ' + waited + ' 秒（仍為原本連線，等待重新連線）');
          }
        } catch (e) {
          sawDown = true;
          onlineCount = 0;
          setStatus('等待管理介面回復… 已等待 ' + waited + ' 秒');
        }
        await delay(1500);
      }
    } catch (e) {
      errorMsg = e && e.message ? e.message : String(e);
    }
    try { await loadInternet(); } catch (e2) {}
    if (state.page === 'internet') renderPage();
    var newIp = '';
    if (finalSnap && finalSnap.ip && finalSnap.ip !== '0.0.0.0') newIp = finalSnap.ip;
    if (!newIp && finalSnap && state.wan && state.wan.ipaddr && state.wan.ipaddr !== '0.0.0.0') newIp = state.wan.ipaddr;
    var title = 'WAN 重新連線結果', tone = 'warn', logTone = 'warn', msg = '';
    if (errorMsg) {
      msg = '送出 WAN 重新連線指令失敗：' + errorMsg;
      tone = 'error'; logTone = 'error';
    } else if (finalSnap) {
      if (newIp && newIp !== beforeIp) {
        msg = 'WAN 已重新連線，外網 IP 已變更：' + (beforeIp || '未取得') + ' → ' + newIp + '。';
        tone = 'ok'; logTone = 'ok';
      } else if (newIp) {
        msg = 'WAN 已重新連線，但 ISP 目前仍分配相同 IP：' + newIp + '。ISP 可能保留原 IP，或需稍候再試。';
      } else {
        msg = 'WAN 已重新連線，但目前尚未取得 IPv4 位址。';
      }
    } else {
      msg = '已送出重新連線指令，但 35 秒內 WAN 尚未完成連線（狀態：' + (state.wanStatus || '未知') + ' / ' + (state.internetStatus || '未知') + '）。請檢查上游網路線與 WAN 設定。';
    }
    addEvent(msg, logTone);
    toast(msg, tone);
    if (modalRoot && modalRoot.classList.contains('open')) {
      modalRoot.innerHTML = '<div class="modal"><div class="modal-head"><div><h3>' + esc(title) + '</h3><p>WAN（' + esc(wanKindLabel(kind)) + '）</p></div><button class="btn btn-sm btn-icon btn-ghost" data-action="close-modal">' + icon('x') + '</button></div>' +
        '<div class="modal-body"><div class="banner' + (tone === 'ok' ? '' : ' warn') + '">' + esc(msg) + '</div>' +
        '<p class="traffic-hint" style="margin-top:12px">目前 WAN IP：' + esc(newIp || '尚未取得') + '</p></div>' +
        '<div class="modal-foot"><button class="btn btn-primary" data-action="close-modal">完成</button></div></div>';
      modalRoot.classList.add('open');
    }
  }

  function openScheduleClient(index) {
    var c = state.clients[index];
    if (!c || !c.mac) { toast('找不到裝置', 'error'); return; }
    var name = c.nickname || c.deviceName || c.mac;
    var existing = (state.schedules || []).filter(function (s) { return s.mac === String(c.mac || '').toLowerCase(); });
    var dayOpts = ['1', '2', '3', '4', '5', '6', '7'].map(function (d) {
      return '<label class="check-label"><input type="checkbox" name="days" value="' + d + '" checked>' + WEEKDAY_NAMES[d] + '</label>';
    }).join('');
    var existingHtml = existing.length ? '<div class="banner violet" style="margin-top:12px">此裝置目前有 ' + existing.length + ' 筆排程；可在「排程封鎖」清單停用或刪除。</div>' : '';
    openModal('排程封鎖上網', name + ' · ' + c.mac + (c.ip ? ' · ' + c.ip : ''), '<form data-form="add-schedule" data-index="' + index + '" novalidate><div class="modal-body">' +
      '<div class="banner warn"><strong>只封鎖對外網路。</strong><br>排程時段內此裝置仍可連線 LAN 與路由器管理頁；路由器以 MAC 位址阻擋轉送流量。變更或偽造 MAC 可繞過；排程依路由器時間判斷。</div>' +
      '<div class="form-grid" style="margin-top:14px">' +
      '<div class="field span-2"><label>星期（可複選，跨夜以開始日為準）</label><div class="day-grid">' + dayOpts + '</div></div>' +
      '<div class="field"><label>開始時間</label><input type="time" name="start" value="22:00" required></div>' +
      '<div class="field"><label>結束時間</label><input type="time" name="end" value="07:00" required></div>' +
      '<div class="field span-2"><label class="check-label"><input type="checkbox" name="enabled" value="1" checked>建立後立即啟用</label></div>' +
      '</div>' +
      '<p class="traffic-hint" style="margin-top:10px">同一天內開始早於結束；結束早於開始時視為跨夜到隔日。開始與結束不可相同。</p>' + existingHtml +
      '</div><div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">取消</button><button type="submit" class="btn btn-primary">' + icon('plus') + '新增排程</button></div></form>');
  }

  async function toggleSchedule(id) {
    var cur = null;
    (state.schedules || []).forEach(function (s) { if (s.id === id) cur = s; });
    if (!cur) { toast('找不到排程', 'error'); return; }
    try {
      var res = await apiCall('schedule', 'toggle:' + id);
      if (String(res).indexOf('ok=1') < 0) { toast('切換排程失敗：' + String(res), 'error'); return; }
      var nextEnabled = !cur.enabled;
      await loadSchedules();
      addEvent((nextEnabled ? '已啟用' : '已停用') + '排程封鎖：' + scheduleDeviceLabel(cur.mac), 'info');
      toast(nextEnabled ? '排程已啟用' : '排程已停用', 'ok');
    } catch (e) {
      toast('切換排程失敗：' + (e.message || e), 'error');
    }
  }

  function openDeleteSchedule(id) {
    var s = null;
    (state.schedules || []).forEach(function (x) { if (x.id === id) s = x; });
    if (!s) { toast('找不到排程', 'error'); return; }
    openModal('刪除排程封鎖', scheduleDeviceLabel(s.mac) + ' · ' + fmtScheduleDays(s.days) + ' ' + fmtMinutes(s.start) + '–' + fmtMinutes(s.end),
      '<div class="modal-body"><div class="banner warn">確定要刪除此排程嗎？刪除後此時段將不再封鎖此裝置對外網路。</div></div>' +
      '<div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">取消</button>' +
      '<button type="button" class="btn btn-danger" data-action="confirm-delete-schedule" data-id="' + s.id + '">' + icon('trash') + '刪除</button></div>');
  }

  async function doDeleteSchedule(id, btn) {
    if (btn) busy(btn, true, '刪除中…');
    try {
      var res = await apiCall('schedule', 'remove:' + id);
      if (String(res).indexOf('ok=1') < 0) {
        toast('刪除排程失敗：' + String(res), 'error');
        if (btn) busy(btn, false);
        return;
      }
      closeModal();
      await loadSchedules();
      addEvent('已刪除排程封鎖', 'info');
      toast('排程已刪除', 'ok');
    } catch (e) {
      toast('刪除排程失敗：' + (e.message || e), 'error');
      if (btn) busy(btn, false);
    }
  }

  function openSyncTimeModal() {
    var now = new Date();
    var browserText = now.getFullYear() + '/' + pad2(now.getMonth() + 1) + '/' + pad2(now.getDate()) + ' ' + pad2(now.getHours()) + ':' + pad2(now.getMinutes()) + ':' + pad2(now.getSeconds());
    openModal('同步路由器時間', '以瀏覽器目前時間設定路由器時鐘（UTC），排程封鎖會依此時間判斷',
      '<div class="modal-body"><div class="banner warn"><strong>目前路由器時間：' + esc(state.routerTime || '未知') + '</strong><br>瀏覽器時間：' + esc(browserText) +
      '<br>校時會立即改變路由器系統時鐘，可能影響既有的每週排程判斷；請確認瀏覽器時間正確。WAN 連線後仍可由 NTP 自動校正。</div></div>' +
      '<div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">取消</button>' +
      '<button type="button" class="btn btn-primary" data-action="confirm-sync-time">' + icon('refresh') + '確認同步</button></div>');
  }

  async function doSyncRouterTime(btn) {
    var stamp = routerUtcStamp(new Date());
    if (btn) busy(btn, true, '同步中…');
    try {
      var res = await apiCall('sync_time', stamp);
      if (String(res).indexOf('ok=1') < 0) {
        toast('同步路由器時間失敗：' + String(res), 'error');
        if (btn) busy(btn, false);
        return;
      }
      closeModal();
      await loadSchedules();
      var rt = document.getElementById('routerTimeText');
      if (rt) rt.textContent = state.routerTime || '未知';
      addEvent('已將路由器時間同步為瀏覽器時間', 'ok');
      toast('路由器時間已同步', 'ok');
    } catch (e) {
      toast('同步路由器時間失敗：' + (e.message || e), 'error');
      if (btn) busy(btn, false);
    }
  }

  async function saveLan(btn, skipConfirm) {"""
rep(anchor_savewan, new_funcs)

# I click handlers
old_renew = """    if (action === 'renew-wan') {
      toast('正在重新取得 DHCP 租約…');
      try { await hnapSet('SetWanSettings', '<Type>DHCP</Type><MacAddress>' + xmlEsc(state.wan.mac || '') + '</MacAddress><MTU>' + xmlEsc(state.wan.mtu || '1500') + '</MTU><HostName>' + xmlEsc(state.wan.hostname || '') + '</HostName>'); toast('已送出 DHCP 設定', 'ok'); await loadInternet(); renderPage(); } catch (e) { toast('執行失敗：' + (e.message || e), 'error'); }
      return;
    }"""
new_renew = """    if (action === 'change-wan-ip' || action === 'renew-wan') {
      openChangeWanIpModal();
      return;
    }
    if (action === 'confirm-change-wan-ip') {
      await doChangeWanIp(el);
      return;
    }"""
rep(old_renew,new_renew)

anchor_unblock = """    if (action === 'unblock-client') {
      await doUnblockClient(el, Number(el.getAttribute('data-index')));
      return;
    }"""
new_sched_clicks = anchor_unblock + """
    if (action === 'schedule-client') {
      openScheduleClient(Number(el.getAttribute('data-index')));
      return;
    }
    if (action === 'toggle-schedule') {
      await toggleSchedule(Number(el.getAttribute('data-id')));
      return;
    }
    if (action === 'delete-schedule') {
      openDeleteSchedule(Number(el.getAttribute('data-id')));
      return;
    }
    if (action === 'confirm-delete-schedule') {
      await doDeleteSchedule(Number(el.getAttribute('data-id')), el);
      return;
    }
    if (action === 'sync-router-time') {
      openSyncTimeModal();
      return;
    }
    if (action === 'confirm-sync-time') {
      await doSyncRouterTime(el);
      return;
    }"""
rep(anchor_unblock,new_sched_clicks)

# J submit handler add-schedule
anchor_edit = """    if (kind === 'edit-client') {"""
add_sched_submit = """    if (kind === 'add-schedule') {
      var sci = Number(form.getAttribute('data-index'));
      var sc = state.clients[sci];
      if (!sc || !sc.mac) { toast('找不到裝置', 'error'); return; }
      var picked = fd.getAll ? fd.getAll('days') : [];
      var days = '';
      ['1', '2', '3', '4', '5', '6', '7'].forEach(function (d) { if (picked.indexOf(d) >= 0) days += d; });
      if (!days) { toast('請至少選擇一天', 'error'); return; }
      var stMin = parseTimeMinutes(fd.get('start'));
      var enMin = parseTimeMinutes(fd.get('end'));
      if (stMin < 0 || enMin < 0) { toast('請輸入有效的開始與結束時間（HH:MM）', 'error'); return; }
      if (stMin === enMin) { toast('開始與結束時間不可相同', 'error'); return; }
      var enabled = fd.get('enabled') ? '1' : '0';
      var subBtn = ev.submitter || form.querySelector('button[type="submit"]');
      if (subBtn) busy(subBtn, true, '新增中…');
      try {
        var sres = await apiCall('schedule', 'add:' + sc.mac.toLowerCase() + ':' + days + ':' + stMin + ':' + enMin + ':' + enabled);
        if (String(sres).indexOf('ok=1') < 0) {
          var smsg = String(sres);
          if (smsg.indexOf('invalid_mac') >= 0) smsg = 'MAC 位址格式不正確';
          else if (smsg.indexOf('invalid_days') >= 0) smsg = '星期設定不正確';
          else if (smsg.indexOf('invalid_time') >= 0) smsg = '時間設定不正確';
          else if (smsg.indexOf('busy') >= 0) smsg = '路由器忙碌中，請稍後再試';
          toast('新增排程失敗：' + smsg, 'error');
          if (subBtn) busy(subBtn, false);
          return;
        }
        closeModal();
        await loadSchedules();
        addEvent('已新增排程封鎖：' + (sc.nickname || sc.deviceName || sc.mac) + ' ' + fmtScheduleDays(days) + ' ' + fmtMinutes(stMin) + '–' + fmtMinutes(enMin), 'warn');
        toast('已新增排程封鎖', 'ok');
      } catch (e) {
        toast('新增排程失敗：' + (e.message || e), 'error');
        if (subBtn) busy(subBtn, false);
      }
      return;
    }
    if (kind === 'edit-client') {"""
rep(anchor_edit, add_sched_submit)

p.write_text(t, encoding='utf-8', newline='\n')
print('app.js', orig_len, '->', len(t), 'lines', t.count('\n')+1)

# CSS patch
pc=base/'nexus'/'styles.css'
c=pc.read_text(encoding='utf-8')
old="input[type=text], input[type=password], input[type=number], input[type=search], select, textarea {"
new="input[type=text], input[type=password], input[type=number], input[type=search], input[type=time], select, textarea {"
assert c.count(old)==1
c=c.replace(old,new,1)
old2=".check-label { display: inline-flex; align-items: center; gap: 8px; font-size: 12px; color: var(--muted); cursor: pointer; }"
new2=old2+"\n.day-grid { display: flex; flex-wrap: wrap; gap: 8px; }\n.day-grid .check-label { padding: 7px 10px; border: 1px solid var(--line); border-radius: 9px; background: rgba(7, 13, 26, 0.45); }"
assert c.count(old2)==1
c=c.replace(old2,new2,1)
pc.write_text(c, encoding='utf-8', newline='\n')
print('styles.css', len(c))
