import pathlib,re
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
t=(b/'nexus/app.js').read_text(encoding='utf-8')
L=t.splitlines()
print('=== app.js len', len(t), 'lines', len(L))
for kw in ['function hnap','function hnapSet','function apiCall','async function loadNetwork','function renderNetwork','wanType','WANType','GetWanSettings','RenewWan','network =','state.network','async function boot','function syncRouterClock','clock']:
    print('---',kw)
    for i,l in enumerate(L,1):
        if kw in l: print(i, l[:260])
