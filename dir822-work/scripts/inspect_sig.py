import pathlib,re
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
for m in re.finditer('訊號', t):
    i=m.start()
    print('---',i)
    print(t[max(0,i-450):i+450])
