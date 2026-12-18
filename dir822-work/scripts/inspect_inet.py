import pathlib,re
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
R=b/'extracted/rootfs'
def dump(rel, pats=None, maxlen=12000):
    p=R/rel
    print('\n===== '+rel+(' '+str(p.stat().st_size) if p.exists() else ' MISSING')+' =====')
    if not p.exists(): return
    t=p.read_text(encoding='utf-8',errors='replace')
    if pats is None:
        print(t[:maxlen]); return
    for pat in pats:
        for m in re.finditer(pat,t):
            a=max(0,m.start()-300); e=min(len(t),m.end()+500)
            print('--',pat,'--')
            print(t[a:e])
            break
dump('etc/scripts/udhcpc_watchdog.sh')
dump('etc/services/INET/inet_ipv4.php', [r'DHCP\.RENEW', r'udhcpc', r'inet_ipv4'])
for rel in ['etc/services/INET/interface.php','etc/services/INET.php','etc/services/INET/inet_ppp4.php']:
    p=R/rel
    print('\n#####',rel,p.exists(), p.stat().st_size if p.exists() else '')
    if p.exists():
        t=p.read_text(encoding='utf-8',errors='replace')
        if rel.endswith('inet_ppp4.php'):
            for pat in [r'PPP\.DIALUP', r'PPP\.HANGUP', r'dialupsh', r'function DIALUP']:
                m=re.search(pat,t)
                if m: print('--',pat,'--\n',t[max(0,m.start()-400):m.end()+700])
        else:
            print(t[:5000])
print('\n### find INET service')
for p in sorted((R/'etc/services').iterdir()):
    if 'INET' in p.name or 'WAN' in p.name: print(p.name, p.stat().st_size)
