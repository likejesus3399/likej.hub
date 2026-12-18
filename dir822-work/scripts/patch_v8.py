import pathlib, shutil, re
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
nexus=base/'nexus'
p=nexus/'blockctl.sh'
t=p.read_text(encoding='utf-8')
start=t.index('  ptmp="$NEXUS_BLOCK_DB.persist"')
end=t.index('  touch "$NEXUS_BLOCK_CHANGED"', start)
t=t[:start]+t[end:]
p.write_text(t,encoding='utf-8',newline='\n')
print('blockctl patched', p.stat().st_size)
p=nexus/'blockd.sh'
t=p.read_text(encoding='utf-8')
anchor='if [ -z "$NEXUS_BLOCK_RULES_TMP" ]; then NEXUS_BLOCK_RULES_TMP=/var/run/nexus_block_rules.txt; fi\n'
assert anchor in t
t=t.replace(anchor, anchor+'if [ -z "$NEXUS_BLOCK_PIDFILE" ]; then NEXUS_BLOCK_PIDFILE=/var/run/nexus_blockd.pid; fi\n',1)
anchor2='mkdir -p /var/run\nif [ ! -f "$NEXUS_BLOCK_DB" ]; then'
assert anchor2 in t
t=t.replace(anchor2, 'mkdir -p /var/run\necho $$ > "$NEXUS_BLOCK_PIDFILE"\nif [ ! -f "$NEXUS_BLOCK_DB" ]; then',1)
anchor3='  persist_now=0\n  if [ "$expired" = "1" ]; then persist_now=1; fi\n'
assert anchor3 in t
t=t.replace(anchor3, '  persist_now=0\n  if [ "$changed" = "1" ]; then persist_now=1; fi\n  if [ "$expired" = "1" ]; then persist_now=1; fi\n',1)
p.write_text(t,encoding='utf-8',newline='\n')
print('blockd patched', p.stat().st_size)
BT=chr(96)
s94 = '''#!/bin/sh
# DIR-822 C1 NEXUS: start timed block daemon before stock S95consolepwd.sh blocks rcS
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
    sh "$DAEMON" >/dev/null 2>&1 < /dev/null &
  fi
fi
if [ "$1" = "stop" ]; then
  if [ -f "$PIDFILE" ]; then
    oldpid=@BT@cat "$PIDFILE" 2>/dev/null@BT@
    if [ -n "$oldpid" ]; then kill "$oldpid" 2>/dev/null; fi
    rm -f "$PIDFILE"
  fi
fi
'''.replace('@BT@', BT)
sp=base/'scripts'/'S94nexus_block.sh'
sp.write_text(s94,encoding='utf-8',newline='\n')
old=base/'scripts'/'S99nexus_block.sh'
if old.exists(): old.unlink()
print('S94 written', sp.stat().st_size)
dst=base/'extracted'/'rootfs'/'htdocs'/'web'/'nexus'
for f in ['blockctl.sh','blockd.sh']:
    shutil.copyfile(nexus/f, dst/f)
initd=base/'extracted'/'rootfs'/'etc'/'init0.d'
shutil.copyfile(sp, initd/'S94nexus_block.sh')
oldr=initd/'S99nexus_block.sh'
if oldr.exists(): oldr.unlink(); print('removed rootfs S99')
lp=base/'extracted'/'rootfs.list'
lines=lp.read_text(encoding='utf-8').splitlines()
out=[]
for l in lines:
    if 'S99nexus_block.sh' in l: continue
    if 'S94nexus_block.sh' in l: continue
    out.append(l)
out.append('file /etc/init0.d/S94nexus_block.sh 0775 0 0 etc/init0.d/S94nexus_block.sh')
lp.write_text('\n'.join(out)+'\n',encoding='utf-8',newline='\n')
print('rootfs.list lines', len(out), 'S94 entries', sum('S94nexus' in x for x in out))
dp=base/'docs'/'10-timed-device-block.md'
dt=dp.read_text(encoding='utf-8')
old_row=BT+'etc/init0.d/S99nexus_block.sh'+BT+' | 開機啟動 '+BT+'blockd.sh'+BT+'，等待原廠防火牆與服務初始化後執行'
new_row=BT+'etc/init0.d/S94nexus_block.sh'+BT+' | 開機啟動 '+BT+'blockd.sh'+BT+'；命名在 S95consolepwd.sh 之前，確保 rcS 卡在 S95 前景程式前已啟動'
assert old_row in dt, 'doc row not found'
dt=dt.replace(old_row,new_row)
dt=dt.replace('剩餘時間會定期回存', 'API 的 '+BT+'block'+BT+' 動作只更新執行期名單與變更旗標，實際 xmldbc 持久化由背景 '+BT+'blockd.sh'+BT+' 非同步完成，避免在 xmldb 執行 runtime 指令時再呼叫 xmldbc 造成自我死結。\n- 剩餘時間會定期回存')
dp.write_text(dt,encoding='utf-8',newline='\n')
print('docs updated')
for f in ['blockctl.sh','blockd.sh','api.sh']:
    for i,l in enumerate((nexus/f).read_text(encoding='utf-8').splitlines(),1):
        if re.search(r'if !|while !|\$\(|\$\(\(|\$\{[^}]+\}', l):
            print('WARN',f,i,l.strip()[:120])
