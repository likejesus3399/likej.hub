import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
for term in ['function hmacAuth','function getPriv','function getUid','function tsNow','function renderSystem','changePassword','backupConfig']:
    i=t.find(term)
    print(term, i)
    if i>=0: print(t[i:i+500])
