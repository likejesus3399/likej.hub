import pathlib,re
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
for term in ['function saveFirewall','add-firewall','firewall']:
    idxs=[m.start() for m in re.finditer(re.escape(term),t)]
    print(term, idxs[:10])
i=t.find('function saveFirewall')
print(t[i:i+3600])
print('===== add-firewall modal/form =====')
i=t.find("data-form=\"add-firewall\"")
print(t[i-1600:i+2600])
