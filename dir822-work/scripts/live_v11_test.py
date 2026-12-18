import sys, time, re, subprocess, pathlib, requests
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
from telnet_run import Telnet

ok=True
def chk(name, cond, extra=''):
    global ok
    if not cond: ok=False
    print(('PASS' if cond else 'FAIL'), name, str(extra)[:320])

def client():
    c=RouterClient(); c.login(); return c
def api(action, target=''):
    c=client()
    u='/likej/api.php?action='+action
    if target!='': u+='&target='+target
    return c.get(u).text.replace('\r','').strip()
def slist(): return api('schedule','list')
def blist(): return api('block','list')
def run(cmd):
    t=Telnet(); t.login()
    try: return t.run(cmd, timeout=20).replace('\r','')
    finally:
        try: t.close()
        except Exception: pass
def chain():
    out=run('/usr/sbin/iptables -S LIKEJ_BLOCK 2>&1')
    return out
def cleanup():
    for _ in range(4):
        txt=slist(); found=False
        for ln in txt.splitlines():
            if ln.startswith('schedule='):
                sid=ln[9:].split('|')[0]
                if sid.isdigit(): api('schedule','remove:'+sid); time.sleep(1.2); found=True
        for ln in blist().splitlines():
            if ln.startswith('block='):
                mac=ln[6:].split('|')[0]
                api('block','remove:'+mac); time.sleep(1.2); found=True
        if not found: return
    time.sleep(2)
def sched_add(mac,days,start,end,en='1'):
    return api('schedule','add:%s:%s:%s:%s:%s' % (mac,days,start,end,en))

try:
    cleanup()
    # sync router clock to host UTC
    now=time.gmtime()
    stamp=time.strftime('%Y.%m.%d-%H:%M:%S', now)
    r=api('sync_time', stamp)
    chk('sync_time ok', 'ok=1' in r, r[:100])
    lt=run('date')+run("date '+%u %H %M'")
    print('router date:', lt.replace('\n',' | ')[:240])
    # active schedule 23:00-22:59 all days for MAC A
    MA='02:11:22:33:44:66'; MB='02:aa:bb:cc:dd:ee'; MC='02:11:22:33:44:77'
    r=sched_add(MA,'1234567',1380,1379,'1')
    chk('add active schedule', 'ok=1' in r, r[:80])
    time.sleep(5)
    sl=slist()
    m=re.search(r'schedule=(\d+)\|'+re.escape(MA)+r'\|1234567\|1380\|1379\|1', sl)
    chk('schedule active state', bool(m) and ('active=' in sl and MA in sl), sl.replace('\n',' ; ')[:250])
    sid=m.group(1) if m else ''
    c=chain()
    chk('iptables rule for active schedule', c.upper().count('--MAC-SOURCE 02:11:22:33:44:66')==1, c.replace('\n',' ; ')[:220])
    # union + dedup with temp block same MAC
    r=api('block','add:%s:600:192.168.0.250' % MA)
    chk('temp block same mac add', 'ok=1' in r, r[:80])
    time.sleep(5)
    c=chain()
    chk('dedup schedule+temp same mac one rule', c.upper().count('--MAC-SOURCE 02:11:22:33:44:66')==1, c.replace('\n',' ; ')[:260])
    # add temp different MAC
    r=api('block','add:%s:600:192.168.0.251' % MB)
    chk('temp block second mac add', 'ok=1' in r, r[:80])
    time.sleep(5)
    c=chain()
    chk('union two macs rules', c.upper().count('--MAC-SOURCE 02:11:22:33:44:66')==1 and c.upper().count('--MAC-SOURCE 02:AA:BB:CC:DD:EE')==1, c.replace('\n',' ; ')[:300])
    api('block','remove:'+MB); time.sleep(5)
    c=chain()
    chk('second mac temp removed', c.upper().count('--MAC-SOURCE 02:AA:BB:CC:DD:EE')==0 and c.upper().count('--MAC-SOURCE 02:11:22:33:44:66')==1, c.replace('\n',' ; ')[:260])
    # toggle off: active clears; temp same mac keeps rule
    r=api('schedule','toggle:'+sid); chk('toggle schedule off', 'ok=1' in r, r[:80])
    time.sleep(5)
    sl=slist(); chk('schedule inactive after off', 'active=' not in sl and MA in sl, sl.replace('\n',' ; ')[:240])
    c=chain(); chk('temp keeps mac after schedule off', c.upper().count('--MAC-SOURCE 02:11:22:33:44:66')==1, c.replace('\n',' ; ')[:200])
    api('block','remove:'+MA); time.sleep(5)
    c=chain(); chk('chain gone after temp removed', 'No chain' in c or 'No chain/target/match' in c, c.replace('\n',' ; ')[:200])
    # toggle on again then remove schedule
    r=api('schedule','toggle:'+sid); chk('toggle schedule on', 'ok=1' in r, r[:80])
    time.sleep(5)
    c=chain(); chk('schedule rule restored after on', c.upper().count('--MAC-SOURCE 02:11:22:33:44:66')==1, c.replace('\n',' ; ')[:200])
    r=api('schedule','remove:'+sid); chk('remove schedule', 'ok=1' in r, r[:80])
    time.sleep(5)
    c=chain(); chk('chain gone after schedule remove', 'No chain' in c or 'No chain/target/match' in c, c.replace('\n',' ; ')[:200])
    chk('schedule list cleaned', 'schedule=' not in slist() and 'active=' not in slist(), slist().replace('\n',' ; ')[:200])

    # persistence setup: non-active schedule MC (Mon 10:00-11:00) + temp block MB 600s
    r=sched_add(MC,'1',600,660,'1'); chk('persist schedule add', 'ok=1' in r, r[:80])
    r=api('block','add:%s:600:192.168.0.251' % MB); chk('persist temp add', 'ok=1' in r, r[:80])
    time.sleep(5)
    sl=slist(); bl=blist()
    m2=re.search(r'schedule=(\d+)\|'+re.escape(MC)+r'\|1\|600\|660\|1', sl)
    chk('persist schedule stored', bool(m2), sl.replace('\n',' ; ')[:220])
    sid2=m2.group(1) if m2 else ''
    c=chain(); chk('persist chain has temp only (schedule inactive)', c.upper().count('--MAC-SOURCE 02:AA:BB:CC:DD:EE')==1 and MC.upper() not in c.upper(), c.replace('\n',' ; ')[:220])
    # reboot via CVE detached
    print('rebooting...')
    try:
        subprocess.run(['py','-3',r'C:\Users\likejesus\AppData\Local\Temp\opencode\dlink\dlink_run.py','--cmd','(reboot &); echo REBOOTING','--timeout','4','--chunks','2'], timeout=15, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
    except Exception as e:
        print('reboot launch exception', type(e).__name__)
    # wait until router returns with small uptime
    alive=False; up=0
    for i in range(45):
        time.sleep(3)
        try:
            st=api('status')
            m3=re.search(r'uptime=([0-9.]+)', st)
            if m3:
                up=float(m3.group(1))
                if up<150:
                    alive=True; break
        except Exception:
            pass
    chk('router back after reboot', alive and up<150, 'uptime='+str(up))
    # wait a little for boot scripts
    time.sleep(4)
    sl2=slist(); bl2=blist()
    print('postreboot sched:', sl2.replace('\n',' ; ')[:320])
    print('postreboot block:', bl2.replace('\n',' ; ')[:240])
    chk('schedule persisted reboot', bool(re.search(r'schedule=\d+\|'+re.escape(MC)+r'\|1\|600\|660\|1', sl2)), sl2.replace('\n',' ; ')[:240])
    chk('temp block persisted reboot', ('block='+MB+'|') in bl2 and 'DONE' in bl2, bl2.replace('\n',' ; ')[:220])
    m4=re.search(r'schedule=(\d+)\|'+re.escape(MC), sl2)
    sid4=m4.group(1) if m4 else sid2
    c=chain(); chk('postreboot chain has temp only', c.upper().count('--MAC-SOURCE 02:AA:BB:CC:DD:EE')==1 and MC.upper() not in c.upper(), c.replace('\n',' ; ')[:240])
    # cleanup after reboot
    if sid4:
        r=api('schedule','remove:'+sid4)
        chk('postreboot schedule remove', 'ok=1' in r, r[:80])
    r=api('block','remove:'+MB)
    chk('postreboot temp remove', 'ok=1' in r, r[:80])
    time.sleep(5)
    chk('postreboot state empty', 'schedule=' not in slist() and 'active=' not in slist() and 'block=' not in blist(), (slist()+' || '+blist()).replace('\n',' ; ')[:260])
    c=chain(); chk('postreboot chain gone', 'No chain' in c or 'No chain/target/match' in c, c.replace('\n',' ; ')[:200])
    # restore router time to host
    stamp=time.strftime('%Y.%m.%d-%H:%M:%S', time.gmtime())
    r=api('sync_time', stamp)
    chk('restore router time', 'ok=1' in r, r[:100])
finally:
    try:
        cleanup(); time.sleep(2)
    except Exception as e:
        print('final cleanup error', e)
    print('OVERALL', 'PASS' if ok else 'FAIL')
