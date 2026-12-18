import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
i=t.find('function renderLan')
print(t[i:i+5200])
print('===== loadDevice start =====')
i=t.find('async function loadDevice')
print(t[i:i+2600])
