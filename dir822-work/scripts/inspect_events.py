import pathlib,re
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
R=b/'extracted/rootfs'
pats=['WAN-1.DHCP.RENEW','WAN-1.DHCP.RELEASE','WAN-1.PPP.DIALUP','WAN-1.PPP.HANGUP','.PPP.DIALUP','DHCP.RENEW','ReStart','RenewWanConnection']
for pat in pats:
    print('===',pat)
    n=0
    for p in R.rglob('*'):
        if not p.is_file(): continue
        try:
            if p.stat().st_size>2_000_000: continue
            s=p.read_text(encoding='utf-8',errors='replace')
        except Exception: continue
        if pat in s:
            idx=s.find(pat)
            print(' ', p.relative_to(R), p.stat().st_size, '|', s[max(0,idx-90):idx+160].replace('\n',' ')[:260])
            n+=1
            if n>=12: break
print('=== old js elsewhere')
for p in b.rglob('*'):
    if not p.is_file() or 'backup' in p.parts or 'extracted' in p.parts: continue
    try:
        if p.stat().st_size>2_000_000: continue
        s=p.read_text(encoding='utf-8',errors='replace')
    except Exception: continue
    if 'RenewWanConnection' in s and p.suffix.lower() in ('.js','.py','.md','.txt'):
        print(' ', p.relative_to(b), p.stat().st_size)
print('=== ntp_run.sh on disk?')
for cand in ['etc/scripts/ntp_run.sh','usr/share/ntp_run.sh','var/ntp_run.sh']:
    p=R/cand
    print(cand, p.exists())
print('=== etc/init0.d files')
print(sorted(x.name for x in (R/'etc/init0.d').iterdir()))
