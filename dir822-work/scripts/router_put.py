import sys, time, pathlib
sys.path.insert(0, r'G:\\impl\\likej.hub\\dir822-work\\scripts')
from telnet_run import Telnet

def shquote(s):
    return "'" + s.replace("'", "'\\''") + "'"

def main():
    if len(sys.argv)<3:
        print('usage: router_put.py local_file remote_path [mode]'); return 1
    local=pathlib.Path(sys.argv[1]); remote=sys.argv[2]; mode=sys.argv[3] if len(sys.argv)>3 else '644'
    data=local.read_text(encoding='utf-8')
    lines=data.splitlines()
    t=Telnet(); t.login()
    t.run("mkdir -p %s" % shquote(remote.rsplit('/',1)[0]))
    t.run(": > %s" % shquote(remote))
    for i in range(0, len(lines), 100):
        chunk=lines[i:i+100]
        marker='__M%d__' % i
        cmd='\n'.join("echo %s >> %s" % (shquote(ln), shquote(remote)) for ln in chunk)
        t.s.sendall((cmd + "\necho " + marker + "\n").encode())
        t.recv_until(marker, timeout=20)
        t.recv_until(b'# ', timeout=1)
    t.run("chmod %s %s" % (mode, shquote(remote)))
    t.close()
    print('uploaded', remote, len(lines), 'lines')

if __name__=='__main__':
    raise SystemExit(main())
