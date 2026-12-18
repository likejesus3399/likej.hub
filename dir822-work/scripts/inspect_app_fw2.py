import pathlib,re
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
for term in ['function buildIPv4FirewallInner','add-firewall\"','add-firewall\'']:
    print(term, t.find(term))
i=t.find('function buildIPv4FirewallInner')
print(t[i:i+2200])
for m in re.finditer(r"add-firewall", t):
    i=m.start()
    print('---',i)
    print(t[max(0,i-700):i+900])
