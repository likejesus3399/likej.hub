import sys, time, pathlib
sys.path.insert(0, r'G:\\impl\\likej.hub\\dir822-work\\scripts')
from telnet_run import Telnet

def shquote(s):
    return "'" + s.replace("'", "'\\''") + "'"

local=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\u_test.php')
local.write_text("HTTP/1.1 200 OK\nContent-Type: text/plain\n\n<? echo 123; ?>\n", encoding='utf-8')
lines=local.read_text(encoding='utf-8').splitlines()
t=Telnet(); t.login()
remote='/var/htdocs/web/u_test.php'
print('MKDIR', repr(t.run("mkdir -p '/var/htdocs/web'")))
print('TRUNC', repr(t.run(": > '%s'" % remote)))
for i,ln in enumerate(lines):
    marker='__L%d__' % i
    # send one line at a time and wait
    out=t.run("echo %s >> %s" % (shquote(ln), shquote(remote)))
    print('LINE', i, repr(out[:200]))
print('CAT', repr(t.run("cat %s" % remote)))
t.close()
