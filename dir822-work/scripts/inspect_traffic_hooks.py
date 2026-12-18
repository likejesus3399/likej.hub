import pathlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
print('===== api.sh =====')
print((base/'api.sh').read_text(encoding='utf-8'))
css=(base/'styles.css').read_text(encoding='utf-8')
print('===== css :root =====')
print(css[:1700])
app=(base/'app.js').read_text(encoding='utf-8')
for label,term,pre,post in [
 ('fmtRate','function fmtRate(',0,900),
 ('loadClients','function loadClients()',0,1200),
 ('renderClients','function renderClients()',0,2200),
 ('navigate','function navigate(',0,1700),
 ('startPolling','function startPolling()',0,1300),
 ('stopPolling','function stopPolling()',0,500),
 ('refresh','action === \'refresh\'',600,1600),
]:
    i=app.find(term)
    print('=====',label,i)
    if i>=0: print(app[max(0,i-pre):i+post])
    else: print('NOT FOUND')
