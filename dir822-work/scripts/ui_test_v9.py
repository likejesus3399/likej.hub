import socket, base64, os, hashlib, struct, json, time, subprocess, urllib.request, pathlib, shutil, sys
PORT=9333
CHROME=r'C:\Program Files\Google\Chrome\Application\chrome.exe'
ud=r'C:\Users\likejesus\AppData\Local\Temp\opencode\chrometest_v9'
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
        if b' 101 ' not in head.split(b'\r\n')[0]:
            raise RuntimeError('ws handshake failed: '+repr(head[:200]))
        self.buf=rest
        self.id=0
        self.events=[]
    def _read(self, n):
        while len(self.buf)<n:
            d=self.s.recv(65536)
            if not d: raise RuntimeError('ws closed')
            self.buf+=d
        out=self.buf[:n]; self.buf=self.buf[n:]; return out
    def send_text(self, text):
        data=text.encode('utf-8')
        mask=os.urandom(4)
        hdr=bytearray([0x81])
        n=len(data)
        if n<126: hdr.append(0x80|n)
        elif n<65536: hdr.append(0x80|126); hdr+=struct.pack('>H', n)
        else: hdr.append(0x80|127); hdr+=struct.pack('>Q', n)
        hdr+=mask
        masked=bytes(b ^ mask[i%4] for i,b in enumerate(data))
        self.s.sendall(bytes(hdr)+masked)
    def recv_text(self):
        frags=[]
        while True:
            h=self._read(2)
            fin=h[0]&0x80; op=h[0]&0x0f; masked=h[1]&0x80; ln=h[1]&0x7f
            if ln==126: ln=struct.unpack('>H', self._read(2))[0]
            elif ln==127: ln=struct.unpack('>Q', self._read(8))[0]
            mask=self._read(4) if masked else None
            payload=self._read(ln)
            if mask:
                payload=bytes(b ^ mask[i%4] for i,b in enumerate(payload))
            if op==0x9:
                # pong
                m=os.urandom(4); hdr=bytearray([0x8A, 0x80|len(payload)]); self.s.sendall(bytes(hdr)+m+bytes(b^m[i%4] for i,b in enumerate(payload))); continue
            if op==0x8:
                raise RuntimeError('ws close frame')
            if op in (0x1,0x0):
                frags.append(payload)
                if fin: return b''.join(frags).decode('utf-8','replace')
            elif op==0xA:
                continue
    def call(self, method, params=None):
        self.id+=1; myid=self.id
        self.send_text(json.dumps({'id':myid,'method':method,'params':params or {}}))
        while True:
            msg=json.loads(self.recv_text())
            if msg.get('id')==myid:
                if 'error' in msg: raise RuntimeError(method+' error '+repr(msg['error']))
                return msg.get('result',{})
            else:
                self.events.append(msg)
    def eval(self, expr):
        r=self.call('Runtime.evaluate', {'expression':expr,'returnByValue':True,'awaitPromise':True})
        res=r.get('result',{})
        if res.get('subtype')=='error' or 'exceptionDetails' in r:
            raise RuntimeError('eval error: '+repr(r)[:800])
        return res.get('value')
chrome=subprocess.Popen([CHROME,'--headless=new','--disable-gpu','--no-sandbox','--no-first-run','--no-default-browser-check','--remote-debugging-port=%d'%PORT,'--user-data-dir='+ud,'--window-size=1440,1200','about:blank'], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
ws=None
try:
    targets=None
    for _ in range(60):
        try:
            with urllib.request.urlopen('http://127.0.0.1:%d/json/list'%PORT, timeout=2) as r:
                targets=json.loads(r.read().decode())
            if targets: break
        except Exception:
            time.sleep(0.5)
    if not targets: raise RuntimeError('chrome devtools not ready')
    page=next(t for t in targets if t.get('type')=='page')
    ws=WS(page['webSocketDebuggerUrl'])
    ws.call('Page.enable'); ws.call('Runtime.enable'); ws.call('Log.enable')
    ws.call('Page.navigate', {'url':'http://192.168.0.1/nexus/login.htm'})
    for _ in range(40):
        time.sleep(0.5)
        if ws.eval('document.readyState')=='complete' and ws.eval("!!document.getElementById('password')"): break
    print('LOGIN_PAGE', ws.eval("location.pathname + ' form=' + !!document.getElementById('password')"))
    ws.eval("document.getElementById('password').value='59203399'; document.getElementById('loginForm').dispatchEvent(new Event('submit',{cancelable:true,bubbles:true})); true")
    ok=False
    for _ in range(50):
        time.sleep(0.5)
        try:
            if ws.eval("location.pathname")=='/nexus/index.htm':
                ok=True
                if ws.eval("!!document.querySelector('.nav-item[data-page=\"clients\"]')"): break
        except Exception:
            pass
    print('INDEX', ws.eval("location.pathname"), 'nav_ready', ws.eval("!!document.querySelector('.nav-item[data-page=\"clients\"]')"))
    if not ok: raise RuntimeError('login did not redirect')
    # click clients nav
    ws.eval("document.querySelector('.nav-item[data-page=\"clients\"]').click(); true")
    for _ in range(40):
        time.sleep(0.5)
        try:
            if ws.eval("document.body.innerText.indexOf('暫時封鎖')>=0"):
                break
        except Exception:
            pass
    info=ws.eval("JSON.stringify({hash:location.hash, path:location.pathname, blockBtns:document.querySelectorAll('[data-action=\"block-client\"]').length, unblockBtns:document.querySelectorAll('[data-action=\"unblock-client\"]').length, rows:document.querySelectorAll('#clientsBody tr').length, trafficRows:document.querySelectorAll('#trafficBody tr').length, hasTitle:document.body.innerText.indexOf('連線裝置')>=0, hasBlockText:document.body.innerText.indexOf('暫時封鎖')>=0})")
    print('CLIENTS_PAGE', info)
    # open modal
    ws.eval("document.querySelector('[data-action=\"block-client\"]').click(); true")
    time.sleep(0.5)
    modal=ws.eval("(function(){var m=document.querySelector('.modal'); if(!m) return 'NO_MODAL'; var t=m.innerText; return JSON.stringify({text:t, presets:Array.from(m.querySelectorAll('button[name=\"duration\"]')).map(function(b){return b.getAttribute('value')+':'+b.innerText;}), hasCustom:!!m.querySelector('input[name=\"customMinutes\"]')});})()")
    print('MODAL', modal)
    ws.eval("var c=document.querySelector('[data-action=\"close-modal\"]'); if(c) c.click(); true")
    time.sleep(0.3)
    print('MODAL_CLOSED', ws.eval("!document.querySelector('.modal')"))
    errs=[]
    for ev in ws.events:
        if ev.get('method')=='Runtime.exceptionThrown':
            errs.append(str(ev.get('params',{}).get('exceptionDetails',{}).get('text')))
    print('JS_EXCEPTIONS', len(errs), errs[:3])
finally:
    try:
        if ws: ws.s.close()
    except Exception: pass
    try:
        subprocess.run(['taskkill','/F','/T','/PID',str(chrome.pid)], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    except Exception: pass
    try: chrome.wait(timeout=5)
    except Exception: pass
    shutil.rmtree(ud, ignore_errors=True)
