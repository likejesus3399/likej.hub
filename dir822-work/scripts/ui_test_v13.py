import socket, base64, os, hashlib, struct, json, time, subprocess, urllib.request, pathlib, shutil, sys
from urllib.parse import quote, unquote
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
PORT=9334
CHROME=r'C:\Program Files\Google\Chrome\Application\chrome.exe'
ud=r'C:\Users\likejesus\AppData\Local\Temp\opencode\chrometest_v13'
shutil.rmtree(ud, ignore_errors=True)
class WS:
    def __init__(self, url):
        assert url.startswith('ws://')
        hostport, path = url[5:].split('/',1); path='/'+path
        host, port = hostport.split(':')
        self.s = socket.create_connection((host, int(port)), timeout=15)
        key = base64.b64encode(os.urandom(16)).decode()
        req = ('GET %s HTTP/1.1\r\nHost: %s\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: %s\r\nSec-WebSocket-Version: 13\r\n\r\n' % (path, hostport, key))
        self.s.sendall(req.encode())
        buf=b''
        while b'\r\n\r\n' not in buf:
            d=self.s.recv(4096)
            if not d: raise RuntimeError('ws handshake closed')
            buf+=d
        head, rest = buf.split(b'\r\n\r\n',1)
        if b' 101 ' not in head.split(b'\r\n')[0]: raise RuntimeError('ws handshake failed')
        self.buf=rest; self.id=0; self.events=[]
    def _read(self, n):
        while len(self.buf)<n:
            d=self.s.recv(65536)
            if not d: raise RuntimeError('ws closed')
            self.buf+=d
        out=self.buf[:n]; self.buf=self.buf[n:]; return out
    def send_text(self, text):
        data=text.encode('utf-8'); mask=os.urandom(4); hdr=bytearray([0x81]); n=len(data)
        if n<126: hdr.append(0x80|n)
        elif n<65536: hdr.append(0x80|126); hdr+=struct.pack('>H', n)
        else: hdr.append(0x80|127); hdr+=struct.pack('>Q', n)
        hdr+=mask
        self.s.sendall(bytes(hdr)+bytes(b ^ mask[i%4] for i,b in enumerate(data)))
    def recv_text(self):
        frags=[]
        while True:
            h=self._read(2); fin=h[0]&0x80; op=h[0]&0x0f; masked=h[1]&0x80; ln=h[1]&0x7f
            if ln==126: ln=struct.unpack('>H', self._read(2))[0]
            elif ln==127: ln=struct.unpack('>Q', self._read(8))[0]
            mask=self._read(4) if masked else None
            payload=self._read(ln)
            if mask: payload=bytes(b ^ mask[i%4] for i,b in enumerate(payload))
            if op==0x9:
                m=os.urandom(4); self.s.sendall(bytes([0x8A, 0x80|len(payload)])+m+bytes(b^m[i%4] for i,b in enumerate(payload))); continue
            if op==0x8: raise RuntimeError('ws close frame')
            if op in (0x1,0x0):
                frags.append(payload)
                if fin: return b''.join(frags).decode('utf-8','replace')
    def call(self, method, params=None):
        self.id+=1; myid=self.id
        self.send_text(json.dumps({'id':myid,'method':method,'params':params or {}}))
        while True:
            msg=json.loads(self.recv_text())
            if msg.get('id')==myid:
                if 'error' in msg: raise RuntimeError(method+' error '+repr(msg['error']))
                return msg.get('result',{})
            self.events.append(msg)
    def eval(self, expr):
        r=self.call('Runtime.evaluate', {'expression':expr,'returnByValue':True,'awaitPromise':True})
        res=r.get('result',{})
        if res.get('subtype')=='error' or 'exceptionDetails' in r: raise RuntimeError('eval error: '+repr(r)[:800])
        return res.get('value')
def wait_js(ws, expr, timeout=15):
    end=time.time()+timeout
    while time.time()<end:
        try:
            if ws.eval(expr): return True
        except Exception: pass
        time.sleep(0.25)
    return False
def api_list():
    c=RouterClient(); c.login()
    return c.get('/likej/api.php?action=block&target=list').text.strip()
def api_get_raw(action, target=''):
    c=RouterClient(); c.login()
    u='/likej/api.php?action='+action
    if target!='': u+='&target='+target
    return c.get(u).text.strip()
def sched_list():
    return api_get_raw('schedule','list')
_qcli=None
def api_qos(target):
    global _qcli
    if _qcli is None:
        _qcli=RouterClient(); _qcli.login()
    return _qcli.get('/likej/api.php?action=qos&target='+quote(target, safe='')).text.strip()
def qos_status():
    return api_qos('status')
def wait_qos(pred, timeout=15):
    end=time.time()+timeout; txt=''
    while time.time()<end:
        try: txt=api_qos('status')
        except Exception as e: txt=str(e)
        if pred(txt): return txt
        time.sleep(0.4)
    return txt
def qos_cleanup():
    try:
        st=qos_status()
        for ln in st.replace('\r','').splitlines():
            if ln.startswith('device='):
                mac=ln[7:].split('|')[0]
                if mac: api_qos('remove|'+mac); time.sleep(0.7)
        api_qos('settings|0|0|0|1|2'); time.sleep(1.2)
    except Exception as e:
        print('qos cleanup error', e)
def cleanup_schedules():
    for _ in range(5):
        txt=sched_list(); found=False
        for ln in txt.replace('\r','').splitlines():
            if ln.startswith('schedule='):
                sid=ln[9:].split('|')[0]
                if sid.isdigit():
                    api_get_raw('schedule','remove:'+sid)
                    time.sleep(1.2); found=True
        if not found: return
try:
    cleanup_schedules()
except Exception as e:
    print('precleanup schedule error', e)
try:
    qos_cleanup()
except Exception as e:
    print('precleanup qos error', e)
chrome=subprocess.Popen([CHROME,'--headless=new','--disable-gpu','--no-sandbox','--no-first-run','--no-default-browser-check','--remote-debugging-port=%d'%PORT,'--user-data-dir='+ud,'--window-size=1440,1200','about:blank'], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
ws=None
ok=True
def chk(name, cond, extra=''):
    global ok
    if not cond: ok=False
    print(('PASS' if cond else 'FAIL'), name, str(extra)[:260])
try:
    targets=None
    for _ in range(60):
        try:
            with urllib.request.urlopen('http://127.0.0.1:%d/json/list'%PORT, timeout=2) as r: targets=json.loads(r.read().decode())
            if targets: break
        except Exception: time.sleep(0.5)
    page=next(t for t in targets if t.get('type')=='page')
    ws=WS(page['webSocketDebuggerUrl'])
    ws.call('Page.enable'); ws.call('Runtime.enable'); ws.call('Log.enable')
    ws.call('Page.navigate', {'url':'http://192.168.0.1/likej/login.htm'})
    wait_js(ws, "document.readyState==='complete' && !!document.getElementById('password')")
    ws.eval("document.getElementById('password').value='59203399'; document.getElementById('loginForm').dispatchEvent(new Event('submit',{cancelable:true,bubbles:true})); true")
    chk('login redirect', wait_js(ws, "location.pathname==='/likej/index.htm' && !!document.querySelector('.nav-item[data-page=\"clients\"]')", 25))
    chk('LikeJ branding', ws.eval("document.title.indexOf('LikeJ')===0 && document.querySelector('.brand-text strong') && document.querySelector('.brand-text strong').textContent==='LikeJ' && document.body.innerText.indexOf('NEXUS')<0 && location.pathname.indexOf('/nexus/')<0"))
    ws.eval("document.querySelector('.nav-item[data-page=\"clients\"]').click(); true")
    chk('clients page loaded', wait_js(ws, "document.body.innerText.indexOf('暫時封鎖')>=0", 15))
    chk('initial no block', 'block=' not in api_list(), api_list())
    # empty custom
    ws.eval("document.querySelector('[data-action=\"block-client\"]').click(); true")
    chk('modal open', wait_js(ws, "!!document.querySelector('form[data-form=\"block-client\"]')"))
    ws.eval("document.querySelector('form[data-form=\"block-client\"] button[name=\"duration\"][value=\"custom\"]').click(); true")
    chk('empty custom rejected', wait_js(ws, "document.body.innerText.indexOf('自訂分鐘數需為 1–10080 的整數')>=0", 4) and ws.eval("!!document.querySelector('form[data-form=\"block-client\"]')"))
    ws.eval("document.querySelector('form[data-form=\"block-client\"] input[name=\"customMinutes\"]').value='0'; document.querySelector('form[data-form=\"block-client\"] button[name=\"duration\"][value=\"custom\"]').click(); true")
    chk('zero custom rejected', wait_js(ws, "!!document.querySelector('form[data-form=\"block-client\"]') && document.body.innerText.indexOf('自訂分鐘數需為 1–10080 的整數')>=0", 4))
    chk('still no block after invalid', 'block=' not in api_list())
    # custom 1 minute
    ws.eval("document.querySelector('form[data-form=\"block-client\"] input[name=\"customMinutes\"]').value='1'; document.querySelector('form[data-form=\"block-client\"] button[name=\"duration\"][value=\"custom\"]').click(); true")
    chk('custom block active UI', wait_js(ws, "!document.querySelector('.modal') && document.body.innerText.indexOf('上網封鎖中')>=0 && !!document.querySelector('[data-action=\"unblock-client\"]') && !!document.querySelector('[data-block-remaining]')", 15))
    active=api_list()
    print('  API active:', active)
    chk('custom 60s persisted in API', 'block=ec:9a:0c:11:fb:7c|' in active and 'DONE' in active, active)
    r1=ws.eval("document.querySelector('[data-block-remaining]').textContent")
    chk('countdown text format', r1.startswith('剩餘 '), r1)
    time.sleep(2.6)
    r2=ws.eval("document.querySelector('[data-block-remaining]').textContent")
    chk('countdown ticks down', r1 != r2, r1+' -> '+r2)
    rowtext=ws.eval("document.querySelector('#clientsBody tr').innerText")
    chk('row shows blocked + unblock', '上網封鎖中' in rowtext and '解除封鎖' in rowtext, rowtext[:200])
    ws.eval("document.querySelector('[data-action=\"unblock-client\"]').click(); true")
    chk('unblock UI restored', wait_js(ws, "!!document.querySelector('[data-action=\"block-client\"]') && document.body.innerText.indexOf('上網封鎖中')<0", 15))
    time.sleep(1.5)
    chk('API cleared after unblock', 'block=' not in api_list(), api_list())
    # preset 10 min
    ws.eval("document.querySelector('[data-action=\"block-client\"]').click(); true")
    chk('modal reopen', wait_js(ws, "!!document.querySelector('form[data-form=\"block-client\"]')"))
    ws.eval("document.querySelector('form[data-form=\"block-client\"] button[name=\"duration\"][value=\"600\"]').click(); true")
    chk('preset 10m active UI', wait_js(ws, "!document.querySelector('.modal') && document.body.innerText.indexOf('上網封鎖中')>=0 && !!document.querySelector('[data-action=\"unblock-client\"]')", 15))
    p1=api_list()
    print('  API preset:', p1)
    m=p1
    sec=None
    if 'block=ec:9a:0c:11:fb:7c|' in p1:
        try: sec=int(p1.split('block=ec:9a:0c:11:fb:7c|')[1].split('|')[0])
        except Exception: pass
    chk('preset 600s in API', sec is not None and 590<=sec<=600, sec)
    ws.eval("document.querySelector('[data-action=\"unblock-client\"]').click(); true")
    chk('preset unblock UI restored', wait_js(ws, "!!document.querySelector('[data-action=\"block-client\"]') && document.body.innerText.indexOf('上網封鎖中')<0", 15))
    time.sleep(1.5)
    chk('API cleared final', 'block=' not in api_list(), api_list())

    # ---- v10 scheduled blocking UI ----
    def local_row_js(js_body):
        return "(() => { var tr=[...document.querySelectorAll('#clientsBody tr')].find(r => { var t=r.innerText; return t.indexOf('192.168.0.250')>=0 || t.toLowerCase().indexOf('ec:9a:0c:11:fb:7c')>=0 || t.indexOf('DESKTOP-8VHPAGU')>=0; }); " + js_body + " })()"
    chk('schedules card labels', ws.eval("!!document.getElementById('schedulesCard') && document.body.innerText.indexOf('排程封鎖')>=0 && !!document.querySelector('[data-action=\"sync-router-time\"]') && document.body.innerText.indexOf('路由器時間')>=0"))
    # sync router clock from browser
    ws.eval("document.querySelector('[data-action=\"sync-router-time\"]').click(); true")
    chk('sync time modal', wait_js(ws, "!!document.querySelector('.modal') && document.querySelector('.modal').innerText.indexOf('同步路由器時間')>=0 && document.body.innerText.indexOf('瀏覽器時間')>=0", 5))
    ws.eval("document.querySelector('[data-action=\"confirm-sync-time\"]').click(); true")
    chk('router time synced UI', wait_js(ws, "!document.querySelector('.modal') && !document.getElementById('routerTimeText').textContent.startsWith('2000')", 12))
    rt_ui=ws.eval("document.getElementById('routerTimeText').textContent")
    rt_api=api_get_raw('time','1')
    print('  router time UI:', rt_ui, '| api:', rt_api.replace('\n',' '))
    chk('router time API current', 'time=' in rt_api and 'time=2000-' not in rt_api, rt_api.replace('\n',' ')[:120])
    # open add schedule for local client
    clicked=ws.eval(local_row_js("var b=tr && tr.querySelector('[data-action=\"schedule-client\"]'); if(b){b.click(); return true;} return false;"))
    chk('local schedule button clicked', clicked)
    chk('schedule modal open', wait_js(ws, "!!document.querySelector('form[data-form=\"add-schedule\"]')", 6))
    defaults=ws.eval("(() => { var f=document.querySelector('form[data-form=\"add-schedule\"]'); return {days:[...f.querySelectorAll('input[name=\"days\"]:checked')].length, start:f.querySelector('input[name=\"start\"]').value, end:f.querySelector('input[name=\"end\"]').value, enabled:f.querySelector('input[name=\"enabled\"]').checked}; })()")
    chk('schedule defaults values', defaults.get('days')==7 and defaults.get('start')=='22:00' and defaults.get('end')=='07:00' and defaults.get('enabled') is True, defaults)
    # validation: no weekday
    ws.eval("(() => { var f=document.querySelector('form[data-form=\"add-schedule\"]'); f.querySelectorAll('input[name=\"days\"]').forEach(x=>x.checked=false); f.querySelector('button[type=\"submit\"]').click(); return true; })()")
    chk('schedule no day rejected', wait_js(ws, "!!document.querySelector('form[data-form=\"add-schedule\"]') && document.body.innerText.indexOf('請至少選擇一天')>=0", 4))
    # validation: same start/end
    ws.eval("(() => { var f=document.querySelector('form[data-form=\"add-schedule\"]'); f.querySelectorAll('input[name=\"days\"]').forEach(x=>x.checked=true); f.querySelector('input[name=\"start\"]').value='10:00'; f.querySelector('input[name=\"end\"]').value='10:00'; f.querySelector('button[type=\"submit\"]').click(); return true; })()")
    chk('schedule same time rejected', wait_js(ws, "!!document.querySelector('form[data-form=\"add-schedule\"]') && document.body.innerText.indexOf('開始與結束時間不可相同')>=0", 4))
    chk('no schedule persisted after invalid', 'schedule=' not in sched_list(), sched_list()[:120])
    # submit active overnight schedule (23:00 -> 22:59 every day)
    ws.eval("(() => { var f=document.querySelector('form[data-form=\"add-schedule\"]'); f.querySelector('input[name=\"start\"]').value='23:00'; f.querySelector('input[name=\"end\"]').value='22:59'; f.querySelector('button[type=\"submit\"]').click(); return true; })()")
    chk('schedule created UI', wait_js(ws, "!document.querySelector('.modal') && !!document.querySelector('#schedulesCard tbody tr')", 12))
    chk('schedule active UI', wait_js(ws, "(() => { var r=document.querySelector('#schedulesCard tbody tr'); var d=[...document.querySelectorAll('#clientsBody tr')].find(x=>x.innerText.indexOf('排程封鎖中')>=0); return !!r && r.innerText.indexOf('跨日')>=0 && r.innerText.indexOf('啟用')>=0 && r.innerText.indexOf('封鎖中')>=0 && !!d; })()", 18))
    srow=ws.eval("document.querySelector('#schedulesCard tbody tr').innerText")
    chk('schedule row shows overnight active', '跨日' in srow and '啟用' in srow and '封鎖中' in srow and '停用' in srow, srow.replace('\n',' | '))
    drow=ws.eval(local_row_js("return tr ? tr.innerText : '';"))
    chk('device row schedule badge', '排程封鎖中' in drow and '排程' in drow, drow.replace('\n',' | ')[:220])
    sl=sched_list()
    print('  API schedule active:', sl.replace('\n',' ; ')[:220])
    chk('schedule API persisted+active', 'schedule=' in sl and 'ec:9a:0c:11:fb:7c|1234567|1380|1379|1' in sl and 'active=' in sl and 'ec:9a:0c:11:fb:7c' in sl, sl.replace('\n',' ; ')[:220])
    # union with temporary block on same MAC
    ws.eval(local_row_js("var b=tr && tr.querySelector('[data-action=\"block-client\"]'); if(b){b.click(); return true;} return false;"))
    chk('block modal open for union', wait_js(ws, "!!document.querySelector('form[data-form=\"block-client\"]')", 5))
    ws.eval("document.querySelector('form[data-form=\"block-client\"] button[name=\"duration\"][value=\"600\"]').click(); true")
    chk('temp+schedule both shown', wait_js(ws, "(() => { var tr=[...document.querySelectorAll('#clientsBody tr')].find(r=>r.innerText.indexOf('192.168.0.250')>=0 || r.innerText.toLowerCase().indexOf('ec:9a:0c:11:fb:7c')>=0); var t=tr?tr.innerText:''; return !document.querySelector('.modal') && t.indexOf('上網封鎖中')>=0 && t.indexOf('排程封鎖中')>=0 && !!tr.querySelector('[data-action=\"unblock-client\"]'); })()", 15))
    chk('API has temp and schedule active', 'block=ec:9a:0c:11:fb:7c|' in api_list() and 'active=' in sched_list())
    ws.eval(local_row_js("var b=tr && tr.querySelector('[data-action=\"unblock-client\"]'); if(b){b.click(); return true;} return false;"))
    chk('temp unblock keeps schedule', wait_js(ws, "(() => { var tr=[...document.querySelectorAll('#clientsBody tr')].find(r=>r.innerText.indexOf('192.168.0.250')>=0 || r.innerText.toLowerCase().indexOf('ec:9a:0c:11:fb:7c')>=0); var t=tr?tr.innerText:''; return t.indexOf('上網封鎖中')<0 && t.indexOf('排程封鎖中')>=0; })()", 15))
    time.sleep(1.5)
    chk('API temp removed, schedule remains', 'block=' not in api_list() and 'active=' in sched_list())
    # toggle off
    ws.eval("document.querySelector('[data-action=\"toggle-schedule\"]').click(); true")
    chk('schedule disabled UI', wait_js(ws, "(() => { var r=document.querySelector('#schedulesCard tbody tr'); i=document.body.innerText; return !!r && r.innerText.indexOf('停用')>=0 && r.innerText.indexOf('封鎖中')<0 && i.indexOf('排程封鎖中')<0; })()", 15))
    sl2=sched_list()
    chk('schedule disabled API/inactive', 'ec:9a:0c:11:fb:7c|1234567|1380|1379|0' in sl2 and 'active=' not in sl2, sl2.replace('\n',' ; ')[:220])
    # toggle on
    ws.eval("document.querySelector('[data-action=\"toggle-schedule\"]').click(); true")
    chk('schedule re-enabled active', wait_js(ws, "(() => { var r=document.querySelector('#schedulesCard tbody tr'); return !!r && r.innerText.indexOf('啟用')>=0 && r.innerText.indexOf('封鎖中')>=0 && document.body.innerText.indexOf('排程封鎖中')>=0; })()", 15))
    # delete
    ws.eval("document.querySelector('[data-action=\"delete-schedule\"]').click(); true")
    chk('delete schedule confirm modal', wait_js(ws, "!!document.querySelector('[data-action=\"confirm-delete-schedule\"]') && document.querySelector('.modal').innerText.indexOf('確定要刪除此排程嗎')>=0", 5))
    ws.eval("document.querySelector('[data-action=\"confirm-delete-schedule\"]').click(); true")
    chk('schedule removed UI', wait_js(ws, "!document.querySelector('.modal') && document.body.innerText.indexOf('尚未建立排程')>=0 && document.body.innerText.indexOf('排程封鎖中')<0", 18))
    time.sleep(1)
    sl3=sched_list()
    chk('schedule API empty cleanup', 'schedule=' not in sl3 and 'active=' not in sl3 and 'DONE' in sl3, sl3.replace('\n',' ; ')[:180])

    # ---- v10 WAN IP change UI ----
    ws.eval("document.querySelector('.nav-item[data-page=\"internet\"]').click(); true")
    chk('internet page loaded', wait_js(ws, "!!document.querySelector('[data-action=\"change-wan-ip\"]') && document.body.innerText.indexOf('實際 WAN 類型')>=0", 15))
    ipage=ws.eval("document.body.innerText")
    chk('internet actual DHCP + button', '實際 WAN 類型' in ipage and 'DHCP 自動取得' in ipage and '強制更換外網 IP' in ipage and '固定 IP 不支援更換外網 IP' not in ipage, ipage[ipage.find('實際 WAN 類型'):ipage.find('實際 WAN 類型')+160].replace('\n',' | '))
    ws.eval("document.querySelector('[data-action=\"change-wan-ip\"]').click(); true")
    chk('DHCP change IP modal warning', wait_js(ws, "!!document.querySelector('[data-action=\"confirm-change-wan-ip\"]') && document.querySelector('.modal').innerText.indexOf('WAN 會短暫中斷')>=0 && document.querySelector('.modal').innerText.indexOf('ISP 可能仍分配相同 IP')>=0 && document.querySelector('.modal').innerText.indexOf('DHCP 自動取得')>=0 && document.querySelector('.modal').innerText.indexOf('重新啟動 WAN')>=0", 5))
    ws.eval("document.querySelector('.modal [data-action=\"close-modal\"]').click(); true")
    chk('WAN modal closed', wait_js(ws, "!document.querySelector('.modal')", 5))
    # install mock fetch helper
    ws.eval(r"""(() => {
      if (!window.__origFetch) window.__origFetch = window.fetch.bind(window);
      window.__installFakeWan = function(type, ip) {
        window.__wanCalls = [];
        window.__fakeWan = { type: type, ip: ip };
        window.fetch = async function(url, opts) {
          var body = opts && typeof opts.body === 'string' ? opts.body : '';
          if (String(url).indexOf('/HNAP1/') >= 0) {
            var am = /<soap:Body><([A-Za-z0-9_]+)/.exec(body);
            var action = am ? am[1] : '';
            if (action === 'RenewWanConnection') {
              var actm = /<Action>([^<]+)<\/Action>/.exec(body);
              window.__wanCalls.push(actm ? actm[1] : '?');
              if (actm && actm[1] === 'PPPoEConnect') window.__fakeWan.ip = '198.51.100.20';
              return new Response('<?xml version="1.0"?><soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body><RenewWanConnectionResponse xmlns="http://purenetworks.com/HNAP1/"><RenewWanConnectionResult>OK</RenewWanConnectionResult></RenewWanConnectionResponse></soap:Body></soap:Envelope>', {status:200, headers:{'Content-Type':'text/xml'}});
            }
            if (action === 'GetWanSettings') {
              var x = '<?xml version="1.0"?><soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body><GetWanSettingsResponse xmlns="http://purenetworks.com/HNAP1/"><GetWanSettingsResult>OK</GetWanSettingsResult><Type>' + window.__fakeWan.type + '</Type><IPAddress>' + window.__fakeWan.ip + '</IPAddress><SubnetMask>255.255.255.0</SubnetMask><Gateway>198.51.100.1</Gateway><MacAddress>AA:BB:CC:DD:EE:FF</MacAddress><MTU>1492</MTU></GetWanSettingsResponse></soap:Body></soap:Envelope>';
              return new Response(x, {status:200, headers:{'Content-Type':'text/xml'}});
            }
            if (action === 'GetCurrentInternetStatus') {
              return new Response('<?xml version="1.0"?><soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body><GetCurrentInternetStatusResponse xmlns="http://purenetworks.com/HNAP1/"><GetCurrentInternetStatusResult>OK</GetCurrentInternetStatusResult></GetCurrentInternetStatusResponse></soap:Body></soap:Envelope>', {status:200, headers:{'Content-Type':'text/xml'}});
            }
            if (action === 'GetWanStatus') {
              return new Response('<?xml version="1.0"?><soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body><GetWanStatusResponse xmlns="http://purenetworks.com/HNAP1/"><GetWanStatusResult>OK</GetWanStatusResult><Status>CONNECTED</Status></GetWanStatusResponse></soap:Body></soap:Envelope>', {status:200, headers:{'Content-Type':'text/xml'}});
            }
          }
          return window.__origFetch(url, opts);
        };
      };
      window.__restoreFetch = function() { if (window.__origFetch) window.fetch = window.__origFetch; };
      return true;
    })()""")
    # PPPoE mocked end-to-end UI flow
    ws.eval("window.__installFakeWan('PPPoE','198.51.100.10'); true")
    ws.eval("document.querySelector('[data-action=\"refresh\"]').click(); true")
    chk('PPPoE detected as actual type', wait_js(ws, "document.body.innerText.indexOf('PPPoE 撥號')>=0 && !!document.querySelector('[data-action=\"change-wan-ip\"]')", 12))
    ws.eval("document.querySelector('[data-action=\"change-wan-ip\"]').click(); true")
    chk('PPPoE modal wording', wait_js(ws, "!!document.querySelector('[data-action=\"confirm-change-wan-ip\"]') && document.querySelector('.modal').innerText.indexOf('PPPoE 撥號')>=0 && document.querySelector('.modal').innerText.indexOf('中斷 PPPoE 撥號')>=0 && document.querySelector('.modal').innerText.indexOf('重新撥號')>=0", 5))
    ws.eval("document.querySelector('[data-action=\"confirm-change-wan-ip\"]').click(); true")
    chk('PPPoE reconnect sequence', wait_js(ws, "window.__wanCalls && window.__wanCalls.length===2 && window.__wanCalls[0]==='PPPoEDisconnect' && window.__wanCalls[1]==='PPPoEConnect'", 12))
    chk('PPPoE IP change result modal', wait_js(ws, "!!document.querySelector('.modal') && document.querySelector('.modal').innerText.indexOf('WAN 已重新連線')>=0 && document.querySelector('.modal').innerText.indexOf('198.51.100.20')>=0 && document.querySelector('.modal').innerText.indexOf('已變更')>=0", 18))
    calls=ws.eval("window.__wanCalls")
    print('  mocked PPPoE calls:', calls)
    ws.eval("document.querySelector('.modal [data-action=\"close-modal\"]').click(); true")
    chk('PPPoE result modal closed', wait_js(ws, "!document.querySelector('.modal')", 5))
    # static mocked UI
    ws.eval("window.__installFakeWan('Static','203.0.113.10'); true")
    ws.eval("document.querySelector('[data-action=\"refresh\"]').click(); true")
    chk('Static detected and disabled', wait_js(ws, "!document.querySelector('[data-action=\"change-wan-ip\"]') && document.body.innerText.indexOf('固定 IP（Static）')>=0 && document.body.innerText.indexOf('固定 IP 不支援更換外網 IP')>=0", 12))
    stat=ws.eval("(() => { var b=[...document.querySelectorAll('button')].find(x=>x.innerText.indexOf('固定 IP 不支援更換外網 IP')>=0); return b ? {disabled:b.disabled, title:b.title} : null; })()")
    chk('Static button disabled with title', bool(stat) and stat.get('disabled') is True and '固定 IP' in (stat.get('title') or ''), stat)
    # restore real fetch and actual DHCP page
    ws.eval("window.__restoreFetch(); true")
    ws.eval("document.querySelector('[data-action=\"refresh\"]').click(); true")
    chk('restored actual DHCP page', wait_js(ws, "!!document.querySelector('[data-action=\"change-wan-ip\"]') && document.body.innerText.indexOf('固定 IP（Static）')<0 && document.body.innerText.indexOf('DHCP 自動取得')>=0", 15))


    # ---- v11 WPS quick pairing UI ----
    ws.eval("document.querySelector('.nav-item[data-page=\"wifi\"]').click(); true")
    chk('wifi page WPS card', wait_js(ws, "!!document.querySelector('[data-action=\"wps-pair\"]') && document.body.innerText.indexOf('WPS 快速配對')>=0 && document.body.innerText.indexOf('免密碼配對')>=0 && document.body.innerText.indexOf('僅使用按鈕配對（PBC）')>=0", 15))
    # ---- v12 Wi-Fi QR code card ----
    chk('wifi QR card visible', wait_js(ws, "!!document.querySelector('.wifi-qr-card') && document.querySelectorAll('.wifi-qr-panel').length===2 && document.body.innerText.indexOf('Wi-Fi 掃碼連線')>=0 && document.body.innerText.indexOf('不需要輸入密碼')>=0 && document.body.innerText.indexOf('QR Code 內含目前 Wi-Fi 密碼')>=0", 10))
    qrres=ws.eval(r"""(() => {
      function escWifi(s){ return String(s).replace(/([\\;,":])/g, '\\$1'); }
      function expected(key){
        var ssid=document.querySelector('[data-model="wifi.'+key+'.radio.ssid"]').value;
        var keyv=document.querySelector('[data-model="wifi.'+key+'.sec.key"]').value;
        var payload='WIFI:T:WPA;S:'+escWifi(ssid)+';P:'+escWifi(keyv)+';;';
        var q=qrcode(0,'M'); q.addData(payload); q.make();
        var svg=q.createSvgTag({cellSize:8,margin:32,scalable:true});
        var d=new DOMParser().parseFromString(svg,'image/svg+xml').querySelector('path').getAttribute('d');
        return {ssid:ssid,payload:payload,d:d};
      }
      var out={lib:typeof qrcode, panels:document.querySelectorAll('.wifi-qr-card .wifi-qr-panel').length, svgs:document.querySelectorAll('.wifi-qr-card .wifi-qr-code svg').length};
      ['r5','r24'].forEach(function(key){
        var panel=document.querySelector('.wifi-qr-panel[data-wifi-qr="'+key+'"]');
        var path=panel && panel.querySelector('.wifi-qr-code svg path');
        var exp=expected(key);
        out[key]={present:!!panel, hasSvg:!!path, match:!!path && path.getAttribute('d')===exp.d, ssid:exp.ssid, ssidShown:!!panel && panel.innerText.indexOf(exp.ssid)>=0, payloadOk:exp.payload.indexOf('WIFI:T:WPA;S:')===0 && exp.payload.indexOf(';P:')>0};
      });
      return out;
    })()""")
    chk('wifi QR library + 2 SVGs', qrres.get('lib')=='function' and qrres.get('panels')==2 and qrres.get('svgs')==2, qrres)
    for k in ['r5','r24']:
        item=qrres.get(k) or {}
        chk('wifi QR '+k+' payload+render matches current settings', item.get('present') and item.get('hasSvg') and item.get('match') and item.get('ssidShown') and item.get('payloadOk'), item)

    ws.eval("document.querySelector('[data-action=\"wps-pair\"]').click(); true")
    chk('WPS confirm modal warning', wait_js(ws, "!!document.querySelector('[data-action=\"confirm-wps\"]') && document.querySelector('.modal').innerText.indexOf('約 2 分鐘')>=0 && document.querySelector('.modal').innerText.indexOf('WPA2 密碼不會改變')>=0 && document.querySelector('.modal').innerText.indexOf('按鈕設定（PBC）')>=0", 5))
    ws.eval(r"""(() => {
      window.__installFakeWps = function(mode) {
        window.__wpsCalls = [];
        window.__wpsMode = mode;
        if (!window.__realFetchWps) window.__realFetchWps = window.fetch.bind(window);
        window.fetch = async function(url, opts) {
          var body = opts && typeof opts.body === 'string' ? opts.body : '';
          if (String(url).indexOf('/HNAP1/') >= 0) {
            var am = /<soap:Body><([A-Za-z0-9_]+)/.exec(body);
            var action = am ? am[1] : '';
            if (action === 'SetTriggerWPS') {
              var actm = /<ACTION>([^<]+)<\/ACTION>/.exec(body);
              window.__wpsCalls.push('trigger:' + (actm ? actm[1] : '?'));
              var res = window.__wpsMode === 'trigger_error' ? 'ERROR_ACTION' : 'OK';
              return new Response('<?xml version="1.0"?><soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body><SetTriggerWPSResponse xmlns="http://purenetworks.com/HNAP1/"><SetTriggerWPSResult>' + res + '</SetTriggerWPSResult><WaitTime>3</WaitTime></SetTriggerWPSResponse></soap:Body></soap:Envelope>', {status:200, headers:{'Content-Type':'text/xml'}});
            }
            if (action === 'GetWPSStatus') {
              window.__wpsCalls.push('status');
              var st = window.__wpsMode === 'success' ? 'WPS_SUCCESS' : (window.__wpsMode === 'error' ? 'WPS_ERROR' : 'WPS_IN_PROGRESS');
              var x = '<?xml version="1.0"?><soap:Envelope xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body><GetWPSStatusResponse xmlns="http://purenetworks.com/HNAP1/"><GetWPSStatusResult>OK</GetWPSStatusResult><WPSStatusLists><WPSStatus><RadioID>RADIO_2.4GHz</RadioID><Status>' + st + '</Status></WPSStatus><WPSStatus><RadioID>RADIO_5GHz</RadioID><Status>' + st + '</Status></WPSStatus></WPSStatusLists></GetWPSStatusResponse></soap:Body></soap:Envelope>';
              return new Response(x, {status:200, headers:{'Content-Type':'text/xml'}});
            }
          }
          return window.__realFetchWps(url, opts);
        };
      };
      window.__restoreWpsFetch = function() { if (window.__realFetchWps) window.fetch = window.__realFetchWps; };
      return true;
    })()""")
    ws.eval("window.__installFakeWps('success'); true")
    ws.eval("document.querySelector('[data-action=\"confirm-wps\"]').click(); true")
    chk('WPS progress modal opens', wait_js(ws, "!!document.getElementById('wpsCountdown') && document.querySelector('.modal').innerText.indexOf('等待裝置透過 WPS 按鈕配對')>=0 && /^[0-9]{2}:[0-9]{2}$/.test(document.getElementById('wpsCountdown').textContent)", 8))
    chk('WPS trigger sends PBC', wait_js(ws, "window.__wpsCalls.indexOf('trigger:PBC')>=0", 5), ws.eval("window.__wpsCalls"))
    chk('WPS success UI', wait_js(ws, "document.getElementById('wpsBanner') && document.getElementById('wpsBanner').innerText.indexOf('配對成功！')>=0 && document.getElementById('wpsCountdown').textContent==='完成' && document.querySelector('.modal').innerText.indexOf('不需要輸入密碼')>=0", 8))
    calls=ws.eval("window.__wpsCalls.slice()")
    print('  mocked WPS success calls:', calls)
    ws.eval("document.querySelector('.modal [data-action=\"close-modal\"]').click(); true")
    chk('WPS success modal closed', wait_js(ws, "!document.querySelector('.modal')", 5))
    # polling error path (requires ~5s)
    ws.eval("window.__installFakeWps('error'); true")
    ws.eval("document.querySelector('[data-action=\"wps-pair\"]').click(); true")
    wait_js(ws, "!!document.querySelector('[data-action=\"confirm-wps\"]')", 5)
    ws.eval("document.querySelector('[data-action=\"confirm-wps\"]').click(); true")
    chk('WPS error result UI', wait_js(ws, "document.getElementById('wpsBanner') && document.getElementById('wpsBanner').innerText.indexOf('配對未成功或已停止')>=0", 10))
    ws.eval("document.querySelector('.modal [data-action=\"close-modal\"]').click(); true")
    chk('WPS error modal closed', wait_js(ws, "!document.querySelector('.modal')", 5))
    # trigger error path
    ws.eval("window.__installFakeWps('trigger_error'); true")
    ws.eval("document.querySelector('[data-action=\"wps-pair\"]').click(); true")
    wait_js(ws, "!!document.querySelector('[data-action=\"confirm-wps\"]')", 5)
    ws.eval("document.querySelector('[data-action=\"confirm-wps\"]').click(); true")
    chk('WPS trigger error toast', wait_js(ws, "document.body.innerText.indexOf('路由器不支援按鈕配對（PBC）')>=0", 6))
    chk('WPS trigger error keeps confirm modal', ws.eval("!!document.querySelector('[data-action=\"confirm-wps\"]')"))
    ws.eval("document.querySelector('.modal [data-action=\"close-modal\"]').click(); true")
    chk('WPS trigger error modal closed', wait_js(ws, "!document.querySelector('.modal')", 5))
    # close cleanup: progress in progress then close should stop polling
    ws.eval("window.__installFakeWps('inprogress'); true")
    ws.eval("document.querySelector('[data-action=\"wps-pair\"]').click(); true")
    wait_js(ws, "!!document.querySelector('[data-action=\"confirm-wps\"]')", 5)
    ws.eval("document.querySelector('[data-action=\"confirm-wps\"]').click(); true")
    chk('WPS in-progress modal', wait_js(ws, "!!document.getElementById('wpsCountdown')", 8))
    time.sleep(1.4)
    ws.eval("document.querySelector('.modal [data-action=\"close-modal\"]').click(); true")
    chk('WPS in-progress modal closed', wait_js(ws, "!document.querySelector('.modal')", 5))
    time.sleep(1.2)
    c1=len(ws.eval("window.__wpsCalls.slice()"))
    time.sleep(2.2)
    c2=len(ws.eval("window.__wpsCalls.slice()"))
    chk('WPS polling stops after close', c1==c2, str(c1)+' -> '+str(c2))
    ws.eval("window.__restoreWpsFetch(); true")


    # ---- v13 QoS UI ----
    ws.eval("document.querySelector('.nav-item[data-page=\"qos\"]').click(); true")
    chk('qos page loaded', wait_js(ws, "!!document.querySelector('[data-action=\"save-qos\"]') && !!document.querySelector('[data-action=\"add-priority\"]') && document.body.innerText.indexOf('服務品質 QoS')>=0 && document.body.innerText.indexOf('整體頻寬與優先權')>=0 && document.body.innerText.indexOf('個別裝置限速與優先權')>=0 && document.body.innerText.indexOf('最高（0）')>=0 && document.body.innerText.indexOf('最低（3）')>=0", 15))
    initq=ws.eval("""(() => {
      function get(m){ var el=document.querySelector('[data-model="'+m+'"]'); return el ? (el.type==='checkbox' ? el.checked : el.value) : null; }
      return {enabled:get('qos.enabled'), down:get('qos.downMbps'), up:get('qos.upMbps'), wifi:get('qos.wifiPriority'), lan:get('qos.lanPriority'), banner:document.body.innerText.indexOf('QoS 目前關閉')>=0};
    })()""")
    chk('qos initial disabled UI', initq.get('enabled') is False and initq.get('down')=='' and initq.get('up')=='' and initq.get('wifi')=='1' and initq.get('lan')=='2' and initq.get('banner') is True, initq)
    ws.eval("""(() => {
      window.__qosSet = function(m, v, chk) {
        var el=document.querySelector('[data-model="'+m+'"]');
        if(!el) return false;
        if(el.type==='checkbox') el.checked=!!chk; else el.value=v;
        el.dispatchEvent(new Event('change',{bubbles:true}));
        return true;
      };
      window.__qosSet('qos.enabled','',true);
      window.__qosSet('qos.downMbps','0','');
      window.__qosSet('qos.upMbps','0','');
      document.querySelector('[data-action="save-qos"]').click();
      return true;
    })()""")
    chk('qos invalid bandwidth toast', wait_js(ws, "document.body.innerText.indexOf('啟用 QoS 時下載與上傳上限都必須大於 0')>=0", 5))
    st=qos_status()
    chk('qos invalid bandwidth not saved', 'enabled=0' in st and 'active=0' in st, st.replace('\n',' ; ')[:180])
    ws.eval("""(() => {
      window.__qosSet('qos.enabled','',true);
      window.__qosSet('qos.downMbps','20','');
      window.__qosSet('qos.upMbps','10','');
      window.__qosSet('qos.wifiPriority','0','');
      window.__qosSet('qos.lanPriority','3','');
      document.querySelector('[data-action="save-qos"]').click();
      return true;
    })()""")
    st=wait_qos(lambda t: 'enabled=1' in t and 'down_kbps=20000' in t and 'up_kbps=10000' in t and 'wifi_priority=0' in t and 'lan_priority=3' in t and 'active=1' in t, 15)
    chk('qos settings API saved+active', 'enabled=1' in st and 'down_kbps=20000' in st and 'up_kbps=10000' in st and 'wifi_priority=0' in st and 'lan_priority=3' in st and 'active=1' in st, st.replace('\n',' ; ')[:220])
    chk('qos enabled UI updated', wait_js(ws, "document.body.innerText.indexOf('QoS 已啟用')>=0 && document.body.innerText.indexOf('已套用')>=0 && document.body.innerText.indexOf('Wi-Fi 最高（0）')>=0 && document.body.innerText.indexOf('有線 最低（3）')>=0", 15))
    # add device manually (Chinese name)
    ws.eval("document.querySelector('[data-action=\"add-priority\"]').click(); true")
    chk('qos add modal open', wait_js(ws, "!!document.querySelector('form[data-form=\"add-priority\"]') && !!document.querySelector('form[data-form=\"add-priority\"] select[name=\"client\"] option[value=\"manual\"]')", 5))
    ws.eval("""(() => {
      var f=document.querySelector('form[data-form="add-priority"]');
      f.querySelector('select[name="client"]').value='manual';
      f.querySelector('input[name="mac"]').value='02:11:22:33:44:55';
      f.querySelector('input[name="name"]').value='QoS 測試裝置';
      f.querySelector('input[name="down"]').value='5';
      f.querySelector('input[name="up"]').value='2';
      f.querySelector('select[name="priority"]').value='0';
      f.querySelector('button[type="submit"]').click();
      return true;
    })()""")
    st=wait_qos(lambda t: 'device=02:11:22:33:44:55|QoS 測試裝置|5000|2000|0' in unquote(t), 15)
    chk('qos device add API', 'device=02:11:22:33:44:55|QoS 測試裝置|5000|2000|0' in unquote(st), st.replace('\n',' ; ')[:240])
    chk('qos device name stored safely', quote('QoS 測試裝置', safe='') in st, st.replace('\n',' ; ')[:240])
    chk('qos device row shown', wait_js(ws, "!document.querySelector('.modal') && (() => { var tr=document.querySelector('table tbody tr'); var t=document.body.innerText; return !!tr && t.indexOf('QoS 測試裝置')>=0 && t.indexOf('02:11:22:33:44:55')>=0 && t.indexOf('5 Mbps')>=0 && t.indexOf('2 Mbps')>=0 && t.indexOf('最高（0）')>=0; })()", 15))
    # edit device
    ws.eval("document.querySelector('[data-action=\"edit-priority\"]').click(); true")
    chk('qos edit modal open', wait_js(ws, "!!document.querySelector('form[data-form=\"edit-priority\"]') && document.querySelector('form[data-form=\"edit-priority\"] input[disabled]').value==='02:11:22:33:44:55'", 5))
    ws.eval("""(() => {
      var f=document.querySelector('form[data-form="edit-priority"]');
      f.querySelector('input[name="name"]').value='QoS 改名裝置';
      f.querySelector('input[name="down"]').value='3.5';
      f.querySelector('input[name="up"]').value='0';
      f.querySelector('select[name="priority"]').value='2';
      f.querySelector('button[type="submit"]').click();
      return true;
    })()""")
    st=wait_qos(lambda t: 'device=02:11:22:33:44:55|QoS 改名裝置|3500|0|2' in unquote(t), 15)
    chk('qos device update API', 'device=02:11:22:33:44:55|QoS 改名裝置|3500|0|2' in unquote(st) and '5000|2000' not in st, st.replace('\n',' ; ')[:240])
    chk('qos device updated UI', wait_js(ws, "!document.querySelector('.modal') && document.body.innerText.indexOf('QoS 改名裝置')>=0 && document.body.innerText.indexOf('3.5 Mbps')>=0 && document.body.innerText.indexOf('一般（2）')>=0", 15))
    # delete device
    ws.eval("document.querySelector('[data-action=\"delete-priority\"]').click(); true")
    st=wait_qos(lambda t: 'device=' not in t, 15)
    chk('qos device removed API', 'device=' not in st and 'error=' not in st, st.replace('\n',' ; ')[:200])
    chk('qos device removed UI', wait_js(ws, "document.body.innerText.indexOf('尚未設定個別裝置限速或優先權')>=0 && document.body.innerText.indexOf('02:11:22:33:44:55')<0", 15))
    # invalid device MAC feedback
    ws.eval("document.querySelector('[data-action=\"add-priority\"]').click(); true")
    wait_js(ws, "!!document.querySelector('form[data-form=\"add-priority\"]')", 5)
    ws.eval("""(() => {
      var f=document.querySelector('form[data-form="add-priority"]');
      f.querySelector('select[name="client"]').value='manual';
      f.querySelector('input[name="mac"]').value='zz:11:22:33:44:55';
      f.querySelector('input[name="down"]').value='1';
      f.querySelector('button[type="submit"]').click();
      return true;
    })()""")
    chk('qos invalid MAC toast+modal stays', wait_js(ws, "document.body.innerText.indexOf('MAC 位址格式不正確')>=0 && !!document.querySelector('form[data-form=\"add-priority\"]')", 5))
    chk('qos invalid MAC not saved', 'device=' not in qos_status())
    ws.eval("document.querySelector('.modal [data-action=\"close-modal\"]').click(); true")
    chk('qos invalid modal closed', wait_js(ws, "!document.querySelector('.modal')", 5))
    # disable global QoS
    ws.eval("""(() => {
      window.__qosSet('qos.enabled','',false);
      document.querySelector('[data-action="save-qos"]').click();
      return true;
    })()""")
    st=wait_qos(lambda t: 'enabled=0' in t and 'active=0' in t, 15)
    chk('qos disable API+cleanup', 'enabled=0' in st and 'active=0' in st and 'DONE' in st, st.replace('\n',' ; ')[:200])
    chk('qos disabled UI updated', wait_js(ws, "document.body.innerText.indexOf('QoS 目前關閉')>=0 && document.body.innerText.indexOf('QoS 已啟用')<0", 15))
    # add using connected client option
    ws.eval("document.querySelector('[data-action=\"add-priority\"]').click(); true")
    chk('qos add modal with client option', wait_js(ws, "!!document.querySelector('form[data-form=\"add-priority\"] select[name=\"client\"] option[value=\"0\"]')", 5))
    ws.eval("""(() => {
      var f=document.querySelector('form[data-form="add-priority"]');
      f.querySelector('select[name="client"]').value='0';
      f.querySelector('input[name="name"]').value='連線裝置測試';
      f.querySelector('input[name="down"]').value='1';
      f.querySelector('input[name="up"]').value='0';
      f.querySelector('select[name="priority"]').value='1';
      f.querySelector('button[type="submit"]').click();
      return true;
    })()""")
    st=wait_qos(lambda t: '|連線裝置測試|1000|0|1' in unquote(t), 15)
    chk('qos connected-client device API', '|連線裝置測試|1000|0|1' in unquote(st) and 'device=' in st, st.replace('\n',' ; ')[:240])
    chk('qos connected-client row UI', wait_js(ws, "!document.querySelector('.modal') && document.body.innerText.indexOf('連線裝置測試')>=0 && document.body.innerText.indexOf('1 Mbps')>=0 && document.body.innerText.indexOf('高（1）')>=0", 15))
    ws.eval("document.querySelector('[data-action=\"delete-priority\"]').click(); true")
    st=wait_qos(lambda t: 'device=' not in t, 15)
    chk('qos connected-client removed API', 'device=' not in st, st.replace('\n',' ; ')[:200])
    chk('qos table empty again', wait_js(ws, "document.body.innerText.indexOf('尚未設定個別裝置限速或優先權')>=0", 15))
    qos_cleanup()
    errs=[str(e.get('params',{}).get('exceptionDetails',{}).get('text')) for e in ws.events if e.get('method')=='Runtime.exceptionThrown']
    chk('no JS exceptions', len(errs)==0, errs[:3])
finally:
    try:
        qos_cleanup()
    except Exception as e:
        print('postcleanup qos error', e)
    try:
        if ws: ws.s.close()
    except Exception: pass
    try: subprocess.run(['taskkill','/F','/T','/PID',str(chrome.pid)], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    except Exception: pass
    try: chrome.wait(timeout=5)
    except Exception: pass
    shutil.rmtree(ud, ignore_errors=True)
print('UI_OVERALL', 'PASS' if ok else 'FAIL')
