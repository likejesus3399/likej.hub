import sys, os, socket, threading, time, urllib.parse
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer

ROUTER = '192.168.0.1'
PORT = 49152
LHOST = '192.168.0.250'
LPORT = 8000

def trigger(command):
    s = socket.socket(); s.settimeout(5); s.connect((ROUTER, PORT))
    req = ("SUBSCRIBE /gena.cgi?service=`" + command + "` HTTP/1.0\n"
           "Host: %s:%d\n"
           "Callback: <http://%s:34033/ServiceProxy27>\n"
           "NT: upnp:event\n"
           "Timeout: Second-1800\n"
           "Accept-Encoding: gzip, deflate\n"
           "User-Agent: gupnp-universal-cp GUPnP/1.0.2 DLNADOC/1.50\n\n") % (ROUTER, PORT, LHOST)
    s.sendall(req.encode())
    try:
        resp = s.recv(1024)
    except Exception:
        resp = b''
    s.close()
    return resp

if __name__ == '__main__':
    import argparse
    ap = argparse.ArgumentParser()
    ap.add_argument('--cmd', required=True)
    ap.add_argument('--out', default=None)
    ap.add_argument('--timeout', type=float, default=30.0)
    ap.add_argument('--debug', action='store_true')
    a = ap.parse_args()
    result = {'status': None, 'size': 0}
    done = threading.Event()
    out = a.out
    if out:
        part = out + '.part'
    class H(BaseHTTPRequestHandler):
        protocol_version = 'HTTP/1.1'
        def _send(self, body=b'ok', code=200):
            self.send_response(code)
            self.send_header('Content-Length', str(len(body)))
            self.send_header('Connection', 'close')
            self.end_headers(); self.wfile.write(body); self.close_connection = True
        def do_POST(self):
            if a.debug: print('POST', self.path, dict(self.headers), file=sys.stderr, flush=True)
            n = int(self.headers.get('Content-Length', '0'))
            target = out + '.part' if out else None
            f = open(target, 'wb') if target else None
            left = n
            try:
                while left > 0:
                    chunk = self.rfile.read(min(65536, left))
                    if not chunk: break
                    if f: f.write(chunk)
                    left -= len(chunk)
            finally:
                if f: f.close()
            result['status'] = self.path
            result['size'] = n - left
            if target and left == 0:
                os.replace(target, out)
            self._send(b'OK')
            done.set()
        def do_GET(self):
            if a.debug: print('GET', self.path, file=sys.stderr, flush=True)
            self._send()
        def log_message(self, *args): pass
    srv = ThreadingHTTPServer((LHOST, LPORT), H)
    threading.Thread(target=srv.serve_forever, daemon=True).start()
    resp = trigger(a.cmd)
    if a.debug: print('TRIGGER', resp.split(b'\r\n')[0], file=sys.stderr, flush=True)
    done.wait(a.timeout)
    time.sleep(0.2)
    srv.shutdown()
    print('DONE' if done.is_set() else 'TIMEOUT', 'status=', result['status'], 'size=', result['size'], file=sys.stderr)
