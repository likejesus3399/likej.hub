import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
i=t.find('async function loadSystem')
print(t[i:i+1700])
i=t.find("infoRows([\n        ['型號'")
if i<0:
    i=t.find("['型號',")
print('===== renderSystem info =====')
print(t[max(0,i-900):i+2600])
