import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
i=t.find('async function loadLan')
print(t[i:i+2600])
print('===== state.network initial =====')
i=t.find('state.network =')
print(t[max(0,i-400):i+800])
