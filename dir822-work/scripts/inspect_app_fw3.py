import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
i=t.find("if (kind === 'add-firewall')")
print(t[i:i+1700])
print('===== openAddFirewall complete =====')
i=t.find('function openAddFirewall()')
j=t.find('function openAddPriority()')
print(t[i:j])
