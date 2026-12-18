import sys, time, pathlib
sys.path.insert(0, r'G:\\impl\\likej.hub\\dir822-work\\scripts')
from telnet_run import Telnet

def shquote(s):
    return "'" + s.replace("'", "'\\''") + "'"

local=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\u_test.txt')
local.write_text("HTTP/1.1 200 OK\nline2 'quoted' x\n<? echo 123; ?>\n", encoding='utf-8')
lines=local.read_text(encoding='utf-8').splitlines()
t=Telnet(); t.login()
for ln in ["echo " + shquote(ln) for ln in lines]:
    print('CMD', repr(ln))
    out=t.run(ln + " >> /var/htdocs/web/u_test.txt")
    print('OUT', repr(out[:300]))
print('CAT', repr(t.run("cat /var/htdocs/web/u_test.txt")))
t.close()
