import socket, base64, os, hashlib, struct, json, time, subprocess, urllib.request, pathlib, shutil, sys
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
PORT=9334
CHROME=r'C:\Program Files\Google\Chrome\Application\chrome.exe'
ud=r'C:\Users\likejesus\AppData\Local\Temp\opencode\chrometest_wanlive_v11'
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

chrome=subprocess.Popen([CHROME,'--headless=new','--disable-gpu','--no-sandbox','--no-first-run','--no-default-browser-check','--remote-debugging-port=%d'%PORT,'--user-data-dir='+ud,'--window-size=1440,1200','about:blank'], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
ws=None
ok=True
def chk(name, cond, extra=''):
    global ok
    if not cond: ok=False
    print(('PASS' if cond else 'FAIL'), name, str(extra)[:500])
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
    chk('login redirect', wait_js(ws, "!!document.querySelector('.nav-item[data-page=\"internet\"]')", 25))
    ws.eval("document.querySelector('.nav-item[data-page=\"internet\"]').click(); true")
    chk('internet page loaded', wait_js(ws, "!!document.querySelector('[data-action=\"change-wan-ip\"]') && document.body.innerText.indexOf('實際 WAN 類型')>=0", 15))
    ws.eval("document.querySelector('[data-action=\"change-wan-ip\"]').click(); true")
    chk('DHCP modal open', wait_js(ws, "!!document.querySelector('[data-action=\"confirm-change-wan-ip\"]')", 5))
    print('  clicking live DHCP ReStart...')
    ws.eval("document.querySelector('[data-action=\"confirm-change-wan-ip\"]').click(); true")
    done=wait_js(ws, "!!document.querySelector('.modal') && document.querySelector('.modal').innerText.indexOf('WAN 重新連線結果')>=0", 55)
    modal=ws.eval("document.querySelector('.modal') ? document.querySelector('.modal').innerText : ''")
    print('  result modal:', modal.replace('\n',' | ')[:600])
    chk('live DHCP flow completed with result modal', done, modal.replace('\n',' | ')[:250])
    chk('live DHCP no false command-failure', '送出 WAN 重新連線指令失敗' not in modal, modal.replace('\n',' | ')[:250])
    chk('live DHCP timeout message honest (WAN disconnected)', '35 秒內 WAN 尚未完成連線' in modal, modal.replace('\n',' | ')[:250])
    errs=[str(e.get('params',{}).get('exceptionDetails',{}).get('text')) for e in ws.events if e.get('method')=='Runtime.exceptionThrown']
    chk('no JS exceptions', len(errs)==0, errs[:3])
finally:
    try:
        if ws: ws.s.close()
    except Exception: pass
    try: subprocess.run(['taskkill','/F','/T','/PID',str(chrome.pid)], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    except Exception: pass
    try: chrome.wait(timeout=5)
    except Exception: pass
    shutil.rmtree(ud, ignore_errors=True)
print('WAN_LIVE_OVERALL', 'PASS' if ok else 'FAIL')
