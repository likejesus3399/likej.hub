(function () {
  'use strict';

  /* ================= Icons ================= */
  var ICON_PATHS = {
    grid: '<rect x="3" y="3" width="7" height="7" rx="1.5"/><rect x="14" y="3" width="7" height="7" rx="1.5"/><rect x="3" y="14" width="7" height="7" rx="1.5"/><rect x="14" y="14" width="7" height="7" rx="1.5"/>',
    users: '<path d="M16 21v-2a4 4 0 0 0-4-4H6a4 4 0 0 0-4 4v2"/><circle cx="9" cy="7" r="4"/><path d="M22 21v-2a4 4 0 0 0-3-3.87"/><path d="M16 3.13a4 4 0 0 1 0 7.75"/>',
    globe: '<circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3a15 15 0 0 1 0 18M12 3a15 15 0 0 0 0 18"/>',
    wifi: '<path d="M2 8.82a15 15 0 0 1 20 0"/><path d="M5 12.55a10 10 0 0 1 14 0"/><path d="M8.5 16.43a5 5 0 0 1 7 0"/><circle cx="12" cy="20" r="1" fill="currentColor" stroke="none"/>',
    network: '<rect x="9" y="2" width="6" height="6" rx="1.5"/><rect x="2" y="16" width="6" height="6" rx="1.5"/><rect x="16" y="16" width="6" height="6" rx="1.5"/><path d="M12 8v4M5 16v-2a2 2 0 0 1 2-2h10a2 2 0 0 1 2 2v2"/>',
    arrow: '<path d="M5 12h14M13 6l6 6-6 6"/>',
    shield: '<path d="M12 22s8-4 8-10V5l-8-3-8 3v7c0 6 8 10 8 10Z"/><path d="m9 12 2 2 4-4"/>',
    sliders: '<path d="M4 21v-7M4 10V3M12 21v-9M12 8V3M20 21v-5M20 12V3M2 14h4M10 8h4M18 16h4"/>',
    lock: '<rect x="4" y="10" width="16" height="11" rx="2"/><path d="M8 10V7a4 4 0 0 1 8 0v3"/>',
    terminal: '<path d="m4 17 6-6-6-6M12 19h8"/>',
    cpu: '<rect x="7" y="7" width="10" height="10" rx="1.5"/><rect x="4" y="4" width="16" height="16" rx="3"/><path d="M9 1v3M15 1v3M9 20v3M15 20v3M20 9h3M20 15h3M1 9h3M1 15h3"/>',
    activity: '<path d="M22 12h-4l-3 9L9 3l-3 9H2"/>',
    clock: '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
    download: '<path d="M12 3v12M7 10l5 5 5-5M4 21h16"/>',
    upload: '<path d="M12 21V9M7 14l5-5 5 5M4 3h16"/>',
    reboot: '<path d="M21 12a9 9 0 1 1-2.64-6.36"/><path d="M21 3v6h-6"/>',
    power: '<path d="M12 2v10"/><path d="M18.36 6.64a9 9 0 1 1-12.73 0"/>',
    refresh: '<path d="M21 12a9 9 0 0 1-15.5 6.2L3 16M3 12a9 9 0 0 1 15.5-6.2L21 8"/><path d="M3 21v-5h5M21 3v5h-5"/>',
    plus: '<path d="M12 5v14M5 12h14"/>',
    trash: '<path d="M3 6h18M8 6V4h8v2M19 6l-1 14H6L5 6M10 11v5M14 11v5"/>',
    check: '<path d="m5 12 4 4L19 6"/>',
    x: '<path d="M18 6 6 18M6 6l12 12"/>',
    search: '<circle cx="11" cy="11" r="7"/><path d="m20 20-3.5-3.5"/>',
    eye: '<path d="M2 12s3.5-6 10-6 10 6 10 6-3.5 6-10 6S2 12 2 12Z"/><circle cx="12" cy="12" r="2.5"/>',
    monitor: '<rect x="3" y="4" width="18" height="12" rx="2"/><path d="M8 20h8M12 16v4"/>',
    phone: '<rect x="7" y="2" width="10" height="20" rx="2"/><path d="M11 18h2"/>',
    tv: '<rect x="3" y="4" width="18" height="13" rx="2"/><path d="M8 21h8M12 17v4M8 4l4 4 4-4"/>',
    laptop: '<rect x="4" y="4" width="16" height="11" rx="2"/><path d="M2 20h20l-2-5H4l-2 5Z"/>',
    database: '<ellipse cx="12" cy="5" rx="8" ry="3"/><path d="M4 5v6c0 1.66 3.58 3 8 3s8-1.34 8-3V5M4 11v6c0 1.66 3.58 3 8 3s8-1.34 8-3v-6"/>',
    bell: '<path d="M18 8a6 6 0 0 0-12 0c0 7-3 7-3 9h18c0-2-3-2-3-9M10 21h4"/>',
    save: '<path d="M19 21H5a2 2 0 0 1-2-2V5a2 2 0 0 1 2-2h11l5 5v11a2 2 0 0 1-2 2Z"/><path d="M17 21v-8H7v8M7 3v5h8"/>',
    key: '<circle cx="7.5" cy="15.5" r="4.5"/><path d="m10.7 12.3 8.8-8.8M15 8l3 3M19 4l2 2"/>',
    info: '<circle cx="12" cy="12" r="9"/><path d="M12 11v5M12 8h.01"/>',
    zap: '<path d="M13 2 3 14h7l-1 8 10-12h-7l1-8Z"/>',
    cloud: '<path d="M18 18H6a4 4 0 0 1-.6-7.95A6 6 0 0 1 17 8a4 4 0 0 1 1 10Z"/>',
    router: '<rect x="3" y="13" width="18" height="7" rx="2"/><path d="M7 16h.01M11 16h.01M17 16h.01M12 13V9M8 5l4 4 4-4"/>',
    qr: '<rect x="3" y="3" width="7" height="7" rx="1"/><rect x="14" y="3" width="7" height="7" rx="1"/><rect x="3" y="14" width="7" height="7" rx="1"/><path d="M14 14h3v3h-3zM19 14h2M14 19h2M19 19h2v2h-2z"/>'
  };

  function icon(name, cls) {
    var p = ICON_PATHS[name] || ICON_PATHS.info;
    return '<svg class="' + (cls || '') + '" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' + p + '</svg>';
  }

  function esc(v) {
    return String(v == null ? '' : v).replace(/[&<>"']/g, function (c) {
      return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c];
    });
  }

  /* ================= Auth & Transport ================= */
  function readCookie(name) {
    var m = document.cookie.match(new RegExp('(?:^|; )' + name + '=([^;]*)'));
    return m ? decodeURIComponent(m[1]) : '';
  }
  function getUid() {
    return sessionStorage.getItem('Cookie') || readCookie('uid') || '';
  }
  function getPriv() {
    return sessionStorage.getItem('PrivateKey') || '';
  }
  function sessionExpired() {
    sessionStorage.removeItem('Cookie');
    sessionStorage.removeItem('PrivateKey');
    sessionStorage.removeItem('Username');
    document.cookie = 'uid=; path=/; max-age=0';
    location.replace('login.htm');
  }
  if (!getUid() || !getPriv()) {
    sessionExpired();
    return;
  }

  function tsNow() {
    return Math.floor(Date.now() / 1000) % 2000000000;
  }

  function hmacAuth(priv, msg) {
    try {
      return hex_hmac_md5(priv, msg).toUpperCase();
    } catch (e) {
      return '';
    }
  }

  function xmlEsc(v) {
    return String(v == null ? '' : v).replace(/[&<>"']/g, function (c) {
      return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&apos;' }[c];
    });
  }

  function tagByName(node, name) {
    if (!node) return null;
    try {
      var list = node.getElementsByTagNameNS ? node.getElementsByTagNameNS('*', name) : null;
      if (list && list.length) return list[0];
    } catch (e) {}
    try {
      var l2 = node.getElementsByTagName(name);
      return l2 && l2.length ? l2[0] : null;
    } catch (e2) {
      return null;
    }
  }

  function allByName(node, name) {
    if (!node) return [];
    var out = [], i;
    try {
      var list = node.getElementsByTagNameNS ? node.getElementsByTagNameNS('*', name) : null;
      if (list && list.length) {
        for (i = 0; i < list.length; i++) out.push(list[i]);
        return out;
      }
    } catch (e) {}
    try {
      var l2 = node.getElementsByTagName(name);
      for (i = 0; i < l2.length; i++) out.push(l2[i]);
    } catch (e2) {}
    return out;
  }

  function txt(node, tag) {
    var n = tagByName(node, tag);
    return n ? String(n.textContent || '').trim() : '';
  }

  function findResultNode(resp) {
    if (!resp) return null;
    var direct = null;
    try {
      var kids = resp.children || resp.childNodes || [];
      for (var i = 0; i < kids.length; i++) {
        var k = kids[i];
        if (k.nodeType === 1 && /Result$/.test(k.localName || k.nodeName)) return k;
      }
    } catch (e) {}
    try {
      var list = resp.getElementsByTagName ? resp.getElementsByTagName('*') : [];
      for (var j = 0; j < list.length; j++) {
        var n = list[j];
        var ln = n.localName || n.nodeName || '';
        if (/Result$/.test(ln)) { direct = n; break; }
      }
    } catch (e2) {}
    return direct;
  }

  async function hnap(action, inner) {
    var priv = getPriv() || 'withoutloginkey';
    var uid = getUid();
    var ts = tsNow();
    var sa = '"http://purenetworks.com/HNAP1/' + action + '"';
    var auth = hmacAuth(priv, ts + sa) + ' ' + ts;
    var body = '<?xml version="1.0" encoding="utf-8"?>' +
      '<soap:Envelope xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/">' +
      '<soap:Body><' + action + ' xmlns="http://purenetworks.com/HNAP1/">' + (inner || '') + '</' + action + '></soap:Body></soap:Envelope>';
    var r = await fetch('/HNAP1/', {
      method: 'POST',
      credentials: 'same-origin',
      cache: 'no-store',
      headers: {
        'Content-Type': 'text/xml; charset=utf-8',
        'SOAPAction': sa,
        'HNAP_AUTH': auth
      },
      body: body
    });
    if (r.status === 401 || r.status === 403) {
      sessionExpired();
      throw new Error('unauthorized');
    }
    var text = await r.text();
    if (/Not Authorized|NOT AUTHORIZED|UNAUTHORIZED/i.test(text) && r.status !== 200) {
      sessionExpired();
      throw new Error('unauthorized');
    }
    if (!r.ok) throw new Error('HTTP ' + r.status + ' (' + action + ')');
    var doc = new DOMParser().parseFromString(text, 'application/xml');
    if (doc.getElementsByTagName('parsererror').length) throw new Error('XML parse error (' + action + ')');
    var resp = tagByName(doc, action + 'Response') || doc.documentElement;
    return resp;
  }

  async function hnapSet(action, inner) {
    var resp = await hnap(action, inner);
    var rn = findResultNode(resp);
    var result = rn ? String(rn.textContent || '').trim() : '';
    if (!result) return 'OK';
    var u = result.toUpperCase();
    if (u === 'OK' || u === 'REBOOT' || u === 'SUCCESS' || u === 'REBOOTING') return result;
    throw new Error(action + ': ' + result);
  }

  async function apiCall(action, target) {
    var uid = getUid();
    var priv = getPriv();
    var ts = tsNow();
    var auth = hmacAuth(priv, ts + uid) + ' ' + ts;
    var url = 'api.php?action=' + encodeURIComponent(action);
    if (target != null && target !== '') url += '&target=' + encodeURIComponent(target);
    var r = await fetch(url, {
      method: 'GET',
      credentials: 'same-origin',
      cache: 'no-store',
      headers: { 'HNAP_AUTH': auth }
    });
    if (r.status === 401 || r.status === 403) {
      sessionExpired();
      throw new Error('unauthorized');
    }
    var text = await r.text();
    if (text.indexOf('error=unauthorized') >= 0) {
      sessionExpired();
      throw new Error('unauthorized');
    }
    if (!r.ok) throw new Error('HTTP ' + r.status + ' (' + action + ')');
    return text;
  }

  async function awakeHnap(action, inner) {
    return hnap(action, inner);
  }

  function aesEnc(v) {
    try { return AES_Encrypt128(String(v)); } catch (e) { return String(v); }
  }
  function aesDec(v) {
    if (!v) return '';
    try { return AES_Decrypt128(String(v)); } catch (e) { return String(v); }
  }

  function setPath(path, value) {
    var parts = path.split('.');
    var obj = state;
    for (var i = 0; i < parts.length - 1; i++) {
      var k = parts[i];
      if (obj[k] == null) obj[k] = {};
      obj = obj[k];
    }
    obj[parts[parts.length - 1]] = value;
  }

  /* ================= Navigation & State ================= */
  var NAV = [
    { section: '總覽', items: [
      { id: 'dashboard', label: '總覽', icon: 'grid' },
      { id: 'clients', label: '連線裝置', icon: 'users' }
    ]},
    { section: '網路', items: [
      { id: 'internet', label: '網際網路', icon: 'globe' },
      { id: 'mode', label: '運作模式', icon: 'sliders' },
      { id: 'wifi', label: 'Wi-Fi 設定', icon: 'wifi' },
      { id: 'lan', label: 'LAN 與 DHCP', icon: 'network' },
      { id: 'forwarding', label: '連接埠轉送', icon: 'arrow' },
      { id: 'firewall', label: '防火牆', icon: 'shield' },
      { id: 'qos', label: '服務品質 QoS', icon: 'sliders' }
    ]},
    { section: '進階', items: [
      { id: 'webfilter', label: '網站過濾', icon: 'lock', badge: 'NEW' },
      { id: 'tools', label: '診斷工具', icon: 'terminal', badge: 'NEW' },
      { id: 'system', label: '系統', icon: 'cpu' }
    ]}
  ];

  var PAGE_META = {
    dashboard: ['總覽', '路由器即時狀態與網路摘要'],
    clients: ['連線裝置', '檢視所有有線與無線用戶端'],
    internet: ['網際網路', 'WAN 連線方式與上游設定'],
    mode: ['運作模式', '路由器模式與橋接 / AP 模式安全切換'],
    wifi: ['Wi-Fi 設定', '雙頻無線電台與訪客網路'],
    lan: ['LAN 與 DHCP', '區域網路定址與靜態租約'],
    forwarding: ['連接埠轉送', '將內部服務對外開放'],
    firewall: ['防火牆', '輸入政策、SPI 與自訂規則'],
    qos: ['服務品質 QoS', '頻寬限制與裝置優先權'],
    webfilter: ['網站過濾', '使用路由器 Website Filter 封鎖或允許網域'],
    tools: ['診斷工具', 'Ping、DNS 查詢、服務重啟與設定備份'],
    system: ['系統', '裝置資訊、韌體、管理員密碼與事件紀錄']
  };

  function loadEvents() {
    try {
      var a = JSON.parse(localStorage.getItem('likej.events') || '[]');
      return Array.isArray(a) ? a : [];
    } catch (e) { return []; }
  }
  function saveEvents() {
    try { localStorage.setItem('likej.events', JSON.stringify(state.events.slice(0, 80))); } catch (e) {}
  }
  function addEvent(text, tone) {
    var d = new Date();
    var t = ('0' + d.getHours()).slice(-2) + ':' + ('0' + d.getMinutes()).slice(-2) + ':' + ('0' + d.getSeconds()).slice(-2);
    state.events.unshift({ time: t, text: text, tone: tone || 'info' });
    state.events = state.events.slice(0, 80);
    saveEvents();
  }

  function loadToolLog() {
    try {
      var a = JSON.parse(localStorage.getItem('likej.toolLog') || '[]');
      return Array.isArray(a) && a.length ? a : [{ cls: 'dim', text: 'LikeJ 診斷主控台已就緒。選擇上方工具執行測試。' }];
    } catch (e) {
      return [{ cls: 'dim', text: 'LikeJ 診斷主控台已就緒。選擇上方工具執行測試。' }];
    }
  }
  function saveToolLog() {
    try { localStorage.setItem('likej.toolLog', JSON.stringify(state.toolLog.slice(-120))); } catch (e) {}
  }

  var state = {
    page: 'dashboard',
    filters: { clients: 'all', search: '' },
    device: {},
    routerLan: {},
    network: {},
    modeInfo: {},
    wan: { type: 'DHCP', hostname: '', mtu: '1500', ipaddr: '', mask: '', gateway: '', dns1: '', dns2: '', username: '', password: '', serviceName: '', autoReconnect: false, maxIdleTime: '0', mac: '' },
    wanStatus: '',
    internetStatus: '',
    wifi: { r24: { radio: {}, sec: {} }, r5: { radio: {}, sec: {} }, g24: { radio: {}, sec: {} }, g5: { radio: {}, sec: {} } },
    clients: [],
    macfilters: { enabled: false, allow: false, list: [] },
    forwarding: [],
    firewall: { settings: {}, status: 'Enable_BlackList', rules: [] },
    qos: { enabled: false, upMbps: '', downMbps: '', wifiPriority: 1, lanPriority: 2, active: false, wanDev: '-', lanDevs: '-', devices: [] },
    webfilter: { method: 'DENY', urls: [] },
    guestZone: {},
    admin: {},
    time: {},
    firmware: {},
    syslog: {},
    status: {},
    rates: { down: 0, up: 0 },
    traffic: [],
    trafficMon: { conns: {}, totals: {}, rates: {}, history: {}, lastAt: 0, ready: false },
    blocks: {},
    schedules: [],
    scheduleActive: {},
    routerTime: '',
    routerEpoch: 0,
    toolLog: loadToolLog(),
    events: loadEvents(),
    selectedWanType: 'dhcp'
  };

  var view = document.getElementById('view');
  var nav = document.getElementById('nav');
  var sidebar = document.getElementById('sidebar');
  var scrim = document.getElementById('sidebarScrim');
  var modalRoot = document.getElementById('modalRoot');
  var toastRoot = document.getElementById('toastRoot');
  var pageTitle = document.getElementById('pageTitle');
  var netPill = document.getElementById('netPill');
  var netPillText = document.getElementById('netPillText');
  var pollTimer = null;
  var trafficTimer = null;
  var blockTimer = null;
  var wpsTimer = null;
  var wpsActive = false;
  var wpsPolling = false;
  var wpsStartedAt = 0;
  var wpsDeadline = 0;
  var navSeq = 0;

  /* ================= Formatting helpers ================= */
  function fmtUptime(sec) {
    sec = Number(sec) || 0;
    var d = Math.floor(sec / 86400);
    var h = Math.floor((sec % 86400) / 3600);
    var m = Math.floor((sec % 3600) / 60);
    if (d > 0) return d + '天 ' + h + '小時';
    if (h > 0) return h + '小時 ' + m + '分';
    return m + '分 ' + Math.floor(sec % 60) + '秒';
  }
  function fmtRate(bps) {
    bps = Number(bps) || 0;
    if (bps < 1024) return bps.toFixed(0) + ' B/s';
    if (bps < 1048576) return (bps / 1024).toFixed(1) + ' KB/s';
    return (bps / 1048576).toFixed(2) + ' MB/s';
  }
  function fmtRateShort(bps) {
    bps = Number(bps) || 0;
    if (bps < 1024) return bps.toFixed(0) + ' B/s';
    if (bps < 1048576) return (bps / 1024).toFixed(1) + ' KB/s';
    return (bps / 1048576).toFixed(2) + ' MB/s';
  }
  function fmtBytes(bytes) {
    bytes = Number(bytes) || 0;
    if (bytes < 1024) return bytes.toFixed(0) + ' B';
    if (bytes < 1048576) return (bytes / 1024).toFixed(1) + ' KB';
    if (bytes < 1073741824) return (bytes / 1048576).toFixed(2) + ' MB';
    return (bytes / 1073741824).toFixed(2) + ' GB';
  }
  function parseBlockList(text) {
    var out = {};
    var now = Date.now();
    String(text || '').split(/\r?\n/).forEach(function (line) {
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
      if (rem > 0) els[i].textContent = '\u5269\u9918 ' + fmtBlockCountdown(rem);
      else els[i].textContent = '\u5373\u5c07\u89e3\u9664';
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

  function newTrafficMon() {
    return { conns: {}, totals: {}, rates: {}, history: {}, lastAt: 0, ready: false };
  }
  function parseConntrack(text) {
    var out = [];
    var txt = String(text || '');
    txt = txt.replace(/use=(\d+)(?=\s*(?:tcp|udp|icmp|unknown|ipv4|ipv6)\b)/g, 'use=$1\n');
    txt.split(/\r?\n/).forEach(function (line) {
      if (!line || line.indexOf('src=') < 0) return;
      var pm = line.match(/^\s*(\S+)/);
      var proto = pm ? pm[1] : '?';
      if (proto === 'ipv4' || proto === 'ipv6') {
        var p2 = line.match(/^\s*(?:ipv4|ipv6)\s+\d+\s+(\S+)/);
        if (p2) proto = p2[1];
      }
      var tuples = [];
      var rx = /src=(\d{1,3}(?:\.\d{1,3}){3})\s+dst=(\d{1,3}(?:\.\d{1,3}){3})([^\n]*?)packets=(\d+)\s+bytes=(\d+)/g;
      var m;
      while ((m = rx.exec(line)) !== null) {
        var extra = m[3] || '';
        var pm2 = extra.match(/sport=(\d+)\s+dport=(\d+)/);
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
  function fmtMbps(bps) {
    return ((Number(bps) || 0) * 8 / 1048576).toFixed(2) + ' Mbps';
  }
  function toArray(v) { return Array.isArray(v) ? v : []; }
  function boolOf(v) { return String(v).toLowerCase() === 'true' || v === '1'; }
  function valOf(v) { return v == null ? '' : String(v); }
  function isBridgeMode() {
    var m = state.modeInfo || {};
    if (m.mode) return String(m.mode).toLowerCase() === 'bridge';
    var t = String((state.device && state.device.type) || '').toLowerCase();
    return t.indexOf('accesspoint') >= 0 || t.indexOf('bridge') >= 0;
  }
  function currentLanIp() {
    var m = state.modeInfo || {};
    if (m.ip && m.mode) return m.ip;
    if (isBridgeMode()) return m.bridgeIp || state.routerLan.ip || state.network.ip || '192.168.1.2';
    return state.routerLan.ip || state.network.ip || m.routerIp || '192.168.0.1';
  }
  function currentLanMask() {
    var m = state.modeInfo || {};
    if (m.mask && m.mode) return m.mask;
    return state.routerLan.mask || state.network.mask || state.modeInfo.subnet || '255.255.255.0';
  }
  function currentRecoveryIp() {
    var m = state.modeInfo || {};
    return m.recoveryIp || (isBridgeMode() ? '192.168.0.50' : currentLanIp());
  }
  function modeLabel() {
    if (isBridgeMode()) return '橋接 / AP 模式';
    return '路由器模式';
  }
  function wanIsOnline() {
    var s = String(state.wanStatus || '').toUpperCase();
    var i = String(state.internetStatus || '').toUpperCase();
    if (s === 'DISCONNECTED' || s === 'CONNECTING' || s === '') return false;
    if (i.indexOf('NOTCONNECTED') >= 0) return false;
    return s === 'CONNECTED' || i === 'OK' || i === 'CONNECTED';
  }
  function ipValid(v) {
    if (!/^\d{1,3}(\.\d{1,3}){3}$/.test(v)) return false;
    return v.split('.').every(function (x) { return Number(x) >= 0 && Number(x) <= 255; });
  }
  function targetValid(v) {
    return /^[A-Za-z0-9.:_-]+$/.test(v) && !/^-/.test(v);
  }
  function domainValid(v) {
    return /^[A-Za-z0-9*_.-]{1,253}$/.test(v);
  }

  /* ================= Parsing helpers ================= */
  function parseStatus(text) {
    var o = { net: {}, arp: [] };
    String(text || '').split(/\r?\n/).forEach(function (line) {
      line = line.trim();
      if (!line || line.indexOf('error=') === 0) return;
      if (line.indexOf('net:') === 0) {
        var p = line.split(':');
        if (p.length >= 4) o.net[p[1]] = { rx: Number(p[2]) || 0, tx: Number(p[3]) || 0 };
      } else if (line.indexOf('arp:') === 0) {
        var q = line.split(':');
        if (q.length >= 3) o.arp.push({ ip: q[1], mac: q.slice(2).join(':') });
      } else {
        var i = line.indexOf('=');
        if (i > 0) o[line.slice(0, i)] = line.slice(i + 1);
      }
    });
    return o;
  }

  function parseClients(resp) {
    var out = [];
    allByName(resp, 'ClientInfo').forEach(function (n) {
      var mac = txt(n, 'MacAddress');
      if (!mac) return;
      out.push({
        mac: mac,
        ip: txt(n, 'IPv4Address'),
        ip6: txt(n, 'IPv6Address'),
        type: txt(n, 'Type'),
        deviceName: txt(n, 'DeviceName'),
        nickname: txt(n, 'NickName'),
        reserveIP: txt(n, 'ReserveIP'),
        band: txt(n, 'Band'),
        rssi: txt(n, 'Rssi'),
        signal: txt(n, 'SignalLevel')
      });
    });
    return out;
  }

  function parseForwarding(resp) {
    var out = [];
    allByName(resp, 'PortForwardingInfo').forEach(function (n) {
      var name = txt(n, 'PortForwardingDescription');
      var ip = txt(n, 'LocalIPAddress');
      var tcp = txt(n, 'TCPPorts');
      var udp = txt(n, 'UDPPorts');
      if (!name && !ip && !tcp && !udp) return;
      out.push({
        enabled: boolOf(txt(n, 'Enabled')),
        desc: name,
        ip: ip,
        tcp: tcp,
        udp: udp,
        schedule: txt(n, 'ScheduleName') || 'ALWAYS'
      });
    });
    return out;
  }

  function parseFirewallRules(resp) {
    var out = [];
    allByName(resp, 'IPv4FirewallRule').forEach(function (n) {
      var name = txt(n, 'Name');
      var proto = txt(n, 'Protocol');
      var src = txt(n, 'SrcIPv4AddressRangeStart');
      var dst = txt(n, 'DestIPv4AddressRangeStart');
      if (!name && !proto && !src && !dst) return;
      out.push({
        name: name,
        status: txt(n, 'Status') || 'Enable',
        schedule: txt(n, 'Schedule') || 'Always',
        srcInterface: txt(n, 'SrcInterface') || 'WAN',
        srcStart: src,
        srcEnd: txt(n, 'SrcIPv4AddressRangeEnd'),
        destInterface: txt(n, 'DestInterface') || 'LAN',
        destStart: dst,
        destEnd: txt(n, 'DestIPv4AddressRangeEnd'),
        protocol: proto || 'Any',
        portStart: txt(n, 'PortRangeStart') || '0',
        portEnd: txt(n, 'PortRangeEnd') || '0'
      });
    });
    return out;
  }

  function mbpsToKbps(v) {
    var n = Number(v);
    if (!isFinite(n) || n < 0) return NaN;
    return Math.round(n * 1000);
  }
  function kbpsToMbpsText(k) {
    k = Number(k) || 0;
    if (k <= 0) return '';
    return String(Math.round(k) / 1000);
  }
  function qosName(v) {
    return String(v == null ? '' : v).replace(/[\x00-\x1f\x7f|;]/g, ' ').replace(/\s+/g, ' ').trim().slice(0, 40);
  }
  function qosDecodeName(v) {
    var s = String(v == null ? '' : v);
    try { return decodeURIComponent(s); } catch (e) { return s; }
  }
  function priorityOptions(selected) {
    var choices = [[0, '最高（0）'], [1, '高（1）'], [2, '一般（2）'], [3, '最低（3）']];
    var sel = String(selected == null ? 2 : selected);
    return choices.map(function (c) {
      return '<option value="' + c[0] + '"' + (String(c[0]) === sel ? ' selected' : '') + '>' + c[1] + '</option>';
    }).join('');
  }
  function priorityLabel(p) {
    return { '0': '最高（0）', '1': '高（1）', '2': '一般（2）', '3': '最低（3）' }[String(p)] || ('一般（' + esc(p) + '）');
  }
  function parseQosStatus(text) {
    var out = { devices: [] };
    String(text || '').split(/\r?\n/).forEach(function (line) {
      line = line.trim();
      if (!line || line === 'DONE' || line.indexOf('error=') === 0) return;
      if (line.indexOf('device=') === 0) {
        var p = line.slice(7).split('|');
        if (p.length < 5) return;
        out.devices.push({
          mac: p[0],
          name: p[1] ? qosDecodeName(p[1]) : p[0],
          downKbps: Number(p[2]) || 0,
          upKbps: Number(p[3]) || 0,
          priority: Number(p[4]) || 0
        });
        return;
      }
      var i = line.indexOf('=');
      if (i > 0) out[line.slice(0, i)] = line.slice(i + 1);
    });
    return out;
  }

  function parseRadio(resp) {
    return {
      radioId: txt(resp, 'RadioID'),
      enabled: boolOf(txt(resp, 'Enabled')),
      ssid: txt(resp, 'SSID'),
      mode: txt(resp, 'Mode'),
      channel: txt(resp, 'Channel') || '0',
      txpower: txt(resp, 'TXPower') || '100',
      width: txt(resp, 'ChannelWidth') || '0',
      broadcast: txt(resp, 'SSIDBroadcast') === '' ? true : boolOf(txt(resp, 'SSIDBroadcast')),
      schedule: txt(resp, 'ScheduleName') || 'ALWAYS',
      coexistence: boolOf(txt(resp, 'Coexistence')),
      mac: txt(resp, 'MacAddress')
    };
  }
  function parseSecurity(resp) {
    var raw = txt(resp, 'Key');
    var sec = {
      enabled: boolOf(txt(resp, 'Enabled')),
      type: txt(resp, 'Type'),
      encryption: txt(resp, 'Encryption'),
      keyRaw: raw,
      key: raw ? aesDec(raw) : '',
      renewal: txt(resp, 'KeyRenewal') || '3600'
    };
    sec.option = sec.enabled ? ((sec.type || 'WPA2-PSK') + '|' + (sec.encryption || 'AES')) : 'NONE|';
    if (sec.option === 'WPA2-PSK|AES' || sec.option === 'WPA2-PSK|TKIPORAES' || sec.option === 'WPAORWPA2-PSK|TKIPORAES' || sec.option === 'WPAORWPA2-PSK|AES') {
      // supported option
    } else if (sec.enabled) {
      sec.option = 'WPA2-PSK|AES';
    }
    return sec;
  }

  /* ================= Data loaders ================= */
  function parseAdvNetwork(resp) {
    if (!resp) return;
    state.advNetwork = {
      UPNP: boolOf(txt(resp, 'UPNP')),
      MulticastIPv4: boolOf(txt(resp, 'MulticastIPv4')),
      MulticastIPv6: boolOf(txt(resp, 'MulticastIPv6')),
      WANPortSpeed: txt(resp, 'WANPortSpeed') || 'Auto'
    };
  }
  async function loadDevice() {
    var results = await Promise.allSettled([
      hnap('GetDeviceSettings'),
      hnap('GetRouterLanSettings'),
      hnap('GetNetworkSettings'),
      hnap('GetWanSettings'),
      hnap('GetCurrentInternetStatus'),
      hnap('GetWanStatus'),
      hnap('GetFirmwareSettings'),
      hnap('GetAdvNetworkSettings')
    ]);
    var d = results[0].status === 'fulfilled' ? results[0].value : null;
    var rl = results[1].status === 'fulfilled' ? results[1].value : null;
    var net = results[2].status === 'fulfilled' ? results[2].value : null;
    var wan = results[3].status === 'fulfilled' ? results[3].value : null;
    var is = results[4].status === 'fulfilled' ? results[4].value : null;
    var ws = results[5].status === 'fulfilled' ? results[5].value : null;
    var fw = results[6].status === 'fulfilled' ? results[6].value : null;
    if (results[7] && results[7].status === 'fulfilled') parseAdvNetwork(results[7].value);
    if (d) {
      state.device = {
        deviceName: txt(d, 'DeviceName'),
        modelName: txt(d, 'ModelName'),
        modelDescription: txt(d, 'ModelDescription'),
        vendorName: txt(d, 'VendorName'),
        firmwareVersion: txt(d, 'FirmwareVersion'),
        hardwareVersion: txt(d, 'HardwareVersion'),
        presentationURL: txt(d, 'PresentationURL'),
        type: txt(d, 'Type'),
        captcha: boolOf(txt(d, 'CAPTCHA')),
        latestFirmwareVersion: txt(d, 'LatestFirmwareVersion')
      };
    }
    if (rl) {
      state.routerLan = {
        ip: txt(rl, 'RouterIPAddress'),
        mask: txt(rl, 'RouterSubnetMask'),
        dhcp: boolOf(txt(rl, 'DHCPServerEnabled')),
        mac: txt(rl, 'RouterMACAddress')
      };
    }
    if (net) {
      state.network = {
        ip: txt(net, 'IPAddress'),
        mask: txt(net, 'SubnetMask'),
        deviceName: txt(net, 'DeviceName'),
        localDomain: txt(net, 'LocalDomainName'),
        rangeStart: txt(net, 'IPRangeStart'),
        rangeEnd: txt(net, 'IPRangeEnd'),
        leaseTime: txt(net, 'LeaseTime'),
        broadcast: boolOf(txt(net, 'Broadcast')),
        dnsRelay: txt(net, 'DNSRelay') === '' ? true : boolOf(txt(net, 'DNSRelay'))
      };
    }
    if (wan) {
      var passRaw = txt(wan, 'Password');
      state.wan = {
        type: txt(wan, 'Type') || 'DHCP',
        hostname: txt(wan, 'HostName'),
        mtu: txt(wan, 'MTU') || '1500',
        ipaddr: txt(wan, 'IPAddress'),
        mask: txt(wan, 'SubnetMask'),
        gateway: txt(wan, 'Gateway'),
        dns1: txt(wan, 'Primary'),
        dns2: txt(wan, 'Secondary'),
        username: txt(wan, 'Username'),
        password: passRaw ? aesDec(passRaw) : '',
        passwordEnc: !!passRaw,
        serviceName: txt(wan, 'ServiceName'),
        autoReconnect: boolOf(txt(wan, 'AutoReconnect')),
        maxIdleTime: txt(wan, 'MaxIdleTime') || '0',
        mac: txt(wan, 'MacAddress'),
        macCloneEnable: boolOf(txt(wan, 'MacCloneEnable')),
        ipv6Type: txt(wan, 'Type')
      };
    }
    if (is) {
      var ir = findResultNode(is);
      state.internetStatus = ir ? String(ir.textContent || '').trim() : txt(is, 'Status');
    }
    if (ws) {
      state.wanStatus = txt(ws, 'Status') || (findResultNode(ws) ? String(findResultNode(ws).textContent || '').trim() : '');
    }
    if (fw) {
      state.firmware = {
        vendor: txt(fw, 'VendorName'),
        model: txt(fw, 'ModelName'),
        revision: txt(fw, 'ModelRevision'),
        version: txt(fw, 'FirmwareVersion'),
        date: txt(fw, 'FirmwareDate'),
        updateMethods: txt(fw, 'UpdateMethods')
      };
    }
  }

  async function loadWifi() {
    var main = await Promise.allSettled([
      hnap('GetWLanRadioSettings', '<RadioID>RADIO_2.4GHz</RadioID>'),
      hnap('GetWLanRadioSecurity', '<RadioID>RADIO_2.4GHz</RadioID>'),
      hnap('GetWLanRadioSettings', '<RadioID>RADIO_5GHz</RadioID>'),
      hnap('GetWLanRadioSecurity', '<RadioID>RADIO_5GHz</RadioID>')
    ]);
    function pick(r, i, fallback) { return r[i].status === 'fulfilled' ? r[i].value : fallback; }
    state.wifi.r24.radio = parseRadio(pick(main, 0, null));
    state.wifi.r24.sec = parseSecurity(pick(main, 1, null));
    state.wifi.r5.radio = parseRadio(pick(main, 2, null));
    state.wifi.r5.sec = parseSecurity(pick(main, 3, null));
    var guest = await Promise.allSettled([
      hnap('GetWLanRadioSettings', '<RadioID>RADIO_2.4G_Guest</RadioID>'),
      hnap('GetWLanRadioSecurity', '<RadioID>RADIO_2.4G_Guest</RadioID>'),
      hnap('GetWLanRadioSettings', '<RadioID>RADIO_5G_Guest</RadioID>'),
      hnap('GetWLanRadioSecurity', '<RadioID>RADIO_5G_Guest</RadioID>')
    ]);
    state.wifi.g24.radio = parseRadio(pick(guest, 0, null));
    state.wifi.g24.sec = parseSecurity(pick(guest, 1, null));
    state.wifi.g5.radio = parseRadio(pick(guest, 2, null));
    state.wifi.g5.sec = parseSecurity(pick(guest, 3, null));
  }

  async function loadClients() {
    var results = await Promise.allSettled([
      hnap('GetClientInfo'),
      hnap('GetMACFilters2'),
      apiCall('block', 'list'),
      apiCall('schedule', 'list')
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
    if (results[3] && results[3].status === 'fulfilled') {
      var sp = parseScheduleList(results[3].value);
      state.schedules = sp.list;
      state.scheduleActive = sp.active;
      state.routerTime = sp.time;
      state.routerEpoch = sp.epoch;
    }
  }

  async function loadInternet() {
    var results = await Promise.allSettled([
      hnap('GetWanSettings'),
      hnap('GetCurrentInternetStatus'),
      hnap('GetWanStatus')
    ]);
    if (results[0].status === 'fulfilled') {
      var wan = results[0].value;
      var passRaw = txt(wan, 'Password');
      state.wan = {
        type: txt(wan, 'Type') || 'DHCP',
        hostname: txt(wan, 'HostName'),
        mtu: txt(wan, 'MTU') || '1500',
        ipaddr: txt(wan, 'IPAddress'),
        mask: txt(wan, 'SubnetMask'),
        gateway: txt(wan, 'Gateway'),
        dns1: txt(wan, 'Primary'),
        dns2: txt(wan, 'Secondary'),
        username: txt(wan, 'Username'),
        password: passRaw ? aesDec(passRaw) : '',
        passwordEnc: !!passRaw,
        serviceName: txt(wan, 'ServiceName'),
        autoReconnect: boolOf(txt(wan, 'AutoReconnect')),
        maxIdleTime: txt(wan, 'MaxIdleTime') || '0',
        mac: txt(wan, 'MacAddress'),
        macCloneEnable: boolOf(txt(wan, 'MacCloneEnable'))
      };
    }
    if (results[1].status === 'fulfilled') {
      var ir = findResultNode(results[1].value);
      state.internetStatus = ir ? String(ir.textContent || '').trim() : txt(results[1].value, 'Status');
    }
    if (results[2].status === 'fulfilled') {
      state.wanStatus = txt(results[2].value, 'Status') || (findResultNode(results[2].value) ? String(findResultNode(results[2].value).textContent || '').trim() : '');
    }
    var t = String(state.wan.type).toLowerCase();
    state.selectedWanType = t.indexOf('pppoe') >= 0 ? 'pppoe' : t.indexOf('static') >= 0 ? 'static' : 'dhcp';
  }

  async function loadMode() {
    try {
      var text = await apiCall('mode');
      var m = parseStatus(text);
      if (m.error === 'status_pending') {
        await delay(1200);
        text = await apiCall('mode');
        m = parseStatus(text);
      }
      if (m.ok === '1' || m.mode) {
        state.modeInfo = {
          mode: String(m.mode || '').toLowerCase(),
          runtimeLayout: String(m.runtime_layout || '').toLowerCase(),
          wirelessMode: m.wirelessmode || '',
          natDisabled: String(m.nat_disabled || '0') === '1',
          ip: m.ip || '',
          mask: m.mask || '',
          prefix: m.prefix || '',
          subnet: m.subnet || '',
          routerIp: m.router_ip || '192.168.0.1',
          bridgeIp: m.bridge_ip || '192.168.1.2',
          recoveryIp: m.recovery_ip || '',
          nextMode: String(m.next_mode || (m.mode === 'bridge' ? 'router' : 'bridge')).toLowerCase(),
          switchReady: m.switch_ready === '1',
          reason: m.reason || ''
        };
      }
    } catch (e) {
      // 舊版韌體或 API 尚未就緒時，沿用 HNAP 與裝置資訊回退顯示
    }
  }

  async function loadLan() {
    var results = await Promise.allSettled([
      hnap('GetNetworkSettings'),
      hnap('GetRouterLanSettings'),
      hnap('GetGuestZoneRouterSettings'),
      hnap('GetClientInfo'),
      hnap('GetAdvNetworkSettings')
    ]);
    if (results[0].status === 'fulfilled') {
      var net = results[0].value;
      state.network = {
        ip: txt(net, 'IPAddress'),
        mask: txt(net, 'SubnetMask'),
        deviceName: txt(net, 'DeviceName'),
        localDomain: txt(net, 'LocalDomainName'),
        rangeStart: txt(net, 'IPRangeStart'),
        rangeEnd: txt(net, 'IPRangeEnd'),
        leaseTime: txt(net, 'LeaseTime'),
        broadcast: boolOf(txt(net, 'Broadcast')),
        dnsRelay: txt(net, 'DNSRelay') === '' ? true : boolOf(txt(net, 'DNSRelay')),
        rangeStartFull: '',
        rangeEndFull: ''
      };
    }
    if (results[1].status === 'fulfilled') {
      var rl = results[1].value;
      state.routerLan = {
        ip: txt(rl, 'RouterIPAddress'),
        mask: txt(rl, 'RouterSubnetMask'),
        dhcp: boolOf(txt(rl, 'DHCPServerEnabled')),
        mac: txt(rl, 'RouterMACAddress')
      };
    }
    if (results[2].status === 'fulfilled') {
      var gz = results[2].value;
      state.guestZone = {
        internetAccessOnly: boolOf(txt(gz, 'InternetAccessOnly')),
        ip: txt(gz, 'IPAddress'),
        mask: txt(gz, 'SubnetMask'),
        dhcp: boolOf(txt(gz, 'DHCPServer')),
        rangeStart: txt(gz, 'DHCPRangeStart'),
        rangeEnd: txt(gz, 'DHCPRangeEnd'),
        lease: txt(gz, 'DHCPLeaseTime')
      };
    }
    if (results[3].status === 'fulfilled') state.clients = parseClients(results[3].value);
    if (results[4] && results[4].status === 'fulfilled') parseAdvNetwork(results[4].value);
    var bridge = isBridgeMode();
    if (bridge) {
      var mi = state.modeInfo || {};
      if (!state.network.ip) state.network.ip = mi.ip || currentLanIp();
      if (!state.network.mask) state.network.mask = mi.mask || currentLanMask();
      state.network.rangeStart = '';
      state.network.rangeEnd = '';
      state.network.rangeStartFull = '';
      state.network.rangeEndFull = '';
      state.network.localDomain = '';
      state.network.leaseTime = '0';
      state.network.dnsRelay = false;
      state.network.broadcast = false;
      state.routerLan.dhcp = false;
      if (!state.routerLan.ip) state.routerLan.ip = currentLanIp();
      if (!state.routerLan.mask) state.routerLan.mask = currentLanMask();
    } else {
      var prefix = (state.network.ip || (state.modeInfo && state.modeInfo.routerIp) || '192.168.0.1').split('.').slice(0, 3).join('.');
      state.network.rangeStartFull = prefix + '.' + (state.network.rangeStart || '100');
      state.network.rangeEndFull = prefix + '.' + (state.network.rangeEnd || '199');
    }
    state.network._origIp = state.network.ip;
    state.network._origMask = state.network.mask;
    if (state.wan.type == null) state.wan.type = 'DHCP';
    if (state.routerLan.ip) state.lanIp = state.routerLan.ip;
  }

  async function loadForwarding() {
    var resp = await hnap('GetPortForwardingSettings');
    state.forwarding = parseForwarding(resp);
  }

  async function loadFirewall() {
    var results = await Promise.allSettled([
      hnap('GetFirewallSettings'),
      hnap('GetIPv4FirewallSettings')
    ]);
    if (results[0].status === 'fulfilled') {
      var f = results[0].value;
      state.firewall.settings = {
        SPIIPv4: boolOf(txt(f, 'SPIIPv4')),
        AntiSpoof: boolOf(txt(f, 'AntiSpoof')),
        ALGPPTP: txt(f, 'ALGPPTP') === '' ? true : boolOf(txt(f, 'ALGPPTP')),
        ALGIPSec: txt(f, 'ALGIPSec') === '' ? true : boolOf(txt(f, 'ALGIPSec')),
        ALGRTSP: boolOf(txt(f, 'ALGRTSP')),
        ALGSIP: txt(f, 'ALGSIP') === '' ? true : boolOf(txt(f, 'ALGSIP'))
      };
    }
    if (results[1].status === 'fulfilled') {
      state.firewall.status = txt(results[1].value, 'IPv4_FirewallStatus') || 'Enable_BlackList';
      state.firewall.rules = parseFirewallRules(results[1].value);
    }
  }

  async function loadQos() {
    var results = await Promise.allSettled([
      apiCall('qos', 'status'),
      hnap('GetClientInfo')
    ]);
    if (results[0].status !== 'fulfilled') throw new Error('讀取 QoS 失敗');
    var st = parseQosStatus(results[0].value);
    state.qos = {
      enabled: String(st.enabled) === '1',
      upMbps: kbpsToMbpsText(st.up_kbps),
      downMbps: kbpsToMbpsText(st.down_kbps),
      wifiPriority: st.wifi_priority != null ? Number(st.wifi_priority) : 1,
      lanPriority: st.lan_priority != null ? Number(st.lan_priority) : 2,
      active: String(st.active) === '1',
      wanDev: st.wan_dev || '-',
      lanDevs: st.lan_devs || '-',
      bridge: String(st.bridge) === '1',
      devices: st.devices
    };
    if (results[1].status === 'fulfilled') state.clients = parseClients(results[1].value);
  }

  async function loadWebFilter() {
    var resp = await hnap('GetWebFilterSettings');
    var method = txt(resp, 'WebFilterMethod') || 'DENY';
    var urls = [];
    var wrap = tagByName(resp, 'WebFilterURLs');
    if (wrap) {
      allByName(wrap, 'string').forEach(function (n) {
        var s = String(n.textContent || '').trim();
        if (s) urls.push(s);
      });
    }
    state.webfilter = { method: method.toUpperCase() === 'ALLOW' ? 'ALLOW' : 'DENY', urls: urls };
  }

  async function loadStatus() {
    var text = await apiCall('status');
    var st = parseStatus(text);
    var prev = state.status;
    var now = Date.now();
    state.rates = { down: 0, up: 0 };
    if (prev && prev.net && prev.net.br0 && st.net && st.net.br0 && prev._ts) {
      var dt = Math.max(0.5, (now - prev._ts) / 1000);
      state.rates.down = Math.max(0, (st.net.br0.rx - prev.net.br0.rx) / dt);
      state.rates.up = Math.max(0, (st.net.br0.tx - prev.net.br0.tx) / dt);
    }
    st._ts = now;
    state.status = st;
    state.traffic.push({ down: state.rates.down, up: state.rates.up });
    if (state.traffic.length > 36) state.traffic = state.traffic.slice(-36);
    updateTopStatus();
    updateSidebarStatus();
  }

  async function loadSystem() {
    var results = await Promise.allSettled([
      loadDevice(),
      loadMode(),
      hnap('GetAdministrationSettings'),
      hnap('GetTimeSettings'),
      hnap('GetSysLogSettings'),
      loadStatus()
    ]);
    if (results[2].status === 'fulfilled') {
      var a = results[2].value;
      state.admin = {
        https: boolOf(txt(a, 'HTTPS')),
        remoteMgt: boolOf(txt(a, 'RemoteMgt')),
        remotePort: txt(a, 'RemoteMgtPort'),
        remoteHttps: boolOf(txt(a, 'RemoteMgtHTTPS')),
        inboundFilter: txt(a, 'InboundFilter')
      };
    }
    if (results[3].status === 'fulfilled') {
      var t = results[3].value;
      state.time = {
        currentDate: txt(t, 'CurrentDate'),
        currentTime: txt(t, 'CurrentTime'),
        ntp: boolOf(txt(t, 'NTP')),
        ntpServer: txt(t, 'NTPServer'),
        timeZone: txt(t, 'TimeZone'),
        daylight: boolOf(txt(t, 'DaylightSaving'))
      };
    }
    if (results[4].status === 'fulfilled') {
      var s = results[4].value;
      state.syslog = { enabled: boolOf(txt(s, 'SysLog')), ip: txt(s, 'IPAddress') };
    }
  }

  var LOADERS = {
    dashboard: async function () {
      await Promise.all([loadDevice(), loadMode(), loadWifi(), loadClients(), loadStatus()]);
    },
    clients: loadClients,
    internet: async function () { await Promise.all([loadMode(), loadInternet()]); },
    mode: async function () { await Promise.all([loadMode(), loadLan(), loadStatus()]); },
    wifi: loadWifi,
    lan: async function () { await loadMode(); await loadLan(); },
    forwarding: loadForwarding,
    firewall: loadFirewall,
    qos: loadQos,
    webfilter: loadWebFilter,
    tools: loadStatus,
    system: loadSystem
  };

  /* ================= Topbar / Sidebar status ================= */
  function updateTopStatus() {
    var online = wanIsOnline();
    if (netPill) {
      netPill.classList.toggle('online', online);
      netPill.classList.toggle('offline', !online);
    }
    if (netPillText) netPillText.textContent = online ? '網際網路已連線' : 'WAN 未連線';
  }
  function updateSidebarStatus() {
    var st = state.status || {};
    var fwShort = document.getElementById('fwShort');
    if (fwShort) fwShort.textContent = 'DIR-822 C1 · v' + (state.device.firmwareVersion || state.firmware.version || '3.15');
    var dot = document.getElementById('healthDot');
    var text = document.getElementById('healthText');
    var total = 0, up = 0;
    ['proc_httpd', 'proc_hostapd', 'proc_dnsmasq', 'proc_mfcd'].forEach(function (k) {
      total++;
      if (Number(st[k] || 0) > 0) up++;
    });
    if (dot) dot.style.background = up >= 3 ? 'var(--ok, #22c55e)' : '#f59e0b';
    if (text) text.textContent = '服務 ' + up + '/' + total + ' 正常';
  }

  /* ================= UI helpers ================= */
  function pageHead(title, desc, actions) {
    return '<div class="page-head"><div><h2>' + esc(title) + '</h2><p>' + esc(desc) + '</p></div>' + (actions ? '<div class="card-actions">' + actions + '</div>' : '') + '</div>';
  }
  function switchHtml(checked, model, opts) {
    opts = opts || {};
    return '<label class="switch" style="' + (opts.disabled ? 'opacity:.55;cursor:not-allowed' : '') + '"><input type="checkbox" data-model="' + esc(model) + '" ' + (checked ? 'checked' : '') + (opts.disabled ? ' disabled' : '') + '><span class="switch-track"></span>' + (opts.label ? '<span class="switch-label">' + esc(opts.label) + '</span>' : '') + '</label>';
  }
  function statCard(o) {
    return '<div class="card stat-card">' +
      '<div class="stat-top"><div class="stat-icon ' + (o.tone || '') + '">' + icon(o.icon) + '</div>' + (o.badge || '') + '</div>' +
      '<div><div class="stat-value"' + (o.valueId ? ' id="' + o.valueId + '"' : '') + '>' + o.value + '</div><div class="stat-label">' + esc(o.label) + '</div></div>' +
      '<div class="stat-meta"' + (o.metaId ? ' id="' + o.metaId + '"' : '') + '>' + (o.meta || '') + '</div>' +
      '</div>';
  }
  function infoRows(rows) {
    return '<div class="info-list">' + rows.map(function (r) {
      return '<div class="info-row"><span>' + esc(r[0]) + '</span><span>' + r[1] + '</span></div>';
    }).join('') + '</div>';
  }
  function loadingHtml(msg) {
    return '<div class="page"><div class="card"><div class="card-body" style="padding:40px;text-align:center;color:var(--muted,#94a3b8)">' +
      '<div style="font-size:20px;margin-bottom:8px">◌</div><div>' + esc(msg || '正在讀取路由器設定…') + '</div></div></div></div>';
  }
  function openModal(title, desc, body) {
    stopWpsPairing();
    modalRoot.innerHTML = '<div class="modal"><div class="modal-head"><div><h3>' + esc(title) + '</h3>' + (desc ? '<p>' + esc(desc) + '</p>' : '') + '</div><button class="btn btn-sm btn-icon btn-ghost" data-action="close-modal">' + icon('x') + '</button></div>' + body + '</div>';
    modalRoot.classList.add('open');
  }
  function closeModal() {
    stopWpsPairing();
    modalRoot.innerHTML = '';
    modalRoot.classList.remove('open');
  }
  function toast(msg, tone) {
    if (!toastRoot) return;
    var t = document.createElement('div');
    t.className = 'toast' + (tone ? ' ' + tone : '');
    t.textContent = msg;
    toastRoot.appendChild(t);
    setTimeout(function () {
      t.classList.add('leaving');
      setTimeout(function () { if (t.parentNode) t.parentNode.removeChild(t); }, 280);
    }, 2800);
  }
  function busy(btn, on, text) {
    if (!btn) return;
    if (on) {
      btn.dataset.old = btn.textContent;
      btn.disabled = true;
      btn.textContent = text || '處理中…';
    } else {
      btn.disabled = false;
      btn.textContent = btn.dataset.old || btn.textContent;
    }
  }
  function menuClose() {
    if (sidebar) sidebar.classList.remove('open');
    if (scrim) scrim.classList.remove('open');
  }

  /* ================= Dashboard ================= */
  function memoryUsedPct() {
    var st = state.status || {};
    var total = Number(st.mem_total || 0);
    var free = Number(st.mem_free || 0);
    var buffers = Number(st.mem_buffers || 0);
    var cached = Number(st.mem_cached || 0);
    if (!total) return 0;
    return Math.max(0, Math.min(100, Math.round((total - free - buffers - cached) / total * 100)));
  }
  function cpuLoadPct() {
    var st = state.status || {};
    var load = parseFloat(String(st.loadavg || '0').split(/[ ,]+/)[0]) || 0;
    return Math.max(0, Math.min(100, Math.round(load * 100)));
  }
  function uptimeSec() {
    return Number((state.status || {}).uptime || 0) || 0;
  }
  function serviceSummary() {
    var st = state.status || {};
    var names = [['httpd', 'proc_httpd'], ['hostapd', 'proc_hostapd'], ['dnsmasq', 'proc_dnsmasq'], ['mfcd', 'proc_mfcd']];
    return names.map(function (x) {
      var ok = Number(st[x[1]] || 0) > 0;
      return '<span class="badge ' + (ok ? 'green' : 'amber') + '">' + (ok ? '● ' : '○ ') + x[0] + '</span>';
    }).join(' ');
  }

  function renderDashboard() {
    var online = wanIsOnline();
    var clientCount = state.clients.length;
    var wifi24 = state.wifi.r24.radio || {};
    var wifi5 = state.wifi.r5.radio || {};
    var sec24 = state.wifi.r24.sec || {};
    var sec5 = state.wifi.r5.sec || {};
    var fwVer = (state.device.firmwareVersion || state.firmware.version || '3.15') + (state.device.hardwareVersion ? ' / ' + state.device.hardwareVersion : '');
    var loadP = cpuLoadPct();
    var memP = memoryUsedPct();
    var st = state.status || {};
    var wanMeta = online ? ('WAN IP ' + esc(state.wan.ipaddr || state.wan.gateway || '已取得')) : 'WAN 尚未連線';
    var events = state.events.slice(0, 6);
    var html = '<div class="page">';
    html += '<div class="hero"><div><span class="eyebrow">' + (online ? 'SYSTEM NOMINAL' : 'LAN MANAGEMENT ACTIVE') + '</span>' +
      '<h2>' + (online ? '網路運作正常，<span class="gradient-text">一切盡在掌握。</span>' : '路由器管理介面<span class="gradient-text">已連線。</span>') + '</h2>' +
      '<p>' + esc(state.device.modelName || 'DIR-822') + ' ' + esc(state.device.hardwareVersion || 'C1') + ' · ' + esc(modeLabel()) + ' · ' + esc(currentLanIp()) + ' · 目前有 ' + clientCount + ' 台用戶端。' + (online ? '' : (isBridgeMode() ? ' 橋接模式由上游路由器提供閘道與 DHCP。' : ' WAN 尚未連線，區域網路與 Wi-Fi 仍正常運作。')) + '</p></div>' +
      '<div class="hero-actions"><button class="btn btn-primary" data-action="navigate" data-page="tools">' + icon('terminal') + '診斷工具</button>' +
      '<button class="btn" data-action="reboot">' + icon('reboot') + '重新開機</button></div></div>';

    html += '<div class="grid cols-4">' +
      statCard({ icon: 'globe', tone: online ? 'green' : 'amber', value: online ? '已連線' : '未連線', label: 'WAN · ' + esc(state.wan.type || 'DHCP'), metaId: 'statWanMeta', meta: wanMeta, badge: '<span class="badge ' + (online ? 'green' : 'amber') + '">' + (online ? 'ONLINE' : 'LAN ONLY') + '</span>' }) +
      statCard({ icon: 'users', value: String(clientCount), label: '連線裝置', metaId: 'statDevicesMeta', meta: '有線 ' + state.clients.filter(function (c) { return c.type === 'LAN'; }).length + ' · 無線 ' + state.clients.filter(function (c) { return c.type !== 'LAN'; }).length, badge: '<span class="badge cyan">ACTIVE</span>' }) +
      statCard({ icon: 'cpu', tone: 'violet', value: loadP + '%', valueId: 'statCpuValue', label: '系統負載 · RTL8197D', metaId: 'statRamMeta', meta: '記憶體使用 ' + memP + '% · 48 MB', badge: '<span class="badge violet">NOMINAL</span>' }) +
      statCard({ icon: 'clock', tone: 'amber', value: fmtUptime(uptimeSec()), valueId: 'statUptimeValue', label: '系統運行時間', meta: '韌體 ' + esc(fwVer), badge: '<span class="badge amber">STABLE</span>' }) +
      '</div>';

    html += '<div class="grid cols-main" style="margin-top:16px">' +
      '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('activity') + '流量監控</h3><p class="card-sub">區域網路 br0 即時流量 · 每 2 秒更新</p></div>' +
      '<div class="card-actions"><div class="live-rates"><span class="up">↓ <strong id="rateDown">' + fmtRate(state.rates.down) + '</strong></span><span class="down">↑ <strong id="rateUp">' + fmtRate(state.rates.up) + '</strong></span></div></div></div>' +
      '<div class="card-body"><div class="chart-wrap"><canvas id="trafficChart"></canvas></div>' +
      '<div class="chart-legend"><span><i class="legend-dot cyan"></i>下載</span><span><i class="legend-dot violet"></i>上傳</span><span style="margin-left:auto">自動更新 · 2 秒</span></div></div></div>' +
      '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('cpu') + '系統健康</h3><p class="card-sub">硬體與韌體即時資訊</p></div><span class="badge green">HEALTHY</span></div>' +
      '<div class="card-body"><div class="gauge-row">' +
      '<div class="gauge"><div class="gauge-ring" id="gaugeCpu" style="--p:' + loadP + '"><span id="gaugeCpuText">' + loadP + '%</span></div><div class="gauge-label">系統負載</div></div>' +
      '<div class="gauge"><div class="gauge-ring violet" id="gaugeRam" style="--p:' + memP + '"><span id="gaugeRamText">' + memP + '%</span></div><div class="gauge-label">記憶體</div></div>' +
      '</div>' +
      infoRows([
        ['型號', esc((state.device.modelName || 'DIR-822') + ' ' + (state.device.hardwareVersion || 'C1'))],
        ['韌體', 'v' + esc(fwVer) + '（自訂）'],
        ['核心', 'Linux 2.6.30.9'],
        ['運作模式', '<span class="badge ' + (isBridgeMode() ? 'violet' : 'cyan') + '">' + esc(modeLabel()) + '</span>'],
        ['LAN 位址', '<span class="mono">' + esc(currentLanIp()) + ' / ' + esc(currentLanMask()) + '</span>'],
        ['WAN 位址', '<span class="mono">' + esc(online ? (state.wan.ipaddr || '—') : '未連線') + '</span>'],
        ['服務狀態', serviceSummary()]
      ]) + '</div></div>' +
      '</div>';

    html += '<div class="grid cols-2" style="margin-top:16px">' +
      '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('wifi') + '無線電台</h3><p class="card-sub">2.4 GHz + 5 GHz</p></div><button class="btn btn-sm btn-ghost" data-action="navigate" data-page="wifi">管理 ' + icon('arrow') + '</button></div>' +
      '<div class="card-body">' +
      '<div class="wifi-row"><div class="wifi-band-icon">' + icon('wifi') + '</div><div class="wifi-meta"><strong>' + esc(wifi24.ssid || '—') + '</strong><span>2.4 GHz · 頻道 ' + esc(wifi24.channel === '0' || !wifi24.channel ? '自動' : wifi24.channel) + ' · ' + (wifi24.enabled ? '已啟用' : '未啟用') + '</span></div><span class="badge cyan">' + esc(sec24.enabled ? (sec24.type || 'WPA2') : 'OPEN') + '</span></div>' +
      '<div class="wifi-row"><div class="wifi-band-icon five">' + icon('wifi') + '</div><div class="wifi-meta"><strong>' + esc(wifi5.ssid || '—') + '</strong><span>5 GHz · 頻道 ' + esc(wifi5.channel === '0' || !wifi5.channel ? '自動' : wifi5.channel) + ' · ' + (wifi5.enabled ? '已啟用' : '未啟用') + '</span></div><span class="badge violet">' + esc(sec5.enabled ? (sec5.type || 'WPA2') : 'OPEN') + '</span></div>' +
      '<div class="wifi-row"><div class="wifi-band-icon" style="opacity:.55">' + icon('lock') + '</div><div class="wifi-meta"><strong>' + esc((state.wifi.g24.radio || {}).ssid || '訪客網路') + '</strong><span>訪客網路 2.4G · ' + ((state.wifi.g24.radio || {}).enabled ? '已啟用' : '未啟用') + '</span></div><span class="badge ' + ((state.wifi.g24.radio || {}).enabled ? 'green' : 'gray') + '">' + ((state.wifi.g24.radio || {}).enabled ? 'ON' : 'OFF') + '</span></div>' +
      '</div></div>' +
      '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('bell') + '最近活動</h3><p class="card-sub">本機控制台事件紀錄</p></div><button class="btn btn-sm btn-ghost" data-action="navigate" data-page="system">系統資訊 ' + icon('arrow') + '</button></div>' +
      '<div class="card-body"><div class="activity-list">' +
      (events.length ? events.map(function (e) {
        var cls = e.tone === 'ok' ? 'green' : e.tone === 'warn' ? 'amber' : e.tone === 'violet' ? 'violet' : '';
        return '<div class="activity-item"><span class="activity-dot ' + cls + '"></span><div class="activity-main"><p>' + esc(e.text) + '</p><span>' + esc(e.time) + '</span></div></div>';
      }).join('') : '<div class="activity-item"><span class="activity-dot"></span><div class="activity-main"><p>尚無事件紀錄</p><span>操作設定後會顯示在這裡</span></div></div>') +
      '</div></div></div>' +
      '</div>';

    html += '<div class="card" style="margin-top:16px"><div class="card-head"><div><h3 class="card-title">' + icon('zap') + '快速操作</h3><p class="card-sub">常用管理動作</p></div></div>' +
      '<div class="card-body"><div class="quick-grid">' +
      '<button class="quick-btn" data-action="navigate" data-page="mode">' + icon('sliders') + '<span>運作模式</span></button>' +
      '<button class="quick-btn" data-action="navigate" data-page="clients">' + icon('users') + '<span>連線裝置</span></button>' +
      '<button class="quick-btn" data-action="navigate" data-page="wifi">' + icon('wifi') + '<span>Wi-Fi 設定</span></button>' +
      '<button class="quick-btn" data-action="navigate" data-page="webfilter">' + icon('shield') + '<span>網站過濾</span></button>' +
      '<button class="quick-btn" data-action="navigate" data-page="tools">' + icon('terminal') + '<span>診斷工具</span></button>' +
      '<button class="quick-btn" data-action="navigate" data-page="system">' + icon('cpu') + '<span>系統資訊</span></button>' +
      '<button class="quick-btn" data-action="refresh">' + icon('refresh') + '<span>重新整理</span></button>' +
      '</div></div></div>';

    html += '</div>';
    return html;
  }

  function initTrafficChart() {
    var canvas = document.getElementById('trafficChart');
    if (!canvas) return;
    drawTrafficChart();
  }

  function drawTrafficChart() {
    var canvas = document.getElementById('trafficChart');
    if (!canvas) return;
    var wrap = canvas.parentElement;
    var w = wrap ? Math.max(320, wrap.clientWidth) : 640;
    var h = 220;
    var dpr = window.devicePixelRatio || 1;
    canvas.width = Math.round(w * dpr);
    canvas.height = Math.round(h * dpr);
    canvas.style.width = w + 'px';
    canvas.style.height = h + 'px';
    var ctx = canvas.getContext('2d');
    if (!ctx) return;
    ctx.setTransform(dpr, 0, 0, dpr, 0, 0);
    ctx.clearRect(0, 0, w, h);
    var hist = state.traffic.slice(-36);
    if (hist.length < 2) {
      hist = [];
      for (var k = 0; k < 36; k++) hist.push({ down: 0, up: 0 });
    }
    var max = 1;
    hist.forEach(function (p) { max = Math.max(max, p.down, p.up); });
    max = max * 1.25;
    var padL = 12, padR = 12, padT = 16, padB = 22;
    var cw = w - padL - padR, ch = h - padT - padB;
    ctx.strokeStyle = 'rgba(148,163,184,0.12)';
    ctx.lineWidth = 1;
    for (var g = 0; g <= 3; g++) {
      var yy = padT + ch * g / 3;
      ctx.beginPath(); ctx.moveTo(padL, yy); ctx.lineTo(w - padR, yy); ctx.stroke();
    }
    function line(key, color, fill) {
      ctx.beginPath();
      hist.forEach(function (p, i) {
        var x = padL + cw * i / (hist.length - 1);
        var y = padT + ch - Math.min(1, (Number(p[key]) || 0) / max) * ch;
        if (i === 0) ctx.moveTo(x, y); else ctx.lineTo(x, y);
      });
      ctx.strokeStyle = color;
      ctx.lineWidth = 2;
      ctx.stroke();
      if (fill) {
        ctx.lineTo(padL + cw, padT + ch);
        ctx.lineTo(padL, padT + ch);
        ctx.closePath();
        var grad = ctx.createLinearGradient(0, padT, 0, padT + ch);
        grad.addColorStop(0, fill);
        grad.addColorStop(1, 'rgba(0,0,0,0)');
        ctx.fillStyle = grad;
        ctx.fill();
      }
    }
    line('down', '#38bdf8', 'rgba(56,189,248,0.20)');
    line('up', '#a78bfa', 'rgba(167,139,250,0.14)');
    ctx.fillStyle = 'rgba(148,163,184,0.65)';
    ctx.font = '11px system-ui, sans-serif';
    ctx.fillText('峰值 ' + fmtRate(max / 1.25), padL, padT - 4);
  }

  function updateDashboardLive() {
    if (state.page !== 'dashboard') return;
    var online = wanIsOnline();
    var rateDown = document.getElementById('rateDown');
    var rateUp = document.getElementById('rateUp');
    if (rateDown) rateDown.textContent = fmtRate(state.rates.down);
    if (rateUp) rateUp.textContent = fmtRate(state.rates.up);
    var cpu = cpuLoadPct();
    var mem = memoryUsedPct();
    var e;
    if ((e = document.getElementById('statCpuValue'))) e.textContent = cpu + '%';
    if ((e = document.getElementById('gaugeCpu'))) { e.style.setProperty('--p', cpu); e.querySelector('span').textContent = cpu + '%'; }
    if ((e = document.getElementById('gaugeRam'))) { e.style.setProperty('--p', mem); e.querySelector('span').textContent = mem + '%'; }
    if ((e = document.getElementById('gaugeRamText'))) e.textContent = mem + '%';
    if ((e = document.getElementById('statUptimeValue'))) e.textContent = fmtUptime(uptimeSec());
    if ((e = document.getElementById('statWanMeta'))) e.textContent = online ? ('WAN IP ' + (state.wan.ipaddr || state.wan.gateway || '已取得')) : 'WAN 尚未連線';
    if ((e = document.getElementById('statRamMeta'))) e.textContent = '記憶體使用 ' + mem + '% · 48 MB';
    drawTrafficChart();
  }

  /* ================= Clients ================= */
  function clientFiltered() {
    var f = state.filters.clients;
    var q = (state.filters.search || '').toLowerCase();
    return state.clients.filter(function (c) {
      if (f === 'wired' && c.type === 'LAN') { /* keep */ }
      if (f === 'wired' && c.type !== 'LAN') return false;
      if (f === 'wifi' && c.type === 'LAN') return false;
      if (f === 'blocked' && !state.macfilters.list.some(function (m) { return m.mac.toLowerCase() === c.mac.toLowerCase(); })) return false;
      if (!q) return true;
      return [c.deviceName, c.nickname, c.ip, c.mac, c.band, c.type].join(' ').toLowerCase().indexOf(q) >= 0;
    });
  }
  function clientIcon(c) {
    var n = ((c.deviceName || '') + ' ' + (c.nickname || '')).toLowerCase();
    if (/tv|ps5|playstation|xbox|switch/.test(n)) return 'tv';
    if (/phone|iphone|galaxy|android|ipad|tablet/.test(n)) return 'phone';
    if (/desktop|workstation|laptop|macbook|pc/.test(n)) return 'monitor';
    return 'laptop';
  }
  function clientConn(c) {
    if (c.type === 'LAN') return '有線';
    if (c.band) return String(c.band).replace('GHz', ' GHz');
    return c.type || 'Wi-Fi';
  }
  function clientSignal(c) {
    if (/^-\d+$/.test(c.rssi)) return c.rssi + ' dBm';
    if (c.signal) return c.signal;
    return '—';
  }
  async function loadTraffic() {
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

  function renderClientRow(c, cidx) {
    var blocked = state.macfilters.list.some(function (m) { return m.mac.toLowerCase() === c.mac.toLowerCase(); });
    var macKey = String(c.mac || '').toLowerCase();
    var rem = blockRemaining(macKey);
    var netBlocked = rem > 0 && state.blocks && state.blocks[macKey];
    var badges = '';
    if (blocked) badges += ' \u00b7 <span class="badge amber">MAC \u5c01\u9396\u4e2d</span>';
    if (netBlocked) badges += ' \u00b7 <span class="badge red">\u4e0a\u7db2\u5c01\u9396\u4e2d</span>';
    if (scheduleActiveFor(macKey)) badges += ' · <span class="badge violet">排程封鎖中</span>';
    var blockAction = '';
    if (netBlocked) {
      blockAction = '<span class="badge amber"><span data-block-remaining="' + esc(macKey) + '">\u5269\u9918 ' + fmtBlockCountdown(rem) + '</span></span>' +
        '<button class="btn btn-sm btn-ghost" data-action="unblock-client" data-index="' + cidx + '">\u89e3\u9664\u5c01\u9396</button>';
    } else {
      blockAction = '<button class="btn btn-sm btn-ghost" data-action="block-client" data-index="' + cidx + '">\u66ab\u6642\u5c01\u9396</button>';
    }
    var scheduleBtn = '<button class="btn btn-sm btn-ghost" data-action="schedule-client" data-index="' + cidx + '">' + icon('clock') + '排程</button>';
    return '<tr><td><div style="display:flex;align-items:center;gap:10px"><div class="wifi-band-icon">' + icon(clientIcon(c)) + '</div><div><strong>' + esc(c.nickname || c.deviceName || c.mac) + '</strong><div style="color:var(--muted,#94a3b8);font-size:12px">' + esc(c.deviceName || '\u672a\u77e5\u88dd\u7f6e') + badges + '</div></div></div></td>' +
      '<td class="mono">' + esc(c.ip || '\u2014') + '</td><td class="mono">' + esc(c.mac) + '</td><td>' + esc(clientConn(c)) + '</td><td>' + esc(clientSignal(c)) + '</td><td class="mono">' + esc(c.reserveIP || '\u2014') + '</td>' +
      '<td style="text-align:right"><div style="display:inline-flex;align-items:center;gap:6px;flex-wrap:wrap;justify-content:flex-end">' + blockAction + scheduleBtn +
      '<button class="btn btn-sm btn-ghost" data-action="edit-client" data-index="' + cidx + '">' + icon('save') + '\u7de8\u8f2f</button></div></td></tr>';
  }

  function updateClientsTable() {
    var body = document.getElementById('clientsBody');
    if (!body) return;
    var list = clientFiltered();
    body.innerHTML = list.length ? list.map(function (c) {
      return renderClientRow(c, state.clients.indexOf(c));
    }).join('') : '<tr><td colspan="7" style="text-align:center;padding:30px;color:var(--muted,#94a3b8)">\u6c92\u6709\u7b26\u5408\u7684\u88dd\u7f6e</td></tr>';
  }

  function renderClients() {
    var list = clientFiltered();
    var html = '<div class="page">';
    html += pageHead('\u9023\u7dda\u88dd\u7f6e', '\u8def\u7531\u5668\u770b\u5230\u7684\u7528\u6236\u7aef\u6e05\u55ae\uff0c\u53ef\u8a2d\u5b9a\u986f\u793a\u540d\u7a31\u8207\u975c\u614b IP \u4fdd\u7559', '<button class="btn" data-action="refresh">' + icon('refresh') + '\u91cd\u65b0\u6574\u7406</button>');
    html += '<div class="card traffic-card"><div class="card-head"><div><h3 class="card-title">' + icon('activity') + '\u88dd\u7f6e\u6d41\u91cf\u76e3\u63a7</h3><p class="card-sub">\u6bcf\u53f0\u7528\u6236\u7aef\u7684\u5373\u6642\u4e0a\u50b3\uff0f\u4e0b\u8f09\u901f\u7387\u3001\u672c\u6b21\u7d2f\u8a08\u6d41\u91cf\u8207\u8da8\u52e2</p></div>' +
      '<div class="card-actions"><button class="btn btn-sm" data-action="reset-traffic">\u91cd\u8a2d\u7d2f\u8a08</button></div></div>' +
      '<div class="card-body"><div class="table-wrap"><table class="table traffic-table"><thead><tr><th>\u88dd\u7f6e</th><th>\u4e0a\u50b3\u901f\u7387</th><th>\u4e0b\u8f09\u901f\u7387</th><th>\u672c\u6b21\u7d2f\u8a08\uff08\u4e0a\u50b3\uff0f\u4e0b\u8f09\uff09</th><th>\u8da8\u52e2\uff08<span style="color:#67e8f9">\u4e0b\u8f09</span>\uff0f<span style="color:#86efac">\u4e0a\u50b3</span>\uff09</th></tr></thead><tbody id="trafficBody"><tr><td colspan="5" class="traffic-empty">\u7b49\u5f85\u7b2c\u4e00\u6b21\u53d6\u6a23\u2026</td></tr></tbody></table></div><p class="traffic-hint" id="trafficMeta">\u4ee5 conntrack \u9023\u7dda\u8a08\u6578\u4f30\u7b97\uff0c\u7d04\u6bcf 2 \u79d2\u66f4\u65b0\uff1b\u6975\u77ed\u9023\u7dda\u53ef\u80fd\u6f0f\u8a08\u3002</p></div></div>';
    html += '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('users') + '\u7528\u6236\u7aef\u6e05\u55ae</h3><p class="card-sub">\u5171 ' + state.clients.length + ' \u53f0 \u00b7 \u76ee\u524d\u986f\u793a ' + list.length + ' \u53f0</p></div>' +
      '<div class="card-actions"><div class="input-wrap"><span class="input-icon">' + icon('search') + '</span><input class="input" id="clientSearch" placeholder="\u641c\u5c0b\u540d\u7a31\u3001IP \u6216 MAC" value="' + esc(state.filters.search) + '"></div></div></div>' +
      '<div class="card-body"><div class="chips" style="margin-bottom:14px">' +
      ['all', 'wired', 'wifi'].map(function (f) {
        var label = { all: '\u5168\u90e8', wired: '\u6709\u7dda', wifi: 'Wi-Fi' }[f];
        return '<button class="chip ' + (state.filters.clients === f ? 'active' : '') + '" data-action="filter-clients" data-filter="' + f + '">' + label + '</button>';
      }).join('') +
      '</div>' +
      '<div class="table-wrap"><table class="table"><thead><tr><th>\u88dd\u7f6e</th><th>IP \u4f4d\u5740</th><th>MAC \u4f4d\u5740</th><th>\u9023\u7dda</th><th>\u8a0a\u865f</th><th>\u4fdd\u7559 IP</th><th style="text-align:right">\u64cd\u4f5c</th></tr></thead><tbody id="clientsBody">' +
      (list.length ? list.map(function (c) {
        return renderClientRow(c, state.clients.indexOf(c));
      }).join('') : '<tr><td colspan="7" style="text-align:center;padding:30px;color:var(--muted,#94a3b8)">\u6c92\u6709\u7b26\u5408\u7684\u88dd\u7f6e</td></tr>') +
      '</tbody></table></div></div></div>';
    html += scheduleCardHtml();
    html += '</div>';
    return html;
  }

  /* ================= Internet ================= */
  function renderInternet() {
    var w = state.wan;
    var type = state.selectedWanType;
    var online = wanIsOnline();
    var actualKind = wanActualKind();
    var html = '<div class="page">';
    html += pageHead('網際網路', '設定 WAN 連線方式；DIR-822 目前以 WAN-1 介面連線（WAN 未連線時不影響 LAN 管理）', '<button class="btn" data-action="refresh">' + icon('refresh') + '重新整理</button>');
    html += (online ? '' : '<div class="banner warn">目前 WAN 狀態：未連線（' + esc(state.internetStatus || state.wanStatus || 'DISCONNECTED') + '）。若 DIR-822 接在主路由器後方，請改用 LAN 管理位址，或將 WAN 接上上游網路。') + '</div>';
    if (actualKind === 'static') html += '<div class="banner warn">目前 WAN 使用固定 IP（Static），由上游固定指派，無法透過重新連線更換外網 IP；此功能僅支援 DHCP 與 PPPoE。</div>';
    html += '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('globe') + 'WAN 連線設定</h3><p class="card-sub">WAN 實體介面 ETH-3 · MAC ' + esc(w.mac || '—') + '</p></div>' +
      '<span class="badge ' + (online ? 'green' : 'amber') + '">' + (online ? '已連線' : '未連線') + '</span></div><div class="card-body">' +
      '<div class="segmented" style="margin-bottom:18px">' +
      ['dhcp', 'pppoe', 'static'].map(function (t) {
        var label = { dhcp: 'DHCP 自動取得', pppoe: 'PPPoE 撥號', static: '固定 IP' }[t];
        return '<button class="seg-btn ' + (type === t ? 'active' : '') + '" data-action="wan-type" data-type="' + t + '">' + label + '</button>';
      }).join('') + '</div>' +
      '<div class="field" style="max-width:420px;margin-bottom:16px"><label>MAC Clone（複製 PC MAC）</label>' + switchHtml(!!w.macCloneEnable, 'wan.macCloneEnable') + '</div>';
    if (type === 'dhcp') {
      html += '<div class="form-grid"><div class="field"><label>主機名稱 (Hostname)</label><input data-model="wan.hostname" value="' + esc(w.hostname) + '"></div>' +
        '<div class="field"><label>MTU</label><input type="number" data-model="wan.mtu" value="' + esc(w.mtu || '1500') + '"></div>' +
        '<div class="field"><label>主要 DNS（選填）</label><input data-model="wan.dns1" value="' + esc(w.dns1) + '" placeholder="自動取得"></div>' +
        '<div class="field"><label>次要 DNS（選填）</label><input data-model="wan.dns2" value="' + esc(w.dns2) + '" placeholder="自動取得"></div></div>';
    } else if (type === 'static') {
      html += '<div class="form-grid"><div class="field"><label>IP 位址</label><input data-model="wan.ipaddr" value="' + esc(w.ipaddr && w.ipaddr !== '0.0.0.0' ? w.ipaddr : '') + '" placeholder="例如 192.168.1.50"></div>' +
        '<div class="field"><label>子網路遮罩</label><input data-model="wan.mask" value="' + esc(w.mask && w.mask !== '0.0.0.0' ? w.mask : '') + '" placeholder="255.255.255.0"></div>' +
        '<div class="field"><label>預設閘道</label><input data-model="wan.gateway" value="' + esc(w.gateway && w.gateway !== '0.0.0.0' ? w.gateway : '') + '"></div>' +
        '<div class="field"><label>MTU</label><input type="number" data-model="wan.mtu" value="' + esc(w.mtu || '1500') + '"></div>' +
        '<div class="field"><label>主要 DNS</label><input data-model="wan.dns1" value="' + esc(w.dns1) + '"></div>' +
        '<div class="field"><label>次要 DNS</label><input data-model="wan.dns2" value="' + esc(w.dns2) + '"></div></div>';
    } else {
      html += '<div class="form-grid"><div class="field"><label>PPPoE 使用者名稱</label><input data-model="wan.username" value="' + esc(w.username) + '" autocomplete="off"></div>' +
        '<div class="field"><label>PPPoE 密碼</label><div class="input-wrap"><input type="password" data-model="wan.password" value="' + esc(w.password) + '" autocomplete="new-password"><button class="input-action" type="button" data-action="reveal-input">' + icon('eye') + '</button></div></div>' +
        '<div class="field"><label>服務名稱（選填）</label><input data-model="wan.serviceName" value="' + esc(w.serviceName) + '"></div>' +
        '<div class="field"><label>MTU</label><input type="number" data-model="wan.mtu" value="' + esc(w.mtu || '1492') + '"></div>' +
        '<div class="field"><label>閒置自動斷線（秒，0=不自動斷線）</label><input type="number" data-model="wan.maxIdleTime" value="' + esc(w.maxIdleTime || '0') + '"></div>' +
        '<div class="field"><label>自動重新連線</label>' + switchHtml(w.autoReconnect, 'wan.autoReconnect') + '</div>' +
        '<div class="field"><label>主要 DNS（選填）</label><input data-model="wan.dns1" value="' + esc(w.dns1) + '"></div>' +
        '<div class="field"><label>次要 DNS（選填）</label><input data-model="wan.dns2" value="' + esc(w.dns2) + '"></div></div>';
    }
    html += '<p class="traffic-hint" style="margin-top:16px">「強制更換外網 IP」會依路由器目前已套用的 WAN 類型（' + esc(wanKindLabel(actualKind)) + '）重新連線；' + (actualKind === 'static' ? '固定 IP 無法更換。' : '僅 PPPoE／DHCP 可用，WAN 會短暫中斷。') + '</p>';
    html += '<div class="card-actions" style="margin-top:12px"><button class="btn btn-primary" data-action="save-internet">' + icon('save') + '儲存 WAN 設定</button>' +
      (actualKind === 'static'
        ? '<button class="btn btn-ghost" disabled title="固定 IP 無法透過重新連線更換">' + icon('lock') + '固定 IP 不支援更換外網 IP</button>'
        : '<button class="btn btn-ghost" data-action="change-wan-ip">' + icon('refresh') + '強制更換外網 IP</button>') + '</div></div></div>';
    html += '<div class="grid cols-2" style="margin-top:16px"><div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('info') + '連線狀態</h3></div></div><div class="card-body">' +
      infoRows([
        ['WAN 狀態', esc(state.wanStatus || '未知')],
        ['Internet 狀態', esc(state.internetStatus || '未知')],
        ['實際 WAN 類型', esc(w.type || 'DHCP') + '（' + esc(wanKindLabel(actualKind)) + '）'],
        ['WAN MAC', '<span class="mono">' + esc(w.mac || '—') + '</span>'],
        ['目前 WAN IP', '<span class="mono">' + esc(w.ipaddr && w.ipaddr !== '0.0.0.0' ? w.ipaddr : '未取得') + '</span>'],
        ['閘道', '<span class="mono">' + esc(w.gateway && w.gateway !== '0.0.0.0' ? w.gateway : '—') + '</span>']
      ]) + '</div></div>' +
      '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('info') + '說明</h3></div></div><div class="card-body" style="color:var(--muted,#94a3b8);line-height:1.8">' +
      '<p>此 DIR-822 目前為 ' + esc(modeLabel()) + '，管理位址為 ' + esc(currentLanIp()) + (isBridgeMode() ? '（橋接時 WAN 埠作為上游埠，由上游路由器提供閘道與 DHCP）' : '；WAN-1 實體介面為 ETH-3') + '。</p>' +
      '<p>WAN 設定儲存後可能會短暫重新連線，但不會影響 LAN 管理介面。若切換為固定 IP 或 PPPoE，請確認上游線路與帳密正確。</p>' +
      '<p>「強制更換外網 IP」：PPPoE 會中斷後重新撥號；DHCP 會重新啟動 WAN 取得租約；固定 IP 不支援。ISP 可能仍分配相同 IP，WAN 重新連線時會短暫中斷但通常不影響 LAN 管理。</p></div></div></div>';
    html += '</div>';
    return html;
  }

  /* ================= Wi-Fi ================= */
  function channelOptions(band, selected) {
    var chans = band === '5' ? [0, 36, 40, 44, 48, 149, 153, 157, 161, 165] : [0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11];
    return chans.map(function (c) {
      var label = c === 0 ? '自動' : String(c);
      var value = c === 0 ? '0' : String(c);
      var sel = String(selected) === String(c) || (c === 0 && (!selected || selected === '0' || selected === 'Auto'));
      return '<option value="' + value + '" ' + (sel ? 'selected' : '') + '>' + label + '</option>';
    }).join('');
  }
  function widthOptions(band, selected) {
    var opts = band === '5' ? [['0', 'Auto 20/40 MHz'], ['1', 'Auto 20/40/80 MHz']] : [['20', '20 MHz'], ['0', 'Auto 20/40 MHz']];
    var hasSel = opts.some(function (o) { return String(o[0]) === String(selected); });
    return opts.map(function (o) {
      return '<option value="' + o[0] + '" ' + (String(o[0]) === String(selected) || (!hasSel && o[0] === '0') ? 'selected' : '') + '>' + o[1] + '</option>';
    }).join('');
  }
  function modeOptions(band, selected) {
    var opts = band === '5' ? ['802.11a', '802.11n', '802.11an', '802.11ac', '802.11nac', '802.11anac'] : ['802.11b', '802.11g', '802.11n', '802.11bgn', '802.11gn'];
    if (selected && opts.indexOf(selected) < 0) opts.unshift(selected);
    return opts.map(function (m) { return '<option value="' + esc(m) + '" ' + (m === selected ? 'selected' : '') + '>' + esc(m) + '</option>'; }).join('');
  }
  function securityOptions(selected) {
    var opts = [['WPA2-PSK|AES', 'WPA2-PSK / AES（建議）'], ['WPAORWPA2-PSK|TKIPORAES', 'WPA / WPA2-PSK 混合'], ['WPAORWPA2-PSK|AES', 'WPA / WPA2-PSK 相容 AES'], ['NONE|', '開放（無密碼）']];
    return opts.map(function (o) { return '<option value="' + o[0] + '" ' + (o[0] === selected ? 'selected' : '') + '>' + o[1] + '</option>'; }).join('');
  }
  function radioCard(key, title, sub, band, isGuest) {
    var r = state.wifi[key].radio || {};
    var s = state.wifi[key].sec || {};
    var prefix = 'wifi.' + key + '.';
    var html = '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('wifi') + esc(title) + '</h3><p class="card-sub">' + esc(sub) + '</p></div>' +
      '<div style="display:flex;align-items:center;gap:10px"><span class="badge ' + (r.enabled ? 'green' : 'gray') + '">' + (r.enabled ? '啟用中' : '已停用') + '</span>' + switchHtml(!!r.enabled, prefix + 'radio.enabled') + '</div></div>' +
      '<div class="card-body"><div class="form-grid">' +
      '<div class="field span-2"><label>網路名稱 SSID</label><input data-model="' + prefix + 'radio.ssid" value="' + esc(r.ssid || '') + '" maxlength="32"></div>' +
      '<div class="field"><label>無線模式</label><select data-model="' + prefix + 'radio.mode">' + modeOptions(band, r.mode || (band === '5' ? '802.11anac' : '802.11bgn')) + '</select></div>' +
      '<div class="field"><label>頻道</label><select data-model="' + prefix + 'radio.channel">' + channelOptions(band, r.channel) + '</select></div>' +
      '<div class="field"><label>頻寬</label><select data-model="' + prefix + 'radio.width">' + widthOptions(band, r.width) + '</select></div>' +
      '<div class="field"><label>傳輸功率 (%)</label><input type="number" min="1" max="100" data-model="' + prefix + 'radio.txpower" value="' + esc(r.txpower || '100') + '"></div>' +
      '<div class="field"><label>安全模式</label><select data-model="' + prefix + 'sec.option">' + securityOptions(s.option || 'WPA2-PSK|AES') + '</select></div>' +
      '<div class="field"><label>密碼 / Passphrase</label><div class="input-wrap"><input type="password" data-model="' + prefix + 'sec.key" value="' + esc(s.key || '') + '" maxlength="63" autocomplete="new-password"><button class="input-action" type="button" data-action="reveal-input">' + icon('eye') + '</button></div></div>' +
      '<div class="field"><label>廣播 SSID</label>' + switchHtml(r.broadcast !== false, prefix + 'radio.broadcast') + '</div>' +
      (band === '24' ? '<div class="field"><label>20/40 MHz 共存</label>' + switchHtml(!!r.coexistence, prefix + 'radio.coexistence') + '</div>' : '') +
      '</div>' +
      '<div class="card-actions" style="margin-top:18px"><button class="btn btn-primary" data-action="save-wifi" data-key="' + key + '">' + icon('save') + '儲存並套用</button>' +
      (!isGuest ? '<button class="btn btn-ghost" data-action="wifi-restart">' + icon('refresh') + '重新啟動 Wi-Fi</button>' : '') + '</div>' +
      (isGuest ? '<div class="banner violet" style="margin-top:16px">訪客網路設定可能需要重新開機後才會完全套用；訪客用戶端會使用獨立網段（預設 192.168.7.x）。</div>' : '') +
      '</div></div>';
    return html;
  }
  /* ================= WPS quick pairing ================= */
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

  function wifiQrEscape(s) {
    return String(s == null ? '' : s).replace(/([\\;,":])/g, '\\$1');
  }
  function wifiQrPayload(radio, sec) {
    var r = radio || {}, s = sec || {};
    var ssid = String(r.ssid || '');
    if (!ssid) return '';
    var type = String(s.type || '').toUpperCase();
    var open = !s.enabled || type === 'NONE' || type === 'OPEN';
    if (open) return 'WIFI:T:nopass;S:' + wifiQrEscape(ssid) + ';;';
    var key = String(s.key || '');
    if (!key) return '';
    return 'WIFI:T:WPA;S:' + wifiQrEscape(ssid) + ';P:' + wifiQrEscape(key) + ';;';
  }
  function wifiQrSvg(payload) {
    if (!payload || typeof qrcode !== 'function') return '';
    try {
      var qr = qrcode(0, 'M');
      qr.addData(payload);
      qr.make();
      return qr.createSvgTag({ cellSize: 8, margin: 32, scalable: true });
    } catch (e) {
      return '';
    }
  }
  function wifiQrPanel(key, title, sub) {
    var w = state.wifi[key] || {};
    var r = w.radio || {}, s = w.sec || {};
    var enabled = !!r.enabled;
    var ssid = String(r.ssid || '');
    var type = String(s.type || '').toUpperCase();
    var open = !s.enabled || type === 'NONE' || type === 'OPEN';
    var payload = enabled ? wifiQrPayload(r, s) : '';
    var svg = payload ? wifiQrSvg(payload) : '';
    var badge = !enabled ? '<span class="badge gray">已停用</span>' : (open ? '<span class="badge amber">開放網路</span>' : '<span class="badge green">WPA2 加密</span>');
    var note = '';
    if (!enabled) note = '此頻段目前未啟用';
    else if (!ssid) note = '尚未設定 SSID';
    else if (!open && !s.key) note = '尚未設定 Wi-Fi 密碼';
    else if (!svg) note = '無法產生 QR Code';
    return '<div class="wifi-qr-panel" data-wifi-qr="' + esc(key) + '">' +
      '<div class="wifi-qr-meta"><span class="badge cyan">' + esc(title) + '</span>' + badge + '</div>' +
      '<div class="wifi-qr-code">' + (svg || '<div class="wifi-qr-empty">' + esc(note || '無法產生 QR Code') + '</div>') + '</div>' +
      '<strong class="wifi-qr-ssid">' + esc(ssid || '未設定 SSID') + '</strong>' +
      '<span class="card-sub">' + esc(sub) + '</span>' +
      '</div>';
  }
  function renderWifiQrCard() {
    return '<div class="card wifi-qr-card" style="margin-bottom:16px"><div class="card-head"><div><h3 class="card-title">' + icon('qr') + 'Wi-Fi 掃碼連線</h3><p class="card-sub">手機相機或 Google Lens 掃描 QR Code 即可連線，不需要輸入密碼</p></div><span class="badge green">免輸入密碼</span></div>' +
      '<div class="card-body"><div class="wifi-qr-grid">' +
      wifiQrPanel('r5', '5 GHz', '建議優先使用，速度較快') +
      wifiQrPanel('r24', '2.4 GHz', '距離較遠或穿牆時使用') +
      '</div><div class="banner warn" style="margin-top:16px">QR Code 內含目前 Wi-Fi 密碼；更換 SSID 或密碼後會自動更新。請勿將畫面公開分享。</div></div></div>';
  }

  function renderWifi() {
    var html = '<div class="page">';
    html += pageHead('Wi-Fi 設定', '編輯 2.4 GHz / 5 GHz 無線電台與訪客網路；儲存後密碼會以 AES 加密傳送', '<button class="btn" data-action="refresh">' + icon('refresh') + '重新整理</button>');
    html += renderWifiQrCard();
    html += '<div class="card" style="margin-bottom:16px"><div class="card-head"><div><h3 class="card-title">' + icon('wifi') + 'WPS 快速配對</h3><p class="card-sub">讓支援 WPS 按鈕配對（PBC）的裝置在約 2 分鐘內免輸入 Wi-Fi 密碼完成連線</p></div><span class="badge cyan">免密碼配對</span></div>' +
      '<div class="card-body"><div class="banner violet">按下「開始 WPS 配對」後，路由器會開啟約 2 分鐘的配對視窗。請在裝置上選擇 WPS 按鈕／WPS 連線；主 Wi-Fi 仍維持 WPA2 加密，密碼不會改變。配對期間請留在裝置旁，避免讓附近不明裝置趁機配對。</div>' +
      '<div class="card-actions" style="margin-top:16px"><button class="btn btn-primary" data-action="wps-pair">' + icon('wifi') + '開始 WPS 配對</button><span class="card-sub" style="margin-left:4px">僅使用按鈕配對（PBC），不使用 WPS PIN。</span></div></div></div>';
    html += '<div class="grid cols-2">' + radioCard('r24', '2.4 GHz 無線電台', '802.11bgn · 長距離覆蓋', '24', false) + radioCard('r5', '5 GHz 無線電台', '802.11anac · 高速傳輸', '5', false) + '</div>';
    html += '<div style="margin-top:16px">' + '<div class="grid cols-2">' + radioCard('g24', '訪客網路 · 2.4 GHz', '隔離訪客用的 2.4 GHz 網路', '24', true) + radioCard('g5', '訪客網路 · 5 GHz', '隔離訪客用的 5 GHz 網路', '5', true) + '</div></div>';
    html += '<div class="banner" style="margin-top:16px">提示：更換 Wi-Fi 密碼或 SSID 後，已連線的無線裝置會中斷，需要重新連線；有線 LAN 管理不受影響。若忘記密碼，可透過有線或 root telnet 救援。</div>';
    html += '</div>';
    return html;
  }

  /* ================= LAN / DHCP ================= */
  function leaseRows() {
    var out = [];
    state.clients.forEach(function (c) {
      if (c.reserveIP) out.push(c);
    });
    return out;
  }
  function renderLan() {
    var net = state.network;
    var rl = state.routerLan;
    var leases = leaseRows();
    var bridge = isBridgeMode();
    var dis = bridge ? ' disabled' : '';
    var ipVal = bridge ? currentLanIp() : (net.ip || rl.ip || currentLanIp());
    var maskVal = bridge ? currentLanMask() : (net.mask || rl.mask || currentLanMask());
    var html = '<div class="page">';
    html += pageHead('LAN 與 DHCP', bridge ? '橋接 / AP 模式下由上游路由器提供 DHCP 與閘道；本頁設定為唯讀' : '設定路由器 LAN 位址與 DHCP 伺服器；變更 LAN IP 可能導致管理連線中斷', '<button class="btn" data-action="refresh">' + icon('refresh') + '重新整理</button>');
    if (bridge) {
      html += '<div class="banner violet"><strong>目前為橋接 / AP 模式：</strong>LAN 與 DHCP 設定為唯讀。管理位址 <span class="mono">' + esc(currentLanIp()) + ' / ' + esc(currentLanMask()) + '</span>；USB / LAN 復原別名 <span class="mono">' + esc(currentRecoveryIp()) + '</span>。如需修改 LAN IP 或 DHCP，請先至 <button class="btn btn-sm btn-primary" data-action="navigate" data-page="mode">運作模式</button> 切換回路由器模式（會重新開機）。</div>';
    }
    html += '<div class="grid cols-main">' +
      '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('network') + 'LAN 設定</h3><p class="card-sub">目前管理位址 ' + esc(ipVal) + ' / ' + esc(maskVal) + '</p></div></div><div class="card-body">' +
      '<div class="form-grid">' +
      '<div class="field"><label>LAN IP 位址</label><input data-model="network.ip" value="' + esc(ipVal) + '"' + dis + '></div>' +
      '<div class="field"><label>子網路遮罩</label><input data-model="network.mask" value="' + esc(maskVal) + '"' + dis + '></div>' +
      '<div class="field"><label>裝置名稱</label><input data-model="network.deviceName" value="' + esc(net.deviceName || '') + '"' + dis + '></div>' +
      '<div class="field"><label>本機網域（選填）</label><input data-model="network.localDomain" value="' + esc(net.localDomain || '') + '"' + dis + '></div>' +
      '<div class="field"><label>DHCP 起始 IP</label><input data-model="network.rangeStartFull" value="' + esc(bridge ? '' : (net.rangeStartFull || '')) + '" placeholder="' + (bridge ? '橋接模式不適用' : '') + '"' + dis + '></div>' +
      '<div class="field"><label>DHCP 結束 IP</label><input data-model="network.rangeEndFull" value="' + esc(bridge ? '' : (net.rangeEndFull || '')) + '" placeholder="' + (bridge ? '橋接模式不適用' : '') + '"' + dis + '></div>' +
      '<div class="field"><label>租約時間（分鐘）</label><input type="number" data-model="network.leaseTime" value="' + esc(bridge ? '' : (net.leaseTime || '10080')) + '"' + dis + '></div>' +
      '<div class="field"><label>DHCP 伺服器</label>' + switchHtml(!bridge && rl.dhcp !== false, 'routerLan.dhcp', { disabled: bridge }) + '</div>' +
      '<div class="field"><label>DNS Relay</label>' + switchHtml(!bridge && net.dnsRelay !== false, 'network.dnsRelay', { disabled: bridge }) + '</div>' +
      '<div class="field"><label>廣播（Broadcast）</label>' + switchHtml(!!net.broadcast, 'network.broadcast', { disabled: bridge }) + '</div>' +
      '</div>' +
      '<div class="card-sub" style="margin:16px 0 8px;font-weight:600">進階網路設定（SetAdvNetworkSettings）</div>' +
      '<div class="form-grid">' +
      '<div class="field"><label>UPnP</label>' + switchHtml(!!((state.advNetwork || {}).UPNP), 'advNetwork.UPNP', { disabled: bridge }) + '</div>' +
      '<div class="field"><label>Multicast IPv4</label>' + switchHtml(!!((state.advNetwork || {}).MulticastIPv4), 'advNetwork.MulticastIPv4', { disabled: bridge }) + '</div>' +
      '<div class="field"><label>Multicast IPv6</label>' + switchHtml(!!((state.advNetwork || {}).MulticastIPv6), 'advNetwork.MulticastIPv6', { disabled: bridge }) + '</div>' +
      '<div class="field"><label>WAN 連接埠速度</label><select data-model="advNetwork.WANPortSpeed"' + dis + '>' +
        ['Auto', '100Mbps', '10Mbps'].map(function (o) { return '<option value="' + o + '"' + (((state.advNetwork || {}).WANPortSpeed || 'Auto') === o ? ' selected' : '') + '>' + o + '</option>'; }).join('') +
      '</select></div>' +
      '</div>' +
      (bridge
        ? '<div class="banner" style="margin-top:16px">橋接 / AP 模式下 DHCP 與 NAT 由上游路由器處理；DIR-822 保留管理位址 <span class="mono">' + esc(currentLanIp()) + '</span> 與復原別名 <span class="mono">' + esc(currentRecoveryIp()) + '</span>。</div>'
        : '<div class="banner warn" style="margin-top:16px">變更 LAN IP 或子網路遮罩後，儲存可能會重新啟動網路服務，請先確認可用新 IP 連線。</div>') +
      '<div class="card-actions" style="margin-top:16px"><button class="btn btn-primary" data-action="save-lan"' + dis + '>' + icon('save') + (bridge ? '橋接模式唯讀' : '儲存 LAN 設定') + '</button>' +
      (bridge ? '<button class="btn" data-action="navigate" data-page="mode">' + icon('sliders') + '切換運作模式</button>' : '') + '</div>' +
      '</div></div>' +
      '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('info') + 'LAN 資訊</h3></div></div><div class="card-body">' +
      infoRows([
        ['LAN MAC', '<span class="mono">' + esc(rl.mac || '—') + '</span>'],
        ['運作模式', '<span class="badge ' + (bridge ? 'violet' : 'cyan') + '">' + esc(modeLabel()) + '</span>'],
        ['DHCP 狀態', !bridge && rl.dhcp !== false ? '<span class="badge green">啟用</span>' : '<span class="badge amber">停用（由上游提供）</span>'],
        ['DHCP 範圍', '<span class="mono">' + (bridge ? '—' : esc(net.rangeStartFull || '—') + ' – ' + esc(net.rangeEndFull || '—')) + '</span>'],
        ['租約時間', (bridge ? '—' : esc(net.leaseTime || '10080') + ' 分鐘')],
        ['復原管理位址', '<span class="mono">' + esc(currentRecoveryIp()) + '</span>'],
        ['訪客網段', '<span class="mono">' + esc((state.guestZone.ip || '192.168.7.1') + ' / ' + (state.guestZone.mask || '255.255.255.0')) + '</span>']
      ]) + '</div></div></div>';

    html += '<div class="card" style="margin-top:16px"><div class="card-head"><div><h3 class="card-title">' + icon('clock') + '靜態租約 / IP 保留</h3><p class="card-sub">' + (bridge ? '橋接模式下由上游 DHCP 管理；以下清單僅供檢視' : '透過 GetClientInfo / SetClientInfo 管理裝置的固定 IP') + '</p></div>' +
      '<button class="btn btn-sm" data-action="add-lease"' + dis + '>' + icon('plus') + '新增保留</button></div>' +
      '<div class="card-body"><div class="table-wrap"><table class="table"><thead><tr><th>裝置</th><th>MAC</th><th>保留 IP</th><th>目前 IP</th><th style="text-align:right">操作</th></tr></thead><tbody>' +
      (leases.length ? leases.map(function (c) {
        return '<tr><td><strong>' + esc(c.nickname || c.deviceName || '裝置') + '</strong></td><td class="mono">' + esc(c.mac) + '</td><td class="mono">' + esc(c.reserveIP) + '</td><td class="mono">' + esc(c.ip || '—') + '</td>' +
          '<td style="text-align:right"><button class="btn btn-sm btn-ghost" data-action="edit-client" data-index="' + state.clients.indexOf(c) + '"' + dis + '>編輯</button> <button class="btn btn-sm btn-ghost" data-action="delete-lease" data-index="' + state.clients.indexOf(c) + '"' + dis + '>' + icon('trash') + '</button></td></tr>';
      }).join('') : '<tr><td colspan="5" style="text-align:center;padding:24px;color:var(--muted,#94a3b8)">目前沒有設定靜態 IP 保留</td></tr>') +
      '</tbody></table></div></div></div></div>';
    return html;
  }

  /* ================= Port Forwarding ================= */
  function renderForwarding() {
    var html = '<div class="page">';
    html += pageHead('連接埠轉送', '將 WAN 連接埠轉送到內部裝置', '<button class="btn" data-action="refresh">' + icon('refresh') + '重新整理</button>');
    if (isBridgeMode()) html += '<div class="banner warn"><strong>橋接 / AP 模式：連接埠轉送目前不會生效。</strong> DIR-822 在此模式不執行 NAT／WAN 路由，規則只會保留；對外服務請改在上游路由器（目前為小米 AX3000T，192.168.1.1）設定連接埠轉送或 DMZ。切回路由器模式後，此頁規則才會由 DIR-822 套用。</div>';
    html += '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('arrow') + '轉送規則</h3><p class="card-sub">共 ' + state.forwarding.length + ' 條規則</p></div>' +
      '<button class="btn btn-primary btn-sm" data-action="add-forward">' + icon('plus') + '新增規則</button></div><div class="card-body"><div class="table-wrap"><table class="table"><thead><tr><th>啟用</th><th>名稱</th><th>TCP 連接埠</th><th>UDP 連接埠</th><th>內部 IP</th><th style="text-align:right">操作</th></tr></thead><tbody>' +
      (state.forwarding.length ? state.forwarding.map(function (r, i) {
        return '<tr><td>' + switchHtml(!!r.enabled, 'forwarding.' + i + '.enabled') + '</td><td><strong>' + esc(r.desc || '未命名') + '</strong></td><td class="mono">' + esc(r.tcp || '—') + '</td><td class="mono">' + esc(r.udp || '—') + '</td><td class="mono">' + esc(r.ip || '—') + '</td>' +
          '<td style="text-align:right"><button class="btn btn-sm btn-ghost" data-action="delete-forward" data-index="' + i + '">' + icon('trash') + '刪除</button></td></tr>';
      }).join('') : '<tr><td colspan="6" style="text-align:center;padding:30px;color:var(--muted,#94a3b8)">尚未設定任何連接埠轉送規則</td></tr>') +
      '</tbody></table></div>' +
      '<div class="card-actions" style="margin-top:16px"><button class="btn btn-primary" data-action="save-forwarding">' + icon('save') + '儲存規則</button></div>' +
      '</div></div></div>';
    return html;
  }

  /* ================= Firewall ================= */
  function renderFirewall() {
    var s = state.firewall.settings;
    var fw = state.firewall;
    var statusLabels = { Disable: '關閉 IPv4 防火牆', Enable_BlackList: '黑名單模式（封鎖規則）', Enable_WhiteList: '白名單模式（僅允許規則）' };
    var html = '<div class="page">';
    html += pageHead('防火牆', 'SPI、DoS 防護、ALG 與 IPv4 自訂規則', '<button class="btn" data-action="refresh">' + icon('refresh') + '重新整理</button>');
    if (isBridgeMode()) html += '<div class="banner warn"><strong>橋接 / AP 模式：防火牆目前不會生效。</strong> DIR-822 不經手 NAT／路由封包，SPI、DoS 防護、ALG 與自訂規則不會套用到橋接流量；對外防護與封鎖請由上游路由器（目前為小米 AX3000T，192.168.1.1）負責。本頁設定會保留，切回路由器模式後生效。</div>';
    html += '<div class="grid cols-main"><div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('shield') + 'IPv4 防火牆政策</h3><p class="card-sub">目前：' + esc(statusLabels[fw.status] || fw.status) + '</p></div></div><div class="card-body">' +
      '<div class="field"><label>防火牆模式</label><select data-model="firewall.status">' +
      ['Enable_BlackList', 'Enable_WhiteList', 'Disable'].map(function (v) { return '<option value="' + v + '" ' + (fw.status === v ? 'selected' : '') + '>' + statusLabels[v] + '</option>'; }).join('') +
      '</select></div>' +
      '<div class="form-grid" style="margin-top:16px">' +
      '<div class="field"><label>SPI 狀態封包檢查</label>' + switchHtml(!!s.SPIIPv4, 'firewall.settings.SPIIPv4') + '</div>' +
      '<div class="field"><label>Anti-Spoof 防護</label>' + switchHtml(!!s.AntiSpoof, 'firewall.settings.AntiSpoof') + '</div>' +
      '<div class="field"><label>ALG PPTP</label>' + switchHtml(!!s.ALGPPTP, 'firewall.settings.ALGPPTP') + '</div>' +
      '<div class="field"><label>ALG IPSec</label>' + switchHtml(!!s.ALGIPSec, 'firewall.settings.ALGIPSec') + '</div>' +
      '<div class="field"><label>ALG RTSP</label>' + switchHtml(!!s.ALGRTSP, 'firewall.settings.ALGRTSP') + '</div>' +
      '<div class="field"><label>ALG SIP</label>' + switchHtml(!!s.ALGSIP, 'firewall.settings.ALGSIP') + '</div>' +
      '</div><div class="card-actions" style="margin-top:18px"><button class="btn btn-primary" data-action="save-firewall">' + icon('save') + '儲存防火牆設定</button></div></div></div>' +
      '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('info') + '安全摘要</h3></div></div><div class="card-body">' +
      infoRows([
        ['IPv4 規則數', String(fw.rules.length)],
        ['目前模式', '<span class="badge ' + (fw.status === 'Disable' ? 'amber' : 'green') + '">' + esc(fw.status) + '</span>'],
        ['SPI', s.SPIIPv4 ? '<span class="badge green">啟用</span>' : '<span class="badge gray">停用</span>'],
        ['Anti-Spoof', s.AntiSpoof ? '<span class="badge green">啟用</span>' : '<span class="badge gray">停用</span>']
      ]) + '</div></div></div>';

    html += '<div class="card" style="margin-top:16px"><div class="card-head"><div><h3 class="card-title">' + icon('sliders') + '自訂規則</h3><p class="card-sub">新增或刪除規則後會送出完整 IPv4FirewallRule 清單</p></div>' +
      '<button class="btn btn-sm" data-action="add-firewall">' + icon('plus') + '新增規則</button></div><div class="card-body"><div class="table-wrap"><table class="table"><thead><tr><th>名稱</th><th>來源介面</th><th>來源位址</th><th>目的介面</th><th>目的位址</th><th>協定</th><th>連接埠</th><th style="text-align:right">操作</th></tr></thead><tbody>' +
      (fw.rules.length ? fw.rules.map(function (r, i) {
        return '<tr><td><strong>' + esc(r.name || '未命名') + '</strong></td><td>' + esc(r.srcInterface) + '</td><td class="mono">' + esc(r.srcStart || '—') + (r.srcEnd && r.srcEnd !== r.srcStart ? '–' + esc(r.srcEnd) : '') + '</td><td>' + esc(r.destInterface) + '</td><td class="mono">' + esc(r.destStart || '—') + (r.destEnd && r.destEnd !== r.destStart ? '–' + esc(r.destEnd) : '') + '</td><td>' + esc(r.protocol) + '</td><td class="mono">' + (r.portStart ? esc(r.portStart) + (r.portEnd && r.portEnd !== r.portStart ? '–' + esc(r.portEnd) : '') : '—') + '</td>' +
          '<td style="text-align:right"><button class="btn btn-sm btn-ghost" data-action="delete-firewall" data-index="' + i + '">' + icon('trash') + '刪除</button></td></tr>';
      }).join('') : '<tr><td colspan="8" style="text-align:center;padding:26px;color:var(--muted,#94a3b8)">目前沒有任何自訂規則</td></tr>') +
      '</tbody></table></div></div></div></div>';
    return html;
  }

  /* ================= QoS ================= */
  function renderQos() {
    var q = state.qos;
    var bridge = isBridgeMode() || !!q.bridge;
    var html = '<div class="page">';
    html += pageHead('服務品質 QoS', '設定整體上傳／下載頻寬上限、優先權與個別裝置限速', '<button class="btn" data-action="refresh">' + icon('refresh') + '重新整理</button>');
    if (bridge) html += '<div class="banner warn"><strong>橋接 / AP 模式：QoS 目前不會生效。</strong> DIR-822 在此模式僅作 L2 橋接，流量不經本機路由與 netfilter，且沒有 WAN 預設路由，因此下載／上傳限速與裝置優先權都不會套用。' + (q.enabled ? '目前已儲存「啟用」設定，切回路由器模式後會自動套用。' : '本頁設定與裝置規則會保留，切回路由器模式後自動套用。') + '</div>';
    else if (!q.active && q.enabled) html += '<div class="banner warn">QoS 已啟用，但目前套用狀態尚未就緒；請稍候重新整理。</div>';
    else if (!q.enabled) html += '<div class="banner">QoS 目前關閉，所有流量限制與優先權都不會生效。</div>';
    else html += '<div class="banner violet">QoS 已啟用：下載套用於 LAN 各埠，上傳套用於 WAN 介面（' + esc(q.wanDev) + '）。</div>';
    html += '<div class="grid cols-main"><div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('sliders') + '整體頻寬與優先權</h3><p class="card-sub">優先權 0 最高、3 最低；個別裝置設定會覆蓋預設分類</p></div></div><div class="card-body">' +
      '<div style="margin-bottom:14px">' + switchHtml(q.enabled, 'qos.enabled', { label: '啟用流量整形（QoS）' }) + '</div>' +
      '<div class="form-grid">' +
      '<div class="field"><label>下載頻寬上限 (Mbps)</label><input type="number" min="0" max="10000" step="0.1" data-model="qos.downMbps" value="' + esc(q.downMbps) + '" placeholder="例如 100"></div>' +
      '<div class="field"><label>上傳頻寬上限 (Mbps)</label><input type="number" min="0" max="10000" step="0.1" data-model="qos.upMbps" value="' + esc(q.upMbps) + '" placeholder="例如 40"></div>' +
      '<div class="field"><label>Wi-Fi 裝置預設優先權</label><select data-model="qos.wifiPriority">' + priorityOptions(q.wifiPriority) + '</select></div>' +
      '<div class="field"><label>有線裝置預設優先權</label><select data-model="qos.lanPriority">' + priorityOptions(q.lanPriority) + '</select></div>' +
      '</div><div class="card-actions" style="margin-top:18px"><button class="btn btn-primary" data-action="save-qos">' + icon('save') + (bridge ? '儲存設定（切回路由器後生效）' : '儲存並套用') + '</button></div>' +
      '<p class="card-sub" style="margin-top:10px">' + (bridge ? '橋接 / AP 模式下不會建立 tc／iptables QoS 規則；所有設定與裝置規則會保留，切回路由器模式後自動套用。' : '啟用時下載與上傳上限都必須大於 0；關閉時所有 tc 規則與裝置限速會立即移除。WAN 未連線時將只套用下載設定。') + '</p></div></div>' +
      '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('activity') + 'QoS 狀態摘要</h3></div></div><div class="card-body">' +
      infoRows([
        ['套用狀態', bridge ? '<span class="badge amber">橋接模式停用</span>' : (q.active ? '<span class="badge green">已套用</span>' : '<span class="badge">未套用</span>')],
        ['整體開關', (q.enabled ? '啟用' : '關閉') + (bridge && q.enabled ? '（已保留）' : '')],
        ['下載上限', q.downMbps ? esc(q.downMbps) + ' Mbps' : '—'],
        ['上傳上限', q.upMbps ? esc(q.upMbps) + ' Mbps' : '—'],
        ['預設優先權', 'Wi-Fi ' + priorityLabel(q.wifiPriority) + ' · 有線 ' + priorityLabel(q.lanPriority)],
        ['WAN 介面', bridge ? '不適用（橋接模式）' : '<span class="mono">' + esc(q.wanDev) + '</span>'],
        ['LAN 介面', bridge ? '不適用（橋接模式）' : '<span class="mono">' + esc(q.lanDevs) + '</span>'],
        ['裝置規則數', String(q.devices.length)]
      ]) + '</div></div></div>';
    html += '<div class="card" style="margin-top:16px"><div class="card-head"><div><h3 class="card-title">' + icon('zap') + '個別裝置限速與優先權</h3><p class="card-sub">上／下載填 0 表示不限速；優先權 3 為最低（等同不特別調整）</p></div>' +
      '<button class="btn btn-sm" data-action="add-priority">' + icon('plus') + '新增裝置</button></div><div class="card-body"><div class="table-wrap"><table class="table"><thead><tr><th>裝置</th><th>MAC</th><th>下載上限</th><th>上傳上限</th><th>優先權</th><th style="text-align:right">操作</th></tr></thead><tbody>' +
      (q.devices.length ? q.devices.map(function (d, i) {
        return '<tr><td><strong>' + esc(d.name || d.mac) + '</strong></td><td class="mono">' + esc(d.mac) + '</td><td>' + (d.downKbps > 0 ? esc(kbpsToMbpsText(d.downKbps)) + ' Mbps' : '不限') + '</td><td>' + (d.upKbps > 0 ? esc(kbpsToMbpsText(d.upKbps)) + ' Mbps' : '不限') + '</td><td><span class="badge violet">' + priorityLabel(d.priority) + '</span></td>' +
          '<td style="text-align:right"><button class="btn btn-sm btn-ghost" data-action="edit-priority" data-index="' + i + '">' + icon('sliders') + '編輯</button> <button class="btn btn-sm btn-ghost" data-action="delete-priority" data-index="' + i + '">' + icon('trash') + '移除</button></td></tr>';
      }).join('') : '<tr><td colspan="6" style="text-align:center;padding:26px;color:var(--muted,#94a3b8)">尚未設定個別裝置限速或優先權</td></tr>') +
      '</tbody></table></div></div></div></div>';
    return html;
  }

  /* ================= Website Filter ================= */
  function renderWebFilter() {
    var wf = state.webfilter;
    var allowMode = wf.method === 'ALLOW';
    var html = '<div class="page">';
    html += pageHead('網站過濾', '使用路由器原生 WebFilter 封鎖或允許特定網域（最多 24 筆）', '<button class="btn" data-action="refresh">' + icon('refresh') + '重新整理</button>');
    html += '<div class="grid cols-3">' +
      statCard({ icon: 'lock', tone: 'violet', value: String(wf.urls.length), label: '清單網域數', meta: '上限 24 筆', badge: '<span class="badge violet">WEBFILTER</span>' }) +
      statCard({ icon: 'shield', tone: allowMode ? 'green' : 'amber', value: allowMode ? '僅允許清單' : '封鎖清單', label: '目前模式', meta: allowMode ? 'ALLOW：只允許下列網域' : 'DENY：封鎖下列網域', badge: '<span class="badge ' + (allowMode ? 'green' : 'amber') + '">' + wf.method + '</span>' }) +
      statCard({ icon: 'info', value: '原生', label: '實作方式', meta: 'HNAP Get/SetWebFilterSettings', badge: '<span class="badge cyan">REAL API</span>' }) +
      '</div>';
    html += '<div class="card" style="margin-top:16px"><div class="card-head"><div><h3 class="card-title">' + icon('shield') + '過濾模式與網域清單</h3><p class="card-sub">修改後會立即呼叫 SetWebFilterSettings 儲存</p></div>' +
      '<div class="segmented"><button class="seg-btn ' + (!allowMode ? 'active' : '') + '" data-action="wf-method" data-method="DENY">封鎖清單 (DENY)</button><button class="seg-btn ' + (allowMode ? 'active' : '') + '" data-action="wf-method" data-method="ALLOW">僅允許清單 (ALLOW)</button></div></div>' +
      '<div class="card-body"><form data-form="add-domain" style="display:flex;gap:10px;flex-wrap:wrap;margin-bottom:16px">' +
      '<div class="input-wrap" style="flex:1;min-width:220px"><span class="input-icon">' + icon('globe') + '</span><input class="input" id="newDomain" name="domain" placeholder="例如 example.com 或 *.doubleclick.net" autocomplete="off"></div>' +
      '<button class="btn btn-primary" type="submit">' + icon('plus') + '新增網域</button>' +
      '<button class="btn" type="button" data-action="save-webfilter">' + icon('save') + '儲存清單</button></form>' +
      '<div class="table-wrap"><table class="table"><thead><tr><th>網域 / URL</th><th style="text-align:right">操作</th></tr></thead><tbody>' +
      (wf.urls.length ? wf.urls.map(function (u, i) {
        return '<tr><td class="mono">' + esc(u) + '</td><td style="text-align:right"><button class="btn btn-sm btn-ghost" data-action="remove-domain" data-index="' + i + '">' + icon('trash') + '移除</button></td></tr>';
      }).join('') : '<tr><td colspan="2" style="text-align:center;padding:26px;color:var(--muted,#94a3b8)">清單目前是空的</td></tr>') +
      '</tbody></table></div></div></div></div>';
    return html;
  }

  /* ================= Tools ================= */
  function renderTools() {
    var html = '<div class="page">';
    html += pageHead('診斷工具', '常用網路測試與維護動作；工具輸出會保留在下方主控台', '<button class="btn" data-action="refresh">' + icon('refresh') + '重新整理</button>');
    html += '<div class="tool-grid">' +
      '<div class="tool-card"><div class="stat-icon"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M4 12h16M12 4v16"/></svg></div><div><h3>Ping 測試</h3><p>測試目標主機是否可達（每次約 3 秒）</p><button class="btn btn-sm btn-primary" data-action="run-tool" data-tool="ping">' + icon('terminal') + '執行 Ping</button></div></div>' +
      '<div class="tool-card"><div class="stat-icon"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><circle cx="12" cy="12" r="9"/><path d="M3 12h18M12 3a15 15 0 0 1 0 18"/></svg></div><div><h3>DNS 查詢</h3><p>查詢網域名稱解析結果</p><button class="btn btn-sm" data-action="run-tool" data-tool="dns">' + icon('search') + '執行查詢</button></div></div>' +
      '<div class="tool-card"><div class="stat-icon"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M21 12a9 9 0 1 1-2.64-6.36"/><path d="M21 3v6h-6"/></svg></div><div><h3>重新啟動 Wi-Fi</h3><p>重新啟動 hostapd / 無線服務，約需數秒</p><button class="btn btn-sm" data-action="run-tool" data-tool="wifi_restart">' + icon('wifi') + '重啟 Wi-Fi</button></div></div>' +
      '<div class="tool-card"><div class="stat-icon"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M4 6h16M4 12h16M4 18h10"/></svg></div><div><h3>重新啟動 DNS</h3><p>重新啟動 dnsmasq 服務</p><button class="btn btn-sm" data-action="run-tool" data-tool="dns_restart">' + icon('refresh') + '重啟 DNS</button></div></div>' +
      '<div class="tool-card"><div class="stat-icon"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><rect x="3" y="4" width="18" height="12" rx="2"/><path d="M8 20h8M12 16v4"/></svg></div><div><h3>系統診斷</h3><p>抓取版本、記憶體、介面、路由與程序資訊</p><button class="btn btn-sm" data-action="run-tool" data-tool="diagnostics">' + icon('cpu') + '執行診斷</button></div></div>' +
      '<div class="tool-card"><div class="stat-icon"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M12 3v12M7 10l5 5 5-5M4 21h16"/></svg></div><div><h3>設定備份</h3><p>下載路由器設定 XML 備份</p><button class="btn btn-sm" data-action="backup-config">' + icon('download') + '下載備份</button></div></div>' +
      '<div class="tool-card"><div class="stat-icon"><svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8"><path d="M12 2v10"/><path d="M18.36 6.64a9 9 0 1 1-12.73 0"/></svg></div><div><h3>重新開機</h3><p>重新啟動路由器，約需 20–60 秒</p><button class="btn btn-sm btn-ghost" data-action="reboot">' + icon('reboot') + '重新開機</button></div></div>' +
      '</div>';
    html += '<div class="card" style="margin-top:16px"><div class="card-head"><div><h3 class="card-title">' + icon('terminal') + '診斷主控台</h3><p class="card-sub">即時輸出</p></div>' +
      '<div class="card-actions"><button class="btn btn-sm btn-ghost" data-action="clear-terminal">清除</button></div></div>' +
      '<div class="terminal"><div class="terminal-head"><div class="terminal-dots"><i></i><i></i><i></i></div><span>dir822://diagnostics</span></div>' +
      '<div class="terminal-body" id="terminalBody">' + renderToolLogHtml() + '</div></div></div>';
    html += '</div>';
    return html;
  }
  function renderToolLogHtml() {
    return state.toolLog.map(function (l) {
      return '<div class="terminal-line ' + esc(l.cls || '') + '">' + esc(l.text || '') + '</div>';
    }).join('');
  }
  function updateTerminal() {
    var el = document.getElementById('terminalBody');
    if (el) {
      el.innerHTML = renderToolLogHtml();
      el.scrollTop = el.scrollHeight;
    }
  }
  function pushToolLog(text, cls) {
    String(text || '').split(/\r?\n/).forEach(function (line) {
      if (line.trim() === '') return;
      state.toolLog.push({ cls: cls || 'dim', text: line });
    });
    state.toolLog = state.toolLog.slice(-120);
    saveToolLog();
    updateTerminal();
  }

  /* ================= System ================= */
  function renderSystem() {
    var d = state.device || {};
    var fw = state.firmware || {};
    var st = state.status || {};
    var ad = state.admin || {};
    var t = state.time || {};
    var rl = state.routerLan || {};
    var html = '<div class="page">';
    html += pageHead('系統', '裝置資訊、韌體與管理員安全設定', '<button class="btn" data-action="refresh">' + icon('refresh') + '重新整理</button>');
    html += '<div class="grid cols-2"><div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('router') + '裝置資訊</h3><p class="card-sub">D-Link DIR-822 C1</p></div></div><div class="card-body">' +
      infoRows([
        ['型號', esc(d.modelName || fw.model || 'DIR-822')],
        ['硬體版本', esc(d.hardwareVersion || fw.revision || 'C1')],
        ['裝置名稱', esc(d.deviceName || state.network.deviceName || '—')],
        ['韌體版本', 'v' + esc((d.firmwareVersion || fw.version || '3.15')) + '（DIR-822 自訂韌體）'],
        ['韌體日期', esc(fw.date || '2019-10-24')],
        ['核心版本', 'Linux 2.6.30.9'],
        ['LAN MAC', '<span class="mono">' + esc(rl.mac || '—') + '</span>'],
        ['WAN MAC', '<span class="mono">' + esc(state.wan.mac || '—') + '</span>'],
        ['系統運行時間', fmtUptime(uptimeSec())],
        ['系統時間', esc((t.currentDate || '—') + ' ' + (t.currentTime || ''))],
        ['NTP 伺服器', esc(t.ntpServer || '—')]
      ]) + '</div></div>' +
      '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('info') + '服務與管理</h3></div></div><div class="card-body">' +
      infoRows([
        ['httpd', Number(st.proc_httpd || 0) > 0 ? '<span class="badge green">運行中</span>' : '<span class="badge amber">未偵測</span>',],
        ['hostapd', Number(st.proc_hostapd || 0) > 0 ? '<span class="badge green">運行中</span>' : '<span class="badge amber">未偵測</span>'],
        ['dnsmasq', Number(st.proc_dnsmasq || 0) > 0 ? '<span class="badge green">運行中</span>' : '<span class="badge amber">未偵測</span>'],
        ['mfcd (telnet)', Number(st.proc_mfcd || 0) > 0 ? '<span class="badge green">運行中</span>' : '<span class="badge amber">未偵測</span>'],
        ['HTTPS 管理', ad.https ? '<span class="badge green">啟用</span>' : '<span class="badge gray">停用</span>'],
        ['遠端管理', ad.remoteMgt ? '<span class="badge amber">啟用 · 埠 ' + esc(ad.remotePort || '') + '</span>' : '<span class="badge gray">停用</span>'],
        ['系統日誌', state.syslog.enabled ? '<span class="badge green">已啟用 → ' + esc(state.syslog.ip) + '</span>' : '<span class="badge gray">停用</span>']
      ]) + '</div></div></div>';

    html += '<div class="grid cols-2" style="margin-top:16px">' +
      '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('save') + '備份與韌體</h3><p class="card-sub">目前韌體：' + esc(d.firmwareVersion || fw.version || '3.15') + '</p></div></div><div class="card-body">' +
      '<div class="banner violet">此裝置已使用自訂 rootfs（修正靜態資源 mtime 與 root telnet 常駐）。變更系統設定前建議先下載備份。</div>' +
      '<div class="card-actions" style="margin-top:16px"><button class="btn" data-action="backup-config">' + icon('download') + '下載設定備份 (XML)</button>' +
      '<button class="btn btn-ghost" data-action="firmware-check">' + icon('refresh') + '檢查韌體資訊</button></div></div></div>' +
      '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('key') + '管理員帳號</h3><p class="card-sub">變更網頁 / HNAP 管理員密碼（root telnet 密碼不受影響）</p></div></div><div class="card-body">' +
      '<form data-form="admin-password" class="form-grid"><div class="field"><label>帳號</label><input value="Admin" disabled></div>' +
      '<div class="field"><label>目前狀態</label><input value="已登入" disabled></div>' +
      '<div class="field"><label>新密碼（至少 6 碼）</label><input type="password" name="newPassword" minlength="6" autocomplete="new-password" required></div>' +
      '<div class="field"><label>確認新密碼</label><input type="password" name="confirmPassword" minlength="6" autocomplete="new-password" required></div>' +
      '<div class="span-2"><button class="btn btn-primary" type="submit">' + icon('key') + '變更密碼</button></div></form></div></div>' +
      '</div>';

    html += '<div class="card" style="margin-top:16px"><div class="card-head"><div><h3 class="card-title">' + icon('bell') + '事件紀錄</h3><p class="card-sub">保存在瀏覽器 localStorage 的本機操作紀錄</p></div><button class="btn btn-sm btn-ghost" data-action="clear-events">清除紀錄</button></div>' +
      '<div class="card-body"><div class="activity-list">' +
      (state.events.length ? state.events.slice(0, 20).map(function (e) {
        var cls = e.tone === 'ok' ? 'green' : e.tone === 'warn' ? 'amber' : e.tone === 'violet' ? 'violet' : '';
        return '<div class="activity-item"><span class="activity-dot ' + cls + '"></span><div class="activity-main"><p>' + esc(e.text) + '</p><span>' + esc(e.time) + '</span></div></div>';
      }).join('') : '<div class="activity-item"><span class="activity-dot"></span><div class="activity-main"><p>尚無事件紀錄</p></div></div>') +
      '</div></div></div>';

    html += '<div class="card" style="margin-top:16px"><div class="card-head"><div><h3 class="card-title" style="color:#f87171">' + icon('power') + '危險區域</h3><p class="card-sub">請謹慎操作</p></div></div><div class="card-body">' +
      '<div style="display:flex;gap:10px;flex-wrap:wrap"><button class="btn btn-ghost" data-action="reboot">' + icon('reboot') + '重新開機</button>' +
      '<button class="btn btn-danger" data-action="factory-reset">' + icon('trash') + '回復原廠預設</button></div>' +
      '<div class="banner warn" style="margin-top:14px">回復原廠預設會清除所有設定（包含 Wi-Fi、管理員密碼與網路設定），並可能需要重新使用原廠預設資訊連線。除非確定，否則請勿執行。</div></div></div>';
    html += '</div>';
    return html;
  }

  /* ================= Operation mode ================= */
  function renderMode() {
    var m = state.modeInfo || {};
    var bridge = isBridgeMode();
    var ip = currentLanIp();
    var mask = currentLanMask();
    var rec = currentRecoveryIp();
    var next = m.nextMode || (bridge ? 'router' : 'bridge');
    var nextLabel = next === 'bridge' ? '橋接 / AP 模式' : '路由器模式';
    var nextIp = next === 'bridge' ? (m.bridgeIp || '192.168.1.2') : (m.routerIp || '192.168.0.1');
    var ready = !!m.switchReady && !!m.mode;
    var reason = m.reason || '';
    var html = '<div class="page">';
    html += pageHead('運作模式', '完整且安全地切換路由器模式與橋接 / AP 模式', '<button class="btn" data-action="refresh">' + icon('refresh') + '重新整理</button>');
    if (!m.mode) {
      html += '<div class="banner warn">目前無法讀取路由器運作模式資訊，請先確認韌體已更新並重新整理頁面。</div>';
    }
    html += '<div class="grid cols-2"><div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('sliders') + '目前運作模式</h3><p class="card-sub">設定值與實際執行狀態</p></div></div><div class="card-body">' +
      infoRows([
        ['目前模式', '<span class="badge ' + (bridge ? 'violet' : 'blue') + '">' + esc(modeLabel()) + '</span>'],
        ['設定布局', '<span class="mono">' + esc(m.mode || '—') + '</span>'],
        ['執行中布局', '<span class="mono">' + esc(m.runtimeLayout || '—') + '</span>'],
        ['無線模式', '<span class="mono">' + esc(m.wirelessMode || '—') + '</span>'],
        ['NAT', m.natDisabled === '1' ? '<span class="badge amber">停用（橋接）</span>' : '<span class="badge green">啟用（路由器）</span>'],
        ['管理位址', '<span class="mono">' + esc(ip) + ' / ' + esc(mask) + '</span>'],
        ['回復 / 備援位址', '<span class="mono">' + esc(rec) + '</span>'],
        ['WAN 連接埠', bridge ? 'LAN / ETH-1（橋接至上游）' : 'ETHERNET WAN / ETH-3']
      ]) + '</div></div>' +
      '<div class="card"><div class="card-head"><div><h3 class="card-title">' + icon('shield') + '切換至' + esc(nextLabel) + '</h3><p class="card-sub">切換前會驗證必要設定，避免裝置失聯</p></div></div><div class="card-body">' +
      '<div class="banner ' + (ready ? 'violet' : 'warn') + '">' +
      (ready ? '必要設定驗證通過，可以安全切換。' : '暫時無法切換：' + esc(reason || '必要設定尚未就緒')) +
      '</div>' +
      '<p style="margin-top:12px">' + (next === 'bridge'
        ? '切換後 DIR-822 將成為橋接 / AP：WAN 埠作為 uplink 連接上游路由器，管理位址改為 <strong>' + esc(nextIp) + '/24</strong>，並保留回復位址 <strong>192.168.0.50</strong>（USB 網路卡 192.168.0.250）。'
        : '切換後 DIR-822 將回到路由器模式：LAN 管理位址改為 <strong>' + esc(nextIp) + '/24</strong>，WAN 埠（ETH-3）恢復路由器 WAN 設定，LAN DHCP 與 NAT 重新啟用。') +
      '</p>' +
      '<p style="margin-top:8px">Wi-Fi 設定、LAN/WAN 設定、靜態租約、防火牆、連接埠轉送與 QoS 會保留（QoS 僅路由器模式套用）；裝置會重新開機約 60–120 秒。</p>' +
      '<div class="card-actions" style="margin-top:16px"><button class="btn btn-primary" data-action="mode-switch" data-mode="' + esc(next) + '" ' + (ready ? '' : 'disabled') + '>' + icon('sliders') + '切換至' + esc(nextLabel) + '</button></div>' +
      '<p class="traffic-hint" style="margin-top:10px">切換完成後管理位址會變更為 http://' + esc(nextIp) + '/likej/ ，若目前頁面中斷請改用新位址連線。</p>' +
      '</div></div></div>';
    html += '<div class="card" style="margin-top:16px"><div class="card-head"><div><h3 class="card-title">' + icon('info') + '模式差異與連線方式</h3></div></div><div class="card-body">' +
      '<div class="banner">橋接 / AP 模式：由上游路由器（例如 Xiaomi AX3000T）提供 DHCP、閘道與網際網路，DIR-822 的 Wi-Fi 與 LAN 用戶端會取得上游網段；本機 DHCP、NAT、防火牆與連接埠轉送不生效，管理頁唯讀。<br>路由器模式：DIR-822 自行管理 LAN 網段與 DHCP，NAT、防火牆與連接埠轉送依本機設定生效，WAN 埠依 WAN 設定連線。</div>' +
      '<p style="margin-top:10px">橋接模式下對外服務與防護請設定在上游路由器；本機防火牆、連接埠轉送與 QoS 設定會保留，切回路由器模式後才由 DIR-822 套用（QoS 在橋接模式不生效）。</p>' +
      '<p style="margin-top:8px">回復位址：橋接模式使用 <span class="mono">192.168.0.50/24</span>；路由器模式使用 <span class="mono">192.168.0.1/24</span>。</p></div></div>';
    html += '</div>';
    return html;
  }

  /* ================= Render / Nav ================= */
  var RENDERERS = {
    dashboard: renderDashboard,
    clients: renderClients,
    internet: renderInternet,
    mode: renderMode,
    wifi: renderWifi,
    lan: renderLan,
    forwarding: renderForwarding,
    firewall: renderFirewall,
    qos: renderQos,
    webfilter: renderWebFilter,
    tools: renderTools,
    system: renderSystem
  };

  function renderNav() {
    if (!nav) return;
    var html = '';
    NAV.forEach(function (sec) {
      html += '<div class="nav-section">' + esc(sec.section) + '</div>';
      sec.items.forEach(function (it) {
        html += '<button class="nav-item ' + (state.page === it.id ? 'active' : '') + '" data-action="navigate" data-page="' + it.id + '">' +
          icon(it.icon) + '<span>' + esc(it.label) + '</span>' + (it.badge ? '<span class="nav-badge">' + esc(it.badge) + '</span>' : '') + '</button>';
      });
    });
    nav.innerHTML = html;
  }

  function renderPage() {
    if (!RENDERERS[state.page]) state.page = 'dashboard';
    if (pageTitle) pageTitle.textContent = PAGE_META[state.page][0];
    document.title = 'LikeJ · ' + PAGE_META[state.page][0];
    view.innerHTML = RENDERERS[state.page]();
    if (state.page === 'dashboard') {
      initTrafficChart();
      updateDashboardLive();
    }
    if (state.page === 'clients') updateTrafficUI();
    if (state.page === 'tools') updateTerminal();
  }

  async function navigate(page, force) {
    if (!PAGE_META[page]) page = 'dashboard';
    var myNav = ++navSeq;
    state.page = page;
    renderNav();
    menuClose();
    if (pageTitle) pageTitle.textContent = PAGE_META[page][0];
    document.title = 'LikeJ · ' + PAGE_META[page][0];
    view.innerHTML = loadingHtml('正在讀取「' + PAGE_META[page][0] + '」設定…');
    try {
      await LOADERS[page]();
    } catch (e) {
      if (myNav !== navSeq) return;
      console.error(e);
      if (String(e.message || e) !== 'unauthorized') toast('讀取設定失敗：' + (e.message || e), 'error');
    }
    if (myNav !== navSeq) return;
    renderPage();
    if (page === 'dashboard') startPolling(); else stopPolling();
    if (page === 'clients') startTrafficPolling(); else stopTrafficPolling();
  }

  function refreshPage() {
    navigate(state.page, true);
  }

  function startPolling() {
    stopPolling();
    pollTimer = setInterval(async function () {
      if (state.page !== 'dashboard' || document.hidden) return;
      try {
        await loadStatus();
        updateDashboardLive();
      } catch (e) {
        // keep silent while router is rebooting / temporarily unreachable
      }
    }, 2000);
  }
  function stopPolling() {
    if (pollTimer) {
      clearInterval(pollTimer);
      pollTimer = null;
    }
  }

  function startTrafficPolling() {
    stopTrafficPolling();
    var mon = state.trafficMon || (state.trafficMon = newTrafficMon());
    mon.conns = {};
    mon.ready = false;
    mon.lastAt = 0;
    mon.rates = {};
    loadTraffic().catch(function () {});
    loadBlocks().catch(function () {});
    loadSchedules().catch(function () {});
    trafficTimer = setInterval(function () {
      if (state.page !== 'clients' || document.hidden) return;
      Promise.allSettled([loadTraffic(), loadBlocks(), loadSchedules()]);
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

  /* ================= Save / Actions ================= */
  async function saveWifi(key) {
    var w = state.wifi[key];
    if (!w || !w.radio || !w.sec) return;
    var r = w.radio, s = w.sec;
    var band = (key === 'r24' || key === 'g24') ? '24' : '5';
    var idMap = { r24: 'RADIO_2.4GHz', r5: 'RADIO_5GHz', g24: 'RADIO_2.4G_Guest', g5: 'RADIO_5G_Guest' };
    var radioId = idMap[key];
    if (!r.ssid || r.ssid.length > 32) { toast('SSID 長度需為 1–32 個字元', 'error'); return; }
    var secParts = String(s.option || 'WPA2-PSK|AES').split('|');
    var secType = secParts[0], encryption = secParts[1] || 'AES';
    if (secType !== 'NONE') {
      if (!s.key || s.key.length < 8 || s.key.length > 63) { toast('WPA 密碼長度需為 8–63 個字元', 'error'); return; }
    }
    var inner = '<RadioID>' + radioId + '</RadioID>' +
      '<Enabled>' + (r.enabled ? 'true' : 'false') + '</Enabled>' +
      '<SSID>' + xmlEsc(r.ssid) + '</SSID>' +
      '<Mode>' + xmlEsc(r.mode || (band === '5' ? '802.11anac' : '802.11bgn')) + '</Mode>' +
      '<Channel>' + xmlEsc(String(r.channel === '0' || !r.channel ? 'Auto' : r.channel)) + '</Channel>' +
      '<TXPower>' + xmlEsc(r.txpower || '100') + '</TXPower>' +
      '<ChannelWidth>' + xmlEsc(r.width || '0') + '</ChannelWidth>' +
      '<SSIDBroadcast>' + (r.broadcast !== false ? 'true' : 'false') + '</SSIDBroadcast>' +
      '<ScheduleName>ALWAYS</ScheduleName>' +
      (band === '24' ? '<Coexistence>' + (r.coexistence ? 'true' : 'false') + '</Coexistence>' : '');
    var secInner = '<RadioID>' + radioId + '</RadioID>';
    if (secType === 'NONE') {
      secInner += '<Enabled>false</Enabled>';
    } else {
      secInner += '<Enabled>true</Enabled><Type>' + xmlEsc(secType) + '</Type><Encryption>' + xmlEsc(encryption) + '</Encryption>' +
        '<Key>' + xmlEsc(aesEnc(s.key)) + '</Key><KeyRenewal>3600</KeyRenewal>';
    }
    try {
      await hnapSet('SetWLanRadioSettings', inner);
      await hnapSet('SetWLanRadioSecurity', secInner);
      addEvent('已儲存 Wi-Fi 設定：' + r.ssid + '（' + (band === '24' ? '2.4 GHz' : '5 GHz') + '）', 'ok');
      toast('Wi-Fi 設定已儲存', 'ok');
      await loadWifi();
      state.loaded = {};
      renderPage();
    } catch (e) {
      toast('儲存 Wi-Fi 失敗：' + (e.message || e), 'error');
    }
  }

  async function saveInternet(btn) {
    var w = state.wan;
    var type = state.selectedWanType;
    var inner = '';
    if (type === 'dhcp') {
      inner = '<Type>DHCP</Type><MacAddress>' + xmlEsc(w.macCloneEnable ? (w.mac || '') : '') + '</MacAddress><MTU>' + xmlEsc(w.mtu || '1500') + '</MTU>' +
        '<HostName>' + xmlEsc(w.hostname || '') + '</HostName><ConfigDNS><Primary>' + xmlEsc(w.dns1 || '') + '</Primary><Secondary>' + xmlEsc(w.dns2 || '') + '</Secondary></ConfigDNS>';
    } else if (type === 'static') {
      if (!ipValid(w.ipaddr) || !ipValid(w.mask) || !ipValid(w.gateway)) { toast('請輸入有效的固定 IP、子網路遮罩與閘道', 'error'); return; }
      inner = '<Type>Static</Type><MacAddress>' + xmlEsc(w.macCloneEnable ? (w.mac || '') : '') + '</MacAddress><IPAddress>' + xmlEsc(w.ipaddr) + '</IPAddress><SubnetMask>' + xmlEsc(w.mask) + '</SubnetMask>' +
        '<Gateway>' + xmlEsc(w.gateway) + '</Gateway><MTU>' + xmlEsc(w.mtu || '1500') + '</MTU>' +
        '<ConfigDNS><Primary>' + xmlEsc(w.dns1 || '') + '</Primary><Secondary>' + xmlEsc(w.dns2 || '') + '</Secondary></ConfigDNS>';
    } else {
      if (!w.username) { toast('請輸入 PPPoE 使用者名稱', 'error'); return; }
      inner = '<Type>DHCPPPoE</Type><Username>' + xmlEsc(w.username) + '</Username><Password>' + xmlEsc(aesEnc(w.password || '')) + '</Password>' +
        '<ServiceName>' + xmlEsc(w.serviceName || '') + '</ServiceName><AutoReconnect>' + (w.autoReconnect ? 'true' : 'false') + '</AutoReconnect>' +
        '<MaxIdleTime>' + xmlEsc(w.maxIdleTime || '0') + '</MaxIdleTime><MTU>' + xmlEsc(w.mtu || '1492') + '</MTU>' +
        '<MacAddress>' + xmlEsc(w.macCloneEnable ? (w.mac || '') : '') + '</MacAddress><ConfigDNS><Primary>' + xmlEsc(w.dns1 || '') + '</Primary><Secondary>' + xmlEsc(w.dns2 || '') + '</Secondary></ConfigDNS>';
    }
    busy(btn, true);
    try {
      var res = await hnapSet('SetWanSettings', inner);
      addEvent('已儲存 WAN 設定（' + type.toUpperCase() + '）', 'ok');
      toast(res === 'REBOOT' ? 'WAN 設定已儲存，路由器可能需要重新啟動' : 'WAN 設定已儲存', 'ok');
      await loadInternet();
      renderPage();
    } catch (e) {
      toast('儲存 WAN 失敗：' + (e.message || e), 'error');
    } finally { busy(btn, false); }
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
    function wanCmdDefinitiveError(e) {
      var m = String((e && e.message) || e || '');
      return m.indexOf('RenewWanConnection:') >= 0 || /unauthorized|^HTTP \d|XML parse/i.test(m);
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

  async function saveLan(btn, skipConfirm) {
    if (isBridgeMode()) {
      toast('橋接 / AP 模式下 LAN 與 DHCP 為唯讀；請先到「運作模式」切換回路由器模式再修改。', 'error');
      return;
    }
    var n = state.network;
    var rl = state.routerLan;
    if (!ipValid(n.ip) || !ipValid(n.mask)) { toast('LAN IP 或子網路遮罩格式不正確', 'error'); return; }
    var start = String(n.rangeStartFull || '').split('.').pop();
    var end = String(n.rangeEndFull || '').split('.').pop();
    if (!/^\d+$/.test(start) || !/^\d+$/.test(end)) { toast('DHCP 起訖 IP 格式不正確', 'error'); return; }
    var ipChanged = (n.ip !== (state.network._origIp || n.ip)) || (n.mask !== (state.network._origMask || n.mask));
    if (ipChanged && !skipConfirm) {
      openModal('確認變更 LAN 位址', '變更 LAN IP 或子網路遮罩後，路由器可能會重新啟動網路服務，目前的管理連線可能中斷。',
        '<div class="modal-body"><div class="banner warn">新 LAN 位址：<strong>' + esc(n.ip) + ' / ' + esc(n.mask) + '</strong><br>儲存後請改用新位址連線（本機需同網段或重新取得 DHCP）。</div></div>' +
        '<div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">取消</button><button type="button" class="btn btn-danger" data-action="confirm-save-lan">' + icon('save') + '確認儲存</button></div>');
      return;
    }
    var adv = state.advNetwork || { UPNP: true, MulticastIPv4: true, MulticastIPv6: true, WANPortSpeed: 'Auto' };
    var inner0 = '<UPNP>' + (adv.UPNP ? 'true' : 'false') + '</UPNP><MulticastIPv4>' + (adv.MulticastIPv4 ? 'true' : 'false') + '</MulticastIPv4>' +
      '<MulticastIPv6>' + (adv.MulticastIPv6 ? 'true' : 'false') + '</MulticastIPv6><WANPortSpeed>' + xmlEsc(adv.WANPortSpeed || 'Auto') + '</WANPortSpeed>';
    var inner1 = '<IPAddress>' + xmlEsc(n.ip) + '</IPAddress><SubnetMask>' + xmlEsc(n.mask) + '</SubnetMask>' +
      '<DeviceName>' + xmlEsc(n.deviceName || '') + '</DeviceName><LocalDomainName>' + xmlEsc(n.localDomain || '') + '</LocalDomainName>' +
      '<DNSRelay>' + (n.dnsRelay !== false ? 'true' : 'false') + '</DNSRelay>' +
      '<IPRangeStart>' + xmlEsc(start) + '</IPRangeStart><IPRangeEnd>' + xmlEsc(end) + '</IPRangeEnd>' +
      '<LeaseTime>' + xmlEsc(n.leaseTime || '10080') + '</LeaseTime><Broadcast>' + (n.broadcast ? 'true' : 'false') + '</Broadcast>';
    var inner2 = '<RouterIPAddress>' + xmlEsc(n.ip) + '</RouterIPAddress><RouterSubnetMask>' + xmlEsc(n.mask) + '</RouterSubnetMask>' +
      '<DHCPServerEnabled>' + (rl.dhcp !== false ? 'true' : 'false') + '</DHCPServerEnabled>';
    busy(btn, true);
    try {
      await hnapSet('SetAdvNetworkSettings', inner0);
      await hnapSet('SetNetworkSettings', inner1);
      await hnapSet('SetRouterLanSettings', inner2);
      if (ipChanged) {
        try { await hnapSet('Reboot', ''); } catch (e) { /* Reboot 可能直接中斷連線 */ }
      }
      addEvent('已儲存 LAN / DHCP 設定', 'ok');
      toast(ipChanged ? 'LAN 設定已儲存，路由器正在重新啟動' : 'LAN 設定已儲存', 'ok');
      if (!ipChanged) { await loadLan(); renderPage(); }
    } catch (e) {
      toast('儲存 LAN 失敗：' + (e.message || e), 'error');
    } finally { busy(btn, false); }
  }

  function buildForwardingInner() {
    var xml = '<PortForwardingList>';
    state.forwarding.forEach(function (r) {
      xml += '<PortForwardingInfo><Enabled>' + (r.enabled ? 'true' : 'false') + '</Enabled>' +
        '<PortForwardingDescription>' + xmlEsc(r.desc || '') + '</PortForwardingDescription>' +
        '<LocalIPAddress>' + xmlEsc(r.ip || '') + '</LocalIPAddress>' +
        '<TCPPorts>' + xmlEsc(r.tcp || '') + '</TCPPorts>' +
        '<UDPPorts>' + xmlEsc(r.udp || '') + '</UDPPorts>' +
        '<ScheduleName>' + xmlEsc(r.schedule || 'ALWAYS') + '</ScheduleName></PortForwardingInfo>';
    });
    xml += '</PortForwardingList>';
    return xml;
  }
  async function saveForwarding(silent) {
    try {
      await hnapSet('SetPortForwardingSettings', buildForwardingInner());
      if (!silent) addEvent('已儲存連接埠轉送規則', 'ok');
      if (!silent) toast('連接埠轉送規則已儲存', 'ok');
      await loadForwarding();
      if (state.page === 'forwarding') renderPage();
    } catch (e) {
      toast('儲存轉送規則失敗：' + (e.message || e), 'error');
      await loadForwarding();
      if (state.page === 'forwarding') renderPage();
    }
  }

  function buildFirewallInner() {
    var s = state.firewall.settings;
    var inner = '<SPIIPv4>' + (s.SPIIPv4 ? 'true' : 'false') + '</SPIIPv4>' +
      '<AntiSpoof>' + (s.AntiSpoof ? 'true' : 'false') + '</AntiSpoof>' +
      '<ALGPPTP>' + (s.ALGPPTP ? 'true' : 'false') + '</ALGPPTP>' +
      '<ALGIPSec>' + (s.ALGIPSec ? 'true' : 'false') + '</ALGIPSec>' +
      '<ALGRTSP>' + (s.ALGRTSP ? 'true' : 'false') + '</ALGRTSP>' +
      '<ALGSIP>' + (s.ALGSIP ? 'true' : 'false') + '</ALGSIP>';
    return inner;
  }
  function buildIPv4FirewallInner() {
    var xml = '<IPv4_FirewallStatus>' + xmlEsc(state.firewall.status || 'Enable_BlackList') + '</IPv4_FirewallStatus><IPv4FirewallRuleLists>';
    state.firewall.rules.forEach(function (r) {
      xml += '<IPv4FirewallRule><Name>' + xmlEsc(r.name || '') + '</Name><Status>' + xmlEsc(r.status || 'Enable') + '</Status>' +
        '<Schedule>' + xmlEsc(r.schedule || 'Always') + '</Schedule>' +
        '<SrcInterface>' + xmlEsc(r.srcInterface || 'WAN') + '</SrcInterface>' +
        '<SrcIPv4AddressRangeStart>' + xmlEsc(r.srcStart || '0.0.0.0') + '</SrcIPv4AddressRangeStart>' +
        '<SrcIPv4AddressRangeEnd>' + xmlEsc(r.srcEnd || r.srcStart || '255.255.255.255') + '</SrcIPv4AddressRangeEnd>' +
        '<DestInterface>' + xmlEsc(r.destInterface || 'LAN') + '</DestInterface>' +
        '<DestIPv4AddressRangeStart>' + xmlEsc(r.destStart || '0.0.0.0') + '</DestIPv4AddressRangeStart>' +
        '<DestIPv4AddressRangeEnd>' + xmlEsc(r.destEnd || r.destStart || '255.255.255.255') + '</DestIPv4AddressRangeEnd>' +
        '<Protocol>' + xmlEsc(r.protocol || 'Any') + '</Protocol>' +
        '<PortRangeStart>' + xmlEsc(r.portStart || '') + '</PortRangeStart>' +
        '<PortRangeEnd>' + xmlEsc(r.portEnd || r.portStart || '') + '</PortRangeEnd></IPv4FirewallRule>';
    });
    xml += '</IPv4FirewallRuleLists>';
    return xml;
  }
  async function saveFirewall(silent) {
    try {
      await hnapSet('SetFirewallSettings', buildFirewallInner());
      await hnapSet('SetIPv4FirewallSettings', buildIPv4FirewallInner());
      if (!silent) addEvent('已儲存防火牆設定', 'ok');
      if (!silent) toast('防火牆設定已儲存', 'ok');
      await loadFirewall();
      if (state.page === 'firewall') renderPage();
    } catch (e) {
      toast('儲存防火牆失敗：' + (e.message || e), 'error');
    }
  }

  function qosErrorText(res) {
    var s = String(res || '');
    if (s.indexOf('invalid_bandwidth') >= 0) return '啟用時下載與上傳上限都必須大於 0';
    if (s.indexOf('invalid_down_kbps') >= 0) return '下載上限格式不正確（0～10000 Mbps）';
    if (s.indexOf('invalid_up_kbps') >= 0) return '上傳上限格式不正確（0～10000 Mbps）';
    if (s.indexOf('invalid_wifi_priority') >= 0 || s.indexOf('invalid_lan_priority') >= 0) return '優先權需為 0～3';
    if (s.indexOf('invalid_mac') >= 0) return 'MAC 位址格式不正確';
    if (s.indexOf('invalid_priority') >= 0) return '裝置優先權需為 0～3';
    if (s.indexOf('busy') >= 0) return '路由器忙碌中，請稍後再試';
    var m = s.match(/error=([a-z0-9_]+)/i);
    return m ? m[1] : '未知錯誤';
  }
  async function saveQos(btn) {
    var q = state.qos;
    var enabled = q.enabled ? 1 : 0;
    var down = mbpsToKbps(q.downMbps === '' ? 0 : q.downMbps);
    var up = mbpsToKbps(q.upMbps === '' ? 0 : q.upMbps);
    if (!isFinite(down) || !isFinite(up) || down < 0 || up < 0 || down > 10000000 || up > 10000000) { toast('頻寬上限請填 0～10000 Mbps', 'error'); return; }
    if (enabled && (down <= 0 || up <= 0)) { toast('啟用 QoS 時下載與上傳上限都必須大於 0', 'error'); return; }
    var wp = Number(q.wifiPriority);
    var lp = Number(q.lanPriority);
    if (!(wp >= 0 && wp <= 3 && lp >= 0 && lp <= 3)) { toast('優先權需為 0～3', 'error'); return; }
    if (btn) busy(btn, true);
    try {
      var res = await apiCall('qos', 'settings|' + enabled + '|' + up + '|' + down + '|' + wp + '|' + lp);
      if (String(res).indexOf('ok=1') < 0) { toast('儲存 QoS 失敗：' + qosErrorText(res), 'error'); return; }
      var qBridge = isBridgeMode() || !!q.bridge;
      addEvent('已更新 QoS 設定（' + (enabled ? '啟用' : '關閉') + (qBridge ? '，橋接模式暫不套用' : '') + '）', 'ok');
      toast(qBridge ? 'QoS 設定已儲存；橋接模式下不套用，切回路由器模式後生效' : (enabled ? 'QoS 設定已儲存並套用' : 'QoS 已關閉'), 'ok');
      await loadQos();
      if (state.page === 'qos') renderPage();
    } catch (e) {
      toast('儲存 QoS 失敗：' + (e.message || e), 'error');
    } finally { if (btn) busy(btn, false); }
  }
  async function applyDeviceLimit(mac, name, downMbps, upMbps, priority, btn) {
    var m = String(mac || '').trim().toLowerCase();
    if (!/^[0-9a-f]{2}(:[0-9a-f]{2}){5}$/.test(m) || m === '00:00:00:00:00:00') { toast('MAC 位址格式不正確', 'error'); return false; }
    var down = mbpsToKbps(downMbps === '' ? 0 : downMbps);
    var up = mbpsToKbps(upMbps === '' ? 0 : upMbps);
    if (!isFinite(down) || !isFinite(up) || down < 0 || up < 0 || down > 1000000 || up > 1000000) { toast('裝置限速請填 0～1000 Mbps（0 為不限速）', 'error'); return false; }
    var pr = Number(priority);
    if (!(pr >= 0 && pr <= 3)) { toast('優先權需為 0～3', 'error'); return false; }
    var nm = qosName(name) || m;
    if (btn) busy(btn, true);
    try {
      var res = await apiCall('qos', 'device|' + m + '|' + encodeURIComponent(nm) + '|' + down + '|' + up + '|' + pr);
      if (String(res).indexOf('ok=1') < 0) { toast('設定裝置限制失敗：' + qosErrorText(res), 'error'); return false; }
      toast((down === 0 && up === 0 && pr >= 3 ? '已移除裝置限制' : '已儲存裝置限速與優先權') + ((isBridgeMode() || (state.qos && state.qos.bridge)) ? '（橋接模式暫不套用）' : ''), 'ok');
      await loadQos();
      if (state.page === 'qos') renderPage();
      return true;
    } catch (e) {
      toast('設定裝置限制失敗：' + (e.message || e), 'error');
      return false;
    } finally { if (btn) busy(btn, false); }
  }
  async function removeDeviceLimit(index) {
    var d = state.qos.devices[index];
    if (!d) return;
    try {
      var res = await apiCall('qos', 'remove|' + d.mac);
      if (String(res).indexOf('ok=1') < 0) { toast('移除裝置限制失敗：' + qosErrorText(res), 'error'); return; }
      toast('已移除裝置限制' + ((isBridgeMode() || (state.qos && state.qos.bridge)) ? '（橋接模式暫不套用）' : ''), 'ok');
      await loadQos();
      if (state.page === 'qos') renderPage();
    } catch (e) {
      toast('移除裝置限制失敗：' + (e.message || e), 'error');
    }
  }

  async function saveWebFilter(silent) {
    var wf = state.webfilter;
    var inner = '<WebFilterMethod>' + xmlEsc(wf.method) + '</WebFilterMethod><NumberOfEntry>' + wf.urls.length + '</NumberOfEntry><WebFilterURLs>';
    wf.urls.forEach(function (u) { inner += '<string>' + xmlEsc(u) + '</string>'; });
    inner += '</WebFilterURLs>';
    try {
      var res = await hnapSet('SetWebFilterSettings', inner);
      if (!silent) toast(res === 'REBOOT' ? '網站過濾已儲存，路由器可能需要重新啟動' : '網站過濾已儲存', 'ok');
      addEvent('已更新網站過濾清單（' + wf.method + '，' + wf.urls.length + ' 筆）', 'ok');
      await loadWebFilter();
      if (state.page === 'webfilter') renderPage();
    } catch (e) {
      toast('儲存網站過濾失敗：' + (e.message || e), 'error');
      await loadWebFilter();
      if (state.page === 'webfilter') renderPage();
    }
  }

  async function saveClient(index, nickname, reserveIP) {
    if (reserveIP && !ipValid(reserveIP)) { toast('保留 IP 格式不正確', 'error'); return false; }
    var list = state.clients.filter(function (c) { return c.mac; });
    var inner = '<ClientInfoLists>';
    list.forEach(function (c, i) {
      var nick = c.nickname || '';
      var res = c.reserveIP || '';
      if (i === index) { nick = nickname; res = reserveIP; }
      inner += '<ClientInfo><MacAddress>' + xmlEsc(c.mac) + '</MacAddress><NickName>' + xmlEsc(nick) + '</NickName><ReserveIP>' + xmlEsc(res) + '</ReserveIP></ClientInfo>';
    });
    inner += '</ClientInfoLists>';
    try {
      await hnapSet('SetClientInfo', inner);
      addEvent('已更新裝置資訊：' + (nickname || state.clients[index].deviceName || state.clients[index].mac), 'ok');
      toast('裝置設定已儲存', 'ok');
      await loadClients();
      if (state.page === 'clients' || state.page === 'lan') renderPage();
      return true;
    } catch (e) {
      toast('儲存裝置設定失敗：' + (e.message || e), 'error');
      return false;
    }
  }

  async function changePassword(newPass, confirmPass, form) {
    if (newPass.length < 6) { toast('新密碼至少需要 6 個字元', 'error'); return; }
    if (newPass !== confirmPass) { toast('兩次輸入的新密碼不一致', 'error'); return; }
    var d = state.device || {};
    var inner = '<DeviceName>' + xmlEsc(d.deviceName || 'dlinkrouter') + '</DeviceName>' +
      '<PresentationURL>' + xmlEsc(d.presentationURL || 'http://dlinkrouter.local/') + '</PresentationURL>' +
      '<AdminPassword>' + xmlEsc(aesEnc(newPass)) + '</AdminPassword>' +
      '<ChangePassword>true</ChangePassword><CAPTCHA>' + (d.captcha ? 'true' : 'false') + '</CAPTCHA>';
    try {
      if (state.admin) {
        var ad = state.admin;
        var innerAdm = '<HTTPS>' + (ad.https ? 'true' : 'false') + '</HTTPS><RemoteMgt>' + (ad.remoteMgt ? 'true' : 'false') + '</RemoteMgt>' +
          '<RemoteMgtPort>' + xmlEsc(ad.remotePort || '') + '</RemoteMgtPort><RemoteMgtHTTPS>' + (ad.remoteHttps ? 'true' : 'false') + '</RemoteMgtHTTPS>';
        await hnapSet('SetAdministrationSettings', innerAdm);
      }
      await hnapSet('SetDeviceSettings', inner);
      addEvent('管理員密碼已變更，請重新登入', 'warn');
      toast('密碼已變更，正在登出…', 'ok');
      try { await hnap('Logout', ''); } catch (e) {}
      setTimeout(sessionExpired, 700);
    } catch (e) {
      toast('變更密碼失敗：' + (e.message || e), 'error');
    }
  }

  async function backupConfig() {
    var services = 'DEVICE.ACCOUNT,WIFI.PHYINF,RUNTIME.DEVICE,RUNTIME.CLIENTS,INET.WAN-1,DHCPS4.LAN-1,PFWD.NAT-1,FIREWALL,QOS,WEBFILTER,URLCTRL,ADVANCED.NETWORK,ROUTER.LAN-1,FIRMWARE';
    var uid = getUid();
    var ts = tsNow();
    var auth = hmacAuth(getPriv(), ts + uid) + ' ' + ts;
    try {
      var r = await fetch('/getcfg.php', {
        method: 'POST',
        credentials: 'same-origin',
        cache: 'no-store',
        headers: { 'Content-Type': 'application/x-www-form-urlencoded', 'HNAP_AUTH': auth },
        body: 'SERVICES=' + encodeURIComponent(services)
      });
      if (!r.ok) throw new Error('HTTP ' + r.status);
      var text = await r.text();
      if (/Not authorized/i.test(text)) { sessionExpired(); return; }
      var blob = new Blob([text], { type: 'application/xml' });
      var a = document.createElement('a');
      a.href = URL.createObjectURL(blob);
      a.download = 'dir822-config-backup.xml';
      document.body.appendChild(a);
      a.click();
      setTimeout(function () { URL.revokeObjectURL(a.href); a.remove(); }, 1000);
      addEvent('已下載設定備份 XML', 'ok');
      toast('設定備份已下載', 'ok');
    } catch (e) {
      toast('下載備份失敗：' + (e.message || e), 'error');
    }
  }

  function runTool(tool, btn) {
    var target = '';
    if (tool === 'ping' || tool === 'dns') {
      openModal(tool === 'ping' ? 'Ping 測試' : 'DNS 查詢', tool === 'ping' ? '輸入主機名稱或 IP 位址' : '輸入要查詢的網域名稱（例如 example.com）',
        '<form data-form="run-tool-target" data-tool="' + tool + '"><div class="modal-body"><div class="field"><label>目標</label><input name="target" id="toolTargetInput" placeholder="' + (tool === 'ping' ? '192.168.0.1 或 example.com' : 'example.com') + '" required autocomplete="off"></div></div>' +
        '<div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">取消</button><button type="submit" class="btn btn-primary">' + icon('terminal') + '執行</button></div></form>');
      setTimeout(function () { var el = document.getElementById('toolTargetInput'); if (el) el.focus(); }, 50);
      return;
    }
    if (tool === 'wifi_restart') {
      openModal('重新啟動 Wi-Fi', '無線網路會中斷約數秒，有線連線不受影響。', '<div class="modal-body"><div class="banner warn">確定要重新啟動 2.4 GHz / 5 GHz 無線服務嗎？</div></div>' +
        '<div class="modal-foot"><button class="btn btn-ghost" data-action="close-modal">取消</button><button class="btn btn-primary" data-action="confirm-tool" data-tool="wifi_restart">' + icon('refresh') + '重新啟動</button></div>');
      return;
    }
    if (tool === 'dns_restart') {
      openModal('重新啟動 DNS', 'dnsmasq 會重新啟動，短暫影響名稱解析。', '<div class="modal-body"><div class="banner warn">確定要重新啟動 DNS 服務嗎？</div></div>' +
        '<div class="modal-foot"><button class="btn btn-ghost" data-action="close-modal">取消</button><button class="btn btn-primary" data-action="confirm-tool" data-tool="dns_restart">' + icon('refresh') + '重新啟動</button></div>');
      return;
    }
    if (tool === 'diagnostics') {
      executeTool('diagnostics', '', btn);
    }
  }

  async function executeTool(tool, target, btn) {
    if ((tool === 'ping' || tool === 'dns') && !targetValid(target)) {
      toast('目標格式不正確，只允許英數字、點、冒號、底線與連字號', 'error');
      return;
    }
    closeModal();
    if (btn) busy(btn, true, '執行中…');
    pushToolLog('> ' + tool + (target ? ' ' + target : ''), 'cmd');
    try {
      var out = await apiCall(tool, target);
      pushToolLog(out, tool === 'ping' || tool === 'dns' || tool === 'diagnostics' ? 'ok' : 'warn');
      addEvent('已執行診斷工具：' + tool + (target ? ' ' + target : ''), 'info');
    } catch (e) {
      pushToolLog('錯誤：' + (e.message || e), 'warn');
      toast('工具執行失敗：' + (e.message || e), 'error');
    } finally {
      if (btn) busy(btn, false);
      if (state.page === 'tools') updateTerminal();
    }
  }

  function openModeSwitchModal(target) {
    var t = target === 'bridge' ? 'bridge' : (target === 'router' ? 'router' : '');
    if (!t) { toast('不支援的模式', 'error'); return; }
    var m = state.modeInfo || {};
    if (!m.switchReady) { toast('目前無法切換：' + (m.reason || '必要設定尚未就緒'), 'error'); return; }
    var toBridge = t === 'bridge';
    var newIp = toBridge ? (m.bridgeIp || '192.168.1.2') : (m.routerIp || '192.168.0.1');
    var rec = toBridge ? '192.168.0.50' : newIp;
    var title = toBridge ? '切換至橋接 / AP 模式' : '切換至路由器模式';
    var body = '<div class="modal-body">' +
      '<div class="banner warn"><strong>切換後裝置會重新開機（約 60–120 秒）。</strong><br>' +
      (toBridge ? 'DIR-822 會將 WAN 埠設為 uplink 橋接，LAN 與 Wi-Fi 用戶端改由上游路由器提供 DHCP。' : 'DIR-822 會恢復 LAN DHCP 與 NAT，WAN 埠改依 WAN 設定連線。') + '</div>' +
      '<div style="margin-top:12px">' +
      infoRows([
        ['新模式', toBridge ? '橋接 / AP 模式' : '路由器模式'],
        ['切換後管理位址', '<span class="mono">' + esc(newIp) + '/24</span>'],
        ['回復 / 備援位址', '<span class="mono">' + esc(rec) + '</span>'],
        ['保留設定', 'Wi-Fi、LAN/WAN、靜態租約、防火牆、連接埠轉送、QoS'],
        ['防火牆 / 連接埠轉送', toBridge ? '保留設定；橋接模式不生效（由上游路由器負責）' : '由 DIR-822 套用本機設定'],
        ['QoS 流量整形', toBridge ? '保留設定；橋接模式不套用，切回路由器模式後生效' : '由 DIR-822 套用本機設定']
      ]) + '</div>' +
      '<p class="traffic-hint" style="margin-top:10px">請確認切換後可改用 http://' + esc(newIp) + '/likej/ 連線；若是橋接模式，也可使用 USB 網路卡 192.168.0.250 連線 192.168.0.50。</p>' +
      '</div><div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">取消</button><button type="button" class="btn btn-primary" data-action="confirm-mode-switch" data-mode="' + t + '">' + icon('sliders') + '確認切換並重新開機</button></div>';
    openModal(title, '此操作會完整寫入設定並重新啟動路由器', body);
  }

  async function doModeSwitch(target, btn) {
    if (target !== 'bridge' && target !== 'router') { toast('不支援的模式', 'error'); return; }
    if (btn) busy(btn, true, '切換設定中…');
    try {
      var raw = await apiCall('mode_set', target);
      var res = parseStatus(raw);
      if (res.scheduled !== '1') {
        var msg = res.error === 'invalid_mode' ? '模式參數不正確' : ('切換失敗：' + String(raw).replace(/\s+/g, ' ').slice(0, 200));
        toast(msg, 'error');
        if (btn) busy(btn, false);
        return;
      }
      var polled = false;
      for (var attempt = 0; attempt < 30; attempt++) {
        await delay(200);
        var resultRaw = await apiCall('mode_result');
        var rr = parseStatus(resultRaw);
        if (rr.ok === '1' || rr.error) { res = rr; polled = true; break; }
      }
      if (!polled) {
        toast('切換指令已送出，但尚未取得結果，請稍後重新整理確認', 'error');
        if (btn) busy(btn, false);
        return;
      }
      if (res.ok !== '1') {
        var errMsg = res.error === 'validation_failed' ? ('必要設定驗證失敗：' + (res.reason || '未知原因')) :
          res.error === 'dbsave_failed' ? '設定持久化失敗，已取消切換' :
          res.error === 'invalid_mode' ? '模式參數不正確' : ('切換失敗：' + JSON.stringify(res).slice(0, 200));
        toast(errMsg, 'error');
        if (btn) busy(btn, false);
        return;
      }
      var newMode = res.mode || target;
      var toBridge = newMode === 'bridge';
      var unchanged = res.unchanged === '1';
      var newIp = res.new_ip || (toBridge ? '192.168.1.2' : '192.168.0.1');
      var rec = res.recovery_ip || (toBridge ? '192.168.0.50' : newIp);
      addEvent('已送出模式切換：' + (toBridge ? '橋接 / AP 模式' : '路由器模式') + '（' + (unchanged ? '無需重啟' : '重新開機中') + '）', 'warn');
      if (unchanged) {
        closeModal();
        toast('目前已是' + (toBridge ? '橋接 / AP 模式' : '路由器模式'), 'ok');
        await refreshPage();
        return;
      }
      modalRoot.innerHTML = '<div class="modal"><div class="modal-head"><div><h3>已開始切換並重新開機</h3><p>設定已完整寫入，裝置正在重新啟動，約需 60–120 秒。</p></div></div><div class="modal-body">' +
        '<div class="banner violet">請稍候再連線新的管理位址：<strong><a href="http://' + esc(newIp) + '/likej/" target="_blank" rel="noopener">http://' + esc(newIp) + '/likej/</a></strong></div>' +
        '<div style="margin-top:12px">' + infoRows([
          ['新模式', toBridge ? '橋接 / AP 模式' : '路由器模式'],
          ['新管理位址', '<span class="mono">' + esc(newIp) + '/24</span>'],
          ['回復 / 備援位址', '<span class="mono">' + esc(rec) + (toBridge ? '（USB 網路卡 192.168.0.250）' : '') + '</span>']
        ]) + '</div>' +
        '<p class="traffic-hint" style="margin-top:10px">若新位址暫時無法開啟，請等待約 2 分鐘後重新整理；路由器模式的 WAN 連線也會重新協商。</p>' +
        '</div><div class="modal-foot"><button class="btn btn-primary" data-action="close-modal">知道了</button></div></div>';
      modalRoot.classList.add('open');
    } catch (e) {
      toast('模式切換失敗：' + (e.message || e), 'error');
      if (btn) busy(btn, false);
    }
  }

  function openRebootModal() {
    openModal('重新開機', '路由器將中斷所有連線並重新啟動，約需 20–60 秒。', '<div class="modal-body"><div class="banner warn">確定要立即重新啟動路由器嗎？重新啟動期間管理頁面會暫時無法連線。</div></div>' +
      '<div class="modal-foot"><button class="btn btn-ghost" data-action="close-modal">取消</button><button class="btn btn-danger" data-action="confirm-reboot">' + icon('reboot') + '重新開機</button></div>');
  }
  async function doReboot(btn) {
    busy(btn, true, '重新開機中…');
    try {
      await apiCall('reboot');
      addEvent('已送出重新開機指令', 'warn');
      modalRoot.innerHTML = '<div class="modal"><div class="modal-head"><div><h3>路由器正在重新開機</h3><p>請等待約 20–60 秒後重新整理頁面。</p></div></div><div class="modal-body"><div class="banner violet">重新啟動期間網路與管理頁面會暫時中斷。</div></div><div class="modal-foot"><button class="btn btn-primary" data-action="close-modal">知道了</button></div></div>';
      modalRoot.classList.add('open');
    } catch (e) {
      toast('送出重新開機指令失敗：' + (e.message || e), 'error');
      closeModal();
    }
  }

  function openAddForward() {
    openModal('新增轉送規則', '將外部連接埠對應到內部裝置', '<form data-form="add-forward"><div class="modal-body"><div class="form-grid">' +
      '<div class="field span-2"><label>規則名稱</label><input name="desc" maxlength="32" required placeholder="例如 Web Server"></div>' +
      '<div class="field"><label>內部 IP 位址</label><input name="ip" required placeholder="192.168.0.100"></div>' +
      '<div class="field"><label>TCP 連接埠</label><input name="tcp" placeholder="例如 80 或 80-90"></div>' +
      '<div class="field"><label>UDP 連接埠</label><input name="udp" placeholder="例如 53"></div>' +
      '<div class="field"><label>排程</label><input name="schedule" value="ALWAYS" readonly></div>' +
      '</div></div><div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">取消</button><button type="submit" class="btn btn-primary">' + icon('plus') + '新增</button></div></form>');
  }
  function openAddFirewall() {
    var lanIp = currentLanIp();
    var prefix = lanIp.split('.').slice(0, 3).join('.');
    openModal('新增防火牆規則', '建立 IPv4 自訂規則（儲存時會送出完整規則清單）', '<form data-form="add-firewall"><div class="modal-body"><div class="form-grid">' +
      '<div class="field span-2"><label>規則名稱</label><input name="name" maxlength="32" required></div>' +
      '<div class="field"><label>來源介面</label><select name="srcInterface"><option value="WAN">WAN</option><option value="LAN">LAN</option></select></div>' +
      '<div class="field"><label>目的介面</label><select name="destInterface"><option value="LAN">LAN</option><option value="WAN">WAN</option></select></div>' +
      '<div class="field"><label>來源 IP（起始）</label><input name="srcStart" value="' + esc(prefix + '.1') + '"></div>' +
      '<div class="field"><label>來源 IP（結束）</label><input name="srcEnd" value="' + esc(prefix + '.254') + '"></div>' +
      '<div class="field"><label>目的 IP（起始）</label><input name="destStart" value="' + esc(prefix + '.1') + '"></div>' +
      '<div class="field"><label>目的 IP（結束）</label><input name="destEnd" value="' + esc(prefix + '.254') + '"></div>' +
      '<div class="field"><label>協定</label><select name="protocol"><option value="Any">Any</option><option value="TCP">TCP</option><option value="UDP">UDP</option></select></div>' +
      '<div class="field"><label>連接埠起始（TCP/UDP 用）</label><input name="portStart" value="" placeholder="例如 80"></div>' +
      '<div class="field"><label>連接埠結束（TCP/UDP 用）</label><input name="portEnd" value="" placeholder="例如 80"></div>' +
      '</div></div><div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">取消</button><button type="submit" class="btn btn-primary">' + icon('plus') + '新增規則</button></div></form>');
  }
  function openAddPriority() {
    var opts = state.clients.map(function (c, i) {
      return '<option value="' + i + '">' + esc((c.nickname || c.deviceName || c.mac) + ' (' + (c.ip || c.mac) + ')') + '</option>';
    }).join('');
    opts += '<option value="manual">手動輸入 MAC 位址…</option>';
    openModal('新增裝置限速／優先權', '選擇目前連線裝置，或手動輸入 MAC 位址', '<form data-form="add-priority"><div class="modal-body"><div class="form-grid">' +
      '<div class="field span-2"><label>連線裝置</label><select name="client">' + opts + '</select></div>' +
      '<div class="field"><label>手動 MAC（選填，上方選「手動」時必填）</label><input name="mac" placeholder="aa:bb:cc:dd:ee:ff" maxlength="17"></div>' +
      '<div class="field"><label>名稱（選填）</label><input name="name" maxlength="40" placeholder="例如客廳電視"></div>' +
      '<div class="field"><label>下載上限 (Mbps，0=不限)</label><input type="number" name="down" min="0" max="1000" step="0.1" value="0"></div>' +
      '<div class="field"><label>上傳上限 (Mbps，0=不限)</label><input type="number" name="up" min="0" max="1000" step="0.1" value="0"></div>' +
      '<div class="field"><label>優先權</label><select name="priority">' + priorityOptions(2) + '</select></div>' +
      '</div></div><div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">取消</button><button type="submit" class="btn btn-primary">' + icon('plus') + '新增</button></div></form>');
  }
  function openEditPriority(index) {
    var d = state.qos.devices[index];
    if (!d) return;
    openModal('編輯裝置限速／優先權', d.mac, '<form data-form="edit-priority" data-index="' + index + '"><div class="modal-body"><div class="form-grid">' +
      '<div class="field"><label>MAC 位址</label><input value="' + esc(d.mac) + '" disabled></div>' +
      '<div class="field"><label>名稱</label><input name="name" maxlength="40" value="' + esc(d.name || '') + '"></div>' +
      '<div class="field"><label>下載上限 (Mbps，0=不限)</label><input type="number" name="down" min="0" max="1000" step="0.1" value="' + esc(kbpsToMbpsText(d.downKbps) || '0') + '"></div>' +
      '<div class="field"><label>上傳上限 (Mbps，0=不限)</label><input type="number" name="up" min="0" max="1000" step="0.1" value="' + esc(kbpsToMbpsText(d.upKbps) || '0') + '"></div>' +
      '<div class="field"><label>優先權</label><select name="priority">' + priorityOptions(d.priority) + '</select></div>' +
      '</div></div><div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">取消</button><button type="submit" class="btn btn-primary">' + icon('save') + '儲存</button></div></form>');
  }
  function openEditClient(index) {
    var c = state.clients[index];
    if (!c) return;
    openModal('編輯裝置', c.mac, '<form data-form="edit-client" data-index="' + index + '"><div class="modal-body"><div class="form-grid">' +
      '<div class="field span-2"><label>顯示名稱 (NickName)</label><input name="nickname" maxlength="32" value="' + esc(c.nickname || '') + '" placeholder="' + esc(c.deviceName || '') + '"></div>' +
      '<div class="field span-2"><label>保留 IP (ReserveIP，留空取消)</label><input name="reserveIP" value="' + esc(c.reserveIP || '') + '" placeholder="例如 192.168.0.120"></div>' +
      '<div class="field"><label>目前 IP</label><input value="' + esc(c.ip || '') + '" disabled></div>' +
      '<div class="field"><label>連線方式</label><input value="' + esc(clientConn(c)) + '" disabled></div>' +
      '</div><div class="banner violet" style="margin-top:12px">送出時會把目前所有用戶端的 MAC、NickName、ReserveIP 一併傳送，這是舊韌體 SetClientInfo 的要求。</div></div>' +
      '<div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">取消</button><button type="submit" class="btn btn-primary">' + icon('save') + '儲存</button></div></form>');
  }
  function openBlockClient(index) {
    var c = state.clients[index];
    if (!c) return;
    var name = c.nickname || c.deviceName || c.mac;
    openModal('\u66ab\u6642\u5c01\u9396\u4e0a\u7db2', esc(name) + ' \u00b7 ' + esc(c.mac) + (c.ip ? ' \u00b7 ' + esc(c.ip) : ''), '<form data-form="block-client" data-index="' + index + '" novalidate><div class="modal-body">' +
      '<div class="banner warn"><strong>\u53ea\u5c01\u9396\u5c0d\u5916\u7db2\u969b\u7db2\u8def\u3002</strong><br>\u5c01\u9396\u671f\u9593\u6b64\u88dd\u7f6e\u4ecd\u53ef\u9023\u7dda\u5340\u7db2\uff08LAN\uff09\u8207\u8def\u7531\u5668\u7ba1\u7406\u9801\uff1b\u8def\u7531\u5668\u6703\u4ee5 MAC \u4f4d\u5740\u963b\u64cb\u5b83\u7684\u8f49\u9001\u6d41\u91cf\uff0c\u5230\u671f\u81ea\u52d5\u89e3\u9664\u3002\u8b8a\u66f4\u6216\u507d\u9020 MAC \u4f4d\u5740\u53ef\u9080\u904e\u3002</div>' +
      '<div class="form-grid" style="margin-top:14px"><div class="field span-2"><label>\u5c01\u9396\u6642\u9593</label><div style="display:flex;gap:8px;flex-wrap:wrap">' +
      '<button type="submit" name="duration" value="600" class="btn">10 \u5206\u9418</button>' +
      '<button type="submit" name="duration" value="1800" class="btn">30 \u5206\u9418</button>' +
      '<button type="submit" name="duration" value="3600" class="btn">1 \u5c0f\u6642</button></div></div>' +
      '<div class="field span-2"><label>\u81ea\u8a02\uff08\u5206\u9418\uff0c1\u201310080\uff09</label><div style="display:flex;gap:8px;align-items:center"><input type="number" name="customMinutes" min="1" max="10080" placeholder="\u4f8b\u5982 120" style="max-width:160px"><button type="submit" name="duration" value="custom" class="btn btn-primary">\u81ea\u8a02\u5c01\u9396</button></div></div></div>' +
      '<p class="traffic-hint" style="margin-top:10px">\u4e0a\u9650 7 \u5929\uff0810080 \u5206\u9418\uff09\u3002\u5c01\u9396\u72c0\u614b\u6703\u5beb\u5165\u8def\u7531\u5668\u8a2d\u5b9a\uff0c\u91cd\u958b\u6a5f\u5f8c\u4ecd\u6703\u7dad\u6301\u3002</p></div>' +
      '<div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">\u53d6\u6d88</button></div></form>');
  }
  async function doBlockClient(index, seconds, btn) {
    var c = state.clients[index];
    if (!c || !c.mac) { toast('\u627e\u4e0d\u5230\u88dd\u7f6e', 'error'); return; }
    if (!(seconds > 0) || seconds > 604800 || Math.floor(seconds) !== seconds) { toast('\u5c01\u9396\u6642\u9593\u9700\u4ecb\u65bc 1 \u5206\u9418\u5230 7 \u5929', 'error'); return; }
    if (btn) busy(btn, true, '\u8a2d\u5b9a\u4e2d\u2026');
    try {
      var res = await apiCall('block', 'add:' + c.mac.toLowerCase() + ':' + seconds + ':' + (c.ip || '-'));
      if (String(res).indexOf('ok=1') < 0) {
        var msg = String(res);
        if (msg.indexOf('invalid_mac') >= 0) msg = 'MAC \u4f4d\u5740\u683c\u5f0f\u4e0d\u6b63\u78ba';
        else if (msg.indexOf('invalid_minutes') >= 0) msg = '\u5c01\u9396\u6642\u9593\u4e0d\u6b63\u78ba';
        else if (msg.indexOf('busy') >= 0) msg = '\u8def\u7531\u5668\u5fd9\u7dda\u4e2d\uff0c\u8acb\u7a0d\u5f8c\u518d\u8a66';
        toast('\u5c01\u9396\u5931\u6557\uff1a' + msg, 'error');
        if (btn) busy(btn, false);
        return;
      }
      closeModal();
      await loadBlocks();
      if (state.page === 'clients') updateClientsTable();
      var mins = Math.round(seconds / 60);
      addEvent('\u5df2\u66ab\u6642\u5c01\u9396 ' + (c.nickname || c.deviceName || c.mac) + ' \u4e0a\u7db2 ' + mins + ' \u5206\u9418', 'warn');
      toast('\u5df2\u5c01\u9396 ' + (c.nickname || c.deviceName || c.mac) + ' \u4e0a\u7db2\uff0c' + mins + ' \u5206\u9418\u5f8c\u81ea\u52d5\u89e3\u9664', 'ok');
    } catch (e) {
      toast('\u5c01\u9396\u5931\u6557\uff1a' + (e.message || e), 'error');
      if (btn) busy(btn, false);
    }
  }
  async function doUnblockClient(btn, index) {
    var c = state.clients[index];
    if (!c || !c.mac) return;
    if (btn) busy(btn, true, '\u89e3\u9664\u4e2d\u2026');
    try {
      var res = await apiCall('block', 'remove:' + c.mac.toLowerCase());
      if (String(res).indexOf('ok=1') < 0) {
        toast('\u89e3\u9664\u5c01\u9396\u5931\u6557\uff1a' + String(res), 'error');
        if (btn) busy(btn, false);
        return;
      }
      await loadBlocks();
      if (state.page === 'clients') updateClientsTable();
      addEvent('\u5df2\u89e3\u9664 ' + (c.nickname || c.deviceName || c.mac) + ' \u4e0a\u7db2\u5c01\u9396', 'ok');
      toast('\u5df2\u89e3\u9664\u4e0a\u7db2\u5c01\u9396', 'ok');
    } catch (e) {
      toast('\u89e3\u9664\u5c01\u9396\u5931\u6557\uff1a' + (e.message || e), 'error');
      if (btn) busy(btn, false);
    }
  }
  function openAddLease() {
    var opts = state.clients.filter(function (c) { return !c.reserveIP; }).map(function (c) {
      return '<option value="' + state.clients.indexOf(c) + '">' + esc((c.nickname || c.deviceName || c.mac) + ' · ' + (c.ip || '—')) + '</option>';
    }).join('');
    openModal('新增靜態租約', '選擇裝置並指定要保留的 IP 位址', '<form data-form="add-lease"><div class="modal-body"><div class="form-grid">' +
      '<div class="field span-2"><label>裝置</label><select name="client" required>' + (opts || '<option value="">沒有可保留的裝置</option>') + '</select></div>' +
      '<div class="field span-2"><label>保留 IP</label><input name="reserveIP" required placeholder="例如 192.168.0.120"></div>' +
      '</div></div><div class="modal-foot"><button type="button" class="btn btn-ghost" data-action="close-modal">取消</button><button type="submit" class="btn btn-primary">' + icon('plus') + '新增保留</button></div></form>');
  }
  function openFactoryModal() {
    openModal('回復原廠預設', '這會清除路由器所有設定，且無法從此介面復原。', '<div class="modal-body"><div class="banner warn"><strong>確定要清除所有設定嗎？</strong><br>Wi-Fi、密碼、LAN/WAN、防火牆與自訂 rootfs 以外的設定都會重設。</div></div>' +
      '<div class="modal-foot"><button class="btn btn-ghost" data-action="close-modal">取消</button><button class="btn btn-danger" data-action="confirm-factory">' + icon('trash') + '我確定，回復原廠</button></div>');
  }

  /* ================= Event Delegation ================= */
  document.addEventListener('click', async function (ev) {
    var navBtn = ev.target.closest('[data-action="navigate"]');
    if (navBtn) {
      ev.preventDefault();
      navigate(navBtn.getAttribute('data-page'));
      return;
    }
    var el = ev.target.closest('[data-action]');
    if (!el) return;
    var action = el.getAttribute('data-action');
    if (action === 'close-modal') { closeModal(); return; }
    if (action === 'refresh') { refreshPage(); return; }
    if (action === 'reset-traffic') { state.trafficMon = newTrafficMon(); updateTrafficUI(); if (state.page === 'clients') startTrafficPolling(); toast('裝置流量累計已重設', 'success'); return; }
    if (action === 'mode-switch') { openModeSwitchModal(el.getAttribute('data-mode')); return; }
    if (action === 'confirm-mode-switch') { await doModeSwitch(el.getAttribute('data-mode'), el); return; }
    if (action === 'reboot') { openRebootModal(); return; }
    if (action === 'confirm-reboot') { doReboot(el); return; }
    if (action === 'logout') {
      try { await hnap('Logout', ''); } catch (e) {}
      sessionExpired();
      return;
    }
    if (action === 'reveal-input') {
      var wrap = el.closest('.input-wrap');
      var inp = wrap && wrap.querySelector('input');
      if (inp) inp.type = inp.type === 'password' ? 'text' : 'password';
      return;
    }
    if (action === 'wan-type') {
      state.selectedWanType = el.getAttribute('data-type');
      renderPage();
      return;
    }
    if (action === 'change-wan-ip' || action === 'renew-wan') {
      openChangeWanIpModal();
      return;
    }
    if (action === 'confirm-change-wan-ip') {
      await doChangeWanIp(el);
      return;
    }
    if (action === 'save-internet') { saveInternet(el); return; }
    if (action === 'save-lan') { saveLan(el, false); return; }
    if (action === 'confirm-save-lan') { closeModal(); saveLan(el, true); return; }
    if (action === 'save-wifi') { saveWifi(el.getAttribute('data-key')); return; }
    if (action === 'wps-pair') { openWpsConfirmModal(); return; }
    if (action === 'confirm-wps') { await startWpsPairing(el); return; }
    if (action === 'wifi-restart') {
      runTool('wifi_restart');
      return;
    }
    if (action === 'save-forwarding') { saveForwarding(false); return; }
    if (action === 'add-forward') { openAddForward(); return; }
    if (action === 'delete-forward') {
      ev.preventDefault();
      var fi = Number(el.getAttribute('data-index'));
      if (!isNaN(fi)) { state.forwarding.splice(fi, 1); saveForwarding(false); }
      return;
    }
    if (action === 'save-firewall') { saveFirewall(false); return; }
    if (action === 'add-firewall') { openAddFirewall(); return; }
    if (action === 'delete-firewall') {
      var fri = Number(el.getAttribute('data-index'));
      if (!isNaN(fri)) { state.firewall.rules.splice(fri, 1); saveFirewall(false); }
      return;
    }
    if (action === 'save-qos') { saveQos(el); return; }
    if (action === 'add-priority') { openAddPriority(); return; }
    if (action === 'edit-priority') {
      var epi = Number(el.getAttribute('data-index'));
      if (!isNaN(epi)) openEditPriority(epi);
      return;
    }
    if (action === 'delete-priority') {
      var qi = Number(el.getAttribute('data-index'));
      if (!isNaN(qi)) removeDeviceLimit(qi);
      return;
    }
    if (action === 'filfer-clients') return;
    if (action === 'filter-clients') {
      state.filters.clients = el.getAttribute('data-filter') || 'all';
      renderPage();
      return;
    }
    if (action === 'block-client') {
      openBlockClient(Number(el.getAttribute('data-index')));
      return;
    }
    if (action === 'unblock-client') {
      await doUnblockClient(el, Number(el.getAttribute('data-index')));
      return;
    }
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
    }
    if (action === 'edit-client') {
      openEditClient(Number(el.getAttribute('data-index')));
      return;
    }
    if (action === 'add-lease') { openAddLease(); return; }
    if (action === 'delete-lease') {
      var li = Number(el.getAttribute('data-index'));
      if (!isNaN(li) && state.clients[li]) {
        var c = state.clients[li];
        await saveClient(li, c.nickname || '', '');
      }
      return;
    }
    if (action === 'wf-method') {
      state.webfilter.method = el.getAttribute('data-method') === 'ALLOW' ? 'ALLOW' : 'DENY';
      await saveWebFilter(true);
      return;
    }
    if (action === 'remove-domain') {
      var ui = Number(el.getAttribute('data-index'));
      if (!isNaN(ui)) { state.webfilter.urls.splice(ui, 1); await saveWebFilter(true); }
      return;
    }
    if (action === 'save-webfilter') { await saveWebFilter(false); return; }
    if (action === 'run-tool') { runTool(el.getAttribute('data-tool'), el); return; }
    if (action === 'confirm-tool') {
      closeModal();
      await executeTool(el.getAttribute('data-tool'), '', null);
      return;
    }
    if (action === 'clear-terminal') {
      state.toolLog = [{ cls: 'dim', text: '主控台已清除。' }];
      saveToolLog();
      updateTerminal();
      return;
    }
    if (action === 'backup-config') { backupConfig(); return; }
    if (action === 'firmware-check') {
      toast('目前韌體 v' + (state.device.firmwareVersion || state.firmware.version || '3.15') + '（DIR-822 自訂韌體），未連線至 D-Link 更新伺服器', 'ok');
      return;
    }
    if (action === 'factory-reset') { openFactoryModal(); return; }
    if (action === 'confirm-factory') {
      if (el.dataset.confirm !== 'yes') {
        el.dataset.confirm = 'yes';
        el.textContent = '再按一次確認回復原廠';
        return;
      }
      busy(el, true, '傳送中…');
      try {
        await hnapSet('SetFactoryDefault', '');
        addEvent('已送出回復原廠指令', 'warn');
        toast('已送出回復原廠指令，路由器將重新啟動', 'warn');
        closeModal();
      } catch (e) { toast('執行失敗：' + (e.message || e), 'error'); busy(el, false); }
      return;
    }
    if (action === 'clear-events') {
      state.events = [];
      saveEvents();
      renderPage();
      return;
    }
  });

  document.addEventListener('change', async function (ev) {
    var el = ev.target;
    if (el && el.matches && el.matches('[data-model]')) {
      var model = el.getAttribute('data-model');
      if (isBridgeMode() && /^(network|routerLan|advNetwork)\./.test(model)) {
        toast('橋接 / AP 模式下 LAN 設定為唯讀', 'error');
        renderPage();
        return;
      }
      var val = el.type === 'checkbox' ? el.checked : el.value;
      setPath(model, val);
      if (model.indexOf('forwarding.') === 0) {
        await saveForwarding(false);
      }
    }
  });

  document.addEventListener('input', function (ev) {
    var el = ev.target;
    if (el && el.id === 'clientSearch') {
      state.filters.search = el.value;
      if (state.page === 'clients') updateClientsTable();
    }
  });

  document.addEventListener('submit', async function (ev) {
    var form = ev.target;
    if (!form || !form.matches || !form.matches('form[data-form]')) return;
    ev.preventDefault();
    var kind = form.getAttribute('data-form');
    var fd = new FormData(form);
    if (kind === 'add-forward') {
      var ip = String(fd.get('ip') || '').trim();
      var desc = String(fd.get('desc') || '').trim();
      var tcp = String(fd.get('tcp') || '').trim();
      var udp = String(fd.get('udp') || '').trim();
      if (!ipValid(ip)) { toast('內部 IP 格式不正確', 'error'); return; }
      if (!tcp && !udp) { toast('請至少填寫 TCP 或 UDP 連接埠', 'error'); return; }
      if (!/^\d+(-\d+)?(,\s*\d+(-\d+)?)*$/.test((tcp || udp).replace(/\s/g, ''))) { toast('連接埠格式不正確', 'error'); return; }
      state.forwarding.push({ enabled: true, desc: desc, ip: ip, tcp: tcp, udp: udp, schedule: String(fd.get('schedule') || 'ALWAYS') });
      closeModal();
      await saveForwarding(false);
      return;
    }
    if (kind === 'add-firewall') {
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
        if (!/^\d+$/.test(portStart) || !/^\d+$/.test(portEnd)) { toast('連接埠格式不正確', 'error'); return; }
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
    }
    if (kind === 'block-client') {
      var bi = Number(form.getAttribute('data-index'));
      var dur = ev.submitter ? String(ev.submitter.getAttribute('value') || '') : String(fd.get('duration') || '');
      if (document.activeElement && document.activeElement.name === 'customMinutes' && dur !== 'custom') dur = 'custom';
      var sec = 0;
      if (dur === 'custom') {
        var mins = Number(String(fd.get('customMinutes') || '').trim());
        if (!isFinite(mins) || Math.floor(mins) !== mins || mins < 1 || mins > 10080) { toast('\u81ea\u8a02\u5206\u9418\u6578\u9700\u70ba 1\u201310080 \u7684\u6574\u6578', 'error'); return; }
        sec = mins * 60;
      } else if (dur === '600' || dur === '1800' || dur === '3600') {
        sec = Number(dur);
      } else {
        toast('\u8acb\u9078\u64c7\u6216\u8f38\u5165\u5c01\u9396\u6642\u9593', 'error'); return;
      }
      await doBlockClient(bi, sec, ev.submitter || null);
      return;
    }
    if (kind === 'add-schedule') {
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
    if (kind === 'edit-client') {
      var idx = Number(form.getAttribute('data-index'));
      var ok = await saveClient(idx, String(fd.get('nickname') || '').trim(), String(fd.get('reserveIP') || '').trim());
      if (ok) closeModal();
      return;
    }
    if (kind === 'add-lease') {
      var ci = Number(fd.get('client'));
      var rip = String(fd.get('reserveIP') || '').trim();
      if (!state.clients[ci]) { toast('請選擇裝置', 'error'); return; }
      var ok2 = await saveClient(ci, state.clients[ci].nickname || '', rip);
      if (ok2) closeModal();
      return;
    }
    if (kind === 'add-priority') {
      var pci = fd.get('client');
      var c = pci === 'manual' ? null : state.clients[Number(pci)];
      var mac = String(fd.get('mac') || '').trim() || (c ? (c.mac || '') : '');
      var nm = String(fd.get('name') || '').trim() || (c ? (c.nickname || c.deviceName || c.mac || '') : '');
      var subp = ev.submitter || form.querySelector('button[type="submit"]');
      if (await applyDeviceLimit(mac, nm, fd.get('down'), fd.get('up'), fd.get('priority'), subp)) closeModal();
      return;
    }
    if (kind === 'edit-priority') {
      var ei = Number(form.getAttribute('data-index'));
      var ed = state.qos.devices[ei];
      if (!ed) { toast('找不到裝置設定', 'error'); return; }
      var sube = ev.submitter || form.querySelector('button[type="submit"]');
      if (await applyDeviceLimit(ed.mac, String(fd.get('name') || '').trim() || ed.name, fd.get('down'), fd.get('up'), fd.get('priority'), sube)) closeModal();
      return;
    }
    if (kind === 'add-domain') {
      var dom = String(fd.get('domain') || '').trim();
      if (!dom) { toast('請輸入網域', 'error'); return; }
      if (!domainValid(dom)) { toast('網域格式不正確（僅允許英數字、點、連字號、底線與 *）', 'error'); return; }
      if (state.webfilter.urls.length >= 24) { toast('網站過濾清單最多 24 筆', 'error'); return; }
      if (state.webfilter.urls.indexOf(dom) >= 0) { toast('此網域已在清單中', 'error'); return; }
      state.webfilter.urls.push(dom);
      await saveWebFilter(true);
      return;
    }
    if (kind === 'run-tool-target') {
      var tool = form.getAttribute('data-tool');
      var target = String(fd.get('target') || '').trim();
      await executeTool(tool, target, null);
      return;
    }
    if (kind === 'admin-password') {
      var np = String(fd.get('newPassword') || '');
      var cp = String(fd.get('confirmPassword') || '');
      await changePassword(np, cp, form);
      return;
    }
  });

  /* ================= Boot ================= */
  var menuBtn = document.getElementById('menuBtn');
  if (menuBtn) menuBtn.addEventListener('click', function () {
    if (sidebar) sidebar.classList.toggle('open');
    if (scrim) scrim.classList.toggle('open');
  });
  if (scrim) scrim.addEventListener('click', menuClose);
  if (modalRoot) modalRoot.addEventListener('click', function (ev) {
    if (ev.target === modalRoot) closeModal();
  });
  document.addEventListener('keydown', function (ev) {
    if (ev.key === 'Escape') closeModal();
  });
  var quickReboot = document.getElementById('quickReboot');
  if (quickReboot) quickReboot.addEventListener('click', openRebootModal);
  var logoutBtn = document.getElementById('logoutBtn');
  if (logoutBtn) logoutBtn.addEventListener('click', async function (ev) {
    ev.preventDefault();
    try { await hnap('Logout', ''); } catch (e) {}
    sessionExpired();
  });
  var refreshTopBtn = document.getElementById('refreshBtn');
  if (refreshTopBtn) refreshTopBtn.addEventListener('click', refreshPage);
  window.addEventListener('resize', function () {
    if (state.page === 'dashboard') drawTrafficChart();
  });
  addEvent('LikeJ 控制台已登入', 'ok');
  renderNav();
  navigate('dashboard');
})();