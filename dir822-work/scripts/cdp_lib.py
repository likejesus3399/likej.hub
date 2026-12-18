import socket, base64, os, struct, json, time, subprocess, urllib.request, shutil
CHROME=r'C:\Program Files\Google\Chrome\Application\chrome.exe'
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
def open_page(port, ud, url, login_pwd=None):
    shutil.rmtree(ud, ignore_errors=True)
    chrome=subprocess.Popen([CHROME,'--headless=new','--disable-gpu','--no-sandbox','--no-first-run','--no-default-browser-check','--remote-debugging-port=%d'%port,'--user-data-dir='+ud,'--window-size=1440,1200','about:blank'], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    targets=None
    for _ in range(60):
        try:
            with urllib.request.urlopen('http://127.0.0.1:%d/json/list'%port, timeout=2) as r: targets=json.loads(r.read().decode())
            if targets: break
        except Exception: time.sleep(0.5)
    if not targets: raise RuntimeError('devtools not ready')
    page=next(t for t in targets if t.get('type')=='page')
    ws=WS(page['webSocketDebuggerUrl'])
    ws.call('Page.enable'); ws.call('Runtime.enable'); ws.call('Log.enable')
    ws.call('Page.navigate', {'url':url})
    wait_js(ws, "document.readyState==='complete'")
    if login_pwd:
        wait_js(ws, "!!document.getElementById('password')")
        ws.eval("document.getElementById('password').value=%s; document.getElementById('loginForm').dispatchEvent(new Event('submit',{cancelable:true,bubbles:true})); true" % json.dumps(login_pwd))
        wait_js(ws, "location.pathname==='/nexus/index.htm' && !!document.querySelector('.nav-item[data-page=\"clients\"]')", 25)
    return chrome, ws
def close_page(chrome, ws):
    try:
        if ws: ws.s.close()
    except Exception: pass
    try: subprocess.run(['taskkill','/F','/T','/PID',str(chrome.pid)], stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    except Exception: pass
    try: chrome.wait(timeout=5)
    except Exception: pass
