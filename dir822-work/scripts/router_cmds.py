import sys, pathlib
sys.path.insert(0, r'G:\\impl\\likej.hub\\dir822-work\\scripts')
from telnet_run import Telnet
p=pathlib.Path(sys.argv[1]); lines=[x.strip() for x in p.read_text(encoding='utf-8').splitlines() if x.strip() and not x.startswith('#')]
t=Telnet(); t.login()
for c in lines:
    out=t.run(c, timeout=25)
    print('### '+c)
    print(out.rstrip())
t.close()
