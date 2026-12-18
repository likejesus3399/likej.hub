import sys
sys.path.insert(0, r'G:\\impl\\likej.hub\\dir822-work\\scripts')
from telnet_run import Telnet
cmds=sys.argv[1:]
if not cmds:
    print('no cmds'); sys.exit(1)
t=Telnet(); t.login()
for c in cmds:
    out=t.run(c, timeout=20)
    print('### '+c)
    print(out.rstrip())
t.close()
