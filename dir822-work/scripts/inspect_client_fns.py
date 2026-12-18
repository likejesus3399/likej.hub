import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
for term in ['function clientSignal','function clientConn','function clientIcon']:
    i=t.find(term)
    print('=====',term)
    print(t[i:i+500])
