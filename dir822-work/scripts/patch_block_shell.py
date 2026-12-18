import pathlib, re
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
p=b/'blockd.sh'
t=p.read_text(encoding='utf-8')
old='''      if ! /usr/sbin/iptables -S "$chain" >/dev/null 2>&1; then
        /usr/sbin/iptables -N "$chain" >/dev/null 2>&1
      fi'''
new='''      havechain=0
      if /usr/sbin/iptables -S "$chain" >/dev/null 2>&1; then havechain=1; fi
      if [ "$havechain" = "0" ]; then
        /usr/sbin/iptables -N "$chain" >/dev/null 2>&1
      fi'''
assert old in t, 'chain block not found'
t=t.replace(old,new)
lines=t.splitlines()
out=[]; done=False
newline = r'''    echo -n "$raw" | tr ';' '\n' | awk -F '|' 'function validmac(m, a,n,i){ if(length(m)!=17) return 0; n=split(m,a,":"); if(n!=6) return 0; for(i=1;i<=6;i++){ if(a[i] !~ /^[0-9a-f][0-9a-f]$/) return 0 } if(m=="00:00:00:00:00:00") return 0; return 1 } { gsub(/\r/,"",$3); mac=tolower($1); rem=$2+0; ip=$3; if(!validmac(mac) || rem<=0) next; if(ip=="-" || ip !~ /^[0-9.]+$/) ip=""; printf "%s|%d|%s\n", mac, rem, ip }' > "$NEXUS_BLOCK_DB"'''
for l in lines:
    if 'echo -n "$raw" | awk -v RS=' in l and not done:
        out.append(newline); done=True
    else:
        out.append(l)
assert done, 'raw line not found'
p.write_text('\n'.join(out)+'\n',encoding='utf-8',newline='\n')
print('patched blockd')
s99 = '''#!/bin/sh
# DIR-822 C1 NEXUS: start timed block daemon after stock services/firewall
DAEMON=/htdocs/web/nexus/blockd.sh
PIDFILE=/var/run/nexus_blockd.pid
if [ "$1" = "start" ]; then
  mkdir -p /var/run
  running=0
  if [ -f "$PIDFILE" ]; then
    oldpid=@BT@cat "$PIDFILE" 2>/dev/null@BT@
    if [ -n "$oldpid" ] && [ -d "/proc/$oldpid" ]; then running=1; fi
  fi
  if [ "$running" = "0" ]; then
    rm -f "$PIDFILE"
    sh "$DAEMON" >/dev/null 2>&1 &
    echo $! > "$PIDFILE"
  fi
fi
if [ "$1" = "stop" ]; then
  if [ -f "$PIDFILE" ]; then
    oldpid=@BT@cat "$PIDFILE" 2>/dev/null@BT@
    if [ -n "$oldpid" ]; then kill "$oldpid" 2>/dev/null; fi
    rm -f "$PIDFILE"
  fi
fi
'''.replace('@BT@', chr(96))
s=pathlib.Path(r'G:\impl\likej.hub\dir822-work\scripts\S99nexus_block.sh')
s.write_text(s99,encoding='utf-8',newline='\n')
print('rewrote S99')
for n in ['blockctl.sh','blockd.sh','api.sh']:
    txt=(b/n).read_text(encoding='utf-8')
    for i,l in enumerate(txt.splitlines(),1):
        if re.search(r'if !|while !|\$\(|\$\(\(|\$\{[^}]+\}', l):
            print('WARN',n,i,l.strip()[:140])
