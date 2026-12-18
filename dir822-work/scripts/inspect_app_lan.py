import pathlib,re
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
for term in ['async function saveLan','async function loadLan','function loadLan','state.network =']:
    print(term, t.find(term))
i=t.find('async function saveLan')
print(t[i:i+3800])
print('===== loadLan/network =====')
for m in list(re.finditer(r'loadLan\(|GetNetworkSettings|GetRouterLanSettings|GetAdvNetworkSettings', t))[:8]:
    i=m.start(); print('---',i); print(t[max(0,i-300):i+500])
