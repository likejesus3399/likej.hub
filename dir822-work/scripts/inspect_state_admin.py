import pathlib,re
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
for m in list(re.finditer(r'state\.admin|GetAdministrationSettings', t)):
    i=m.start(); print('---',i, t[max(0,i-120):i+220].replace('\n',' '))
