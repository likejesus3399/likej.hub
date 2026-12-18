import pathlib,re
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
for m in list(re.finditer(r'mac\b', t))[:40]:
    i=m.start()
    seg=t[max(0,i-80):i+120].replace('\n',' ')
    if 'wan' in seg or 'Mac' in seg or 'mac:' in seg:
        print(i, seg)
print('===== renderInternet =====')
i=t.find('function renderInternet')
print(t[i:i+5200])
