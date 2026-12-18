import datetime, subprocess, sys
tok=datetime.datetime.now(datetime.timezone.utc).strftime('%Y.%m.%d-%H:%M:%S')
print('SET TOK', tok)
cmds=[
 "date -u '%s'" % tok,
 "date '+%%Y-%%m-%%d %%H:%%M:%%S %%u'",
 "date -u '+%%Y-%%m-%%d %%H:%%M:%%S'",
 "date +%%s",
]
for c in cmds:
    r=subprocess.run(['py','-3',r'G:\impl\likej.hub\dir822-work\scripts\router_exec.py',c],capture_output=True,text=True,timeout=40)
    print('CMD',c,'->',r.stdout.strip()[:600])
