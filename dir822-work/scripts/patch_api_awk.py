import pathlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
for p in [base/'nexus'/'api.sh', base/'extracted'/'nexustest_stage'/'api.sh']:
    t=p.read_text(encoding='utf-8')
    old='''  cat /proc/net/ip_conntrack 2>/dev/null || cat /proc/net/nf_conntrack 2>/dev/null'''
    new='''  awk '{print}' /proc/net/ip_conntrack 2>/dev/null || awk '{print}' /proc/net/nf_conntrack 2>/dev/null'''
    if old in t:
        t=t.replace(old,new,1)
        p.write_text(t,encoding='utf-8',newline='\n')
        print('patched',p)
