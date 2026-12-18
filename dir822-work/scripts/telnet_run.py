import socket, time, select, sys, re, argparse, pathlib

HOST='192.168.0.1'; PORT=23
USER='Alphanetworks'; PASS='wrgac43s_dlink.2015_dir822c1'

def strip_iac(data):
    out=bytearray(); i=0
    while i < len(data):
        if data[i]==255:
            if i+1 < len(data):
                cmd=data[i+1]
                if cmd in (251,252,253,254) and i+2 < len(data):
                    i+=3; continue
                elif cmd==250:
                    j=data.find(bytes([255,240]), i+2)
                    i = len(data) if j<0 else j+2; continue
                else:
                    i+=2; continue
        out.append(data[i]); i+=1
    return bytes(out)

class Telnet:
    def __init__(self, host=HOST, port=PORT, timeout=10):
        self.s=socket.create_connection((host,port),timeout)
        self.s.setblocking(False)
        self.timeout=timeout
    def send(self,b, nl=True):
        if isinstance(b,str): b=b.encode()
        self.s.sendall(b+(b'\r\n' if nl else b''))
    def recv_until(self, needles, timeout=None, quiet=False):
        if isinstance(needles,(bytes,str)): needles=[needles]
        needles=[n.encode() if isinstance(n,str) else n for n in needles]
        timeout=timeout or self.timeout
        buf=b''; end=time.time()+timeout
        while time.time()<end:
            for n in needles:
                if n in buf:
                    return buf
            r,_,_=select.select([self.s],[],[],0.1)
            if not r: continue
            try: d=self.s.recv(8192)
            except BlockingIOError: continue
            if not d: break
            buf+=d
        return buf
    def login(self):
        d=self.recv_until([b'login:', b'# ', b'$ '], timeout=self.timeout)
        # ALWAYS_TN=1 mode gives a direct root shell without login prompt
        if b'# ' in d or b'$ ' in d:
            return
        if b'login:' not in d:
            raise RuntimeError('no login prompt: '+repr(d))
        self.send(USER)
        d=self.recv_until(b'Password:', timeout=self.timeout)
        if b'Password:' not in d:
            raise RuntimeError('no password prompt: '+repr(d))
        self.send(PASS)
        d=self.recv_until([b'# ', b'$ '], timeout=self.timeout)
        if b'# ' not in d and b'$ ' not in d:
            raise RuntimeError('login failed: '+repr(d))
    def close(self):
        try: self.s.close()
        except: pass
    def run(self, cmd, timeout=20):
        marker='__M%d__' % int(time.time()*1000 % 1000000)
        # Send command and print marker on its own line; wait for output marker (not echoed command)
        self.send(cmd + '; echo ' + marker)
        needle=b'\r\n'+marker.encode()+b'\r\n'
        data=b''; end=time.time()+timeout
        while time.time()<end:
            d=self.recv_until(needle, timeout=max(0.1,end-time.time()))
            data+=d
            if needle in data: break
        # consume trailing prompt briefly
        self.recv_until(b'# ', timeout=0.8)
        text=strip_iac(data).decode('utf-8','replace')
        # Drop first echoed command line up to CRLF
        i=text.find('\r\n')
        if i>=0: text=text[i+2:]
        j=text.rfind('\r\n'+marker)
        if j>=0: text=text[:j]
        return text

def main():
    ap=argparse.ArgumentParser()
    ap.add_argument('--cmd')
    ap.add_argument('--script')
    ap.add_argument('--timeout', type=float, default=20)
    ap.add_argument('--raw', action='store_true')
    a=ap.parse_args()
    cmd=a.cmd
    if a.script:
        cmd=pathlib.Path(a.script).read_text(encoding='utf-8')
    if not cmd: raise SystemExit('no cmd')
    # Single-line wrapper handles multi-line scripts via temporary file? Instead send each line directly through interactive shell.
    t=Telnet(); t.login()
    if '\n' in cmd.strip():
        # execute line by line, output combined
        outs=[]
        for line in cmd.splitlines():
            if not line.strip(): continue
            outs.append(t.run(line, timeout=a.timeout))
        res=''.join(outs)
    else:
        res=t.run(cmd, timeout=a.timeout)
    t.close()
    print(res)
if __name__=='__main__': main()
