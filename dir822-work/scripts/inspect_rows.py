import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
i=t.find('<tbody id="clientsBody">')
print(t[i:i+1800])
print('===== firewall rule row =====')
i=t.find("return '<tr><td><strong>' + esc(r.name || '未命名')")
print(t[i:i+1000])
