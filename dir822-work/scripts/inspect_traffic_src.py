import pathlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
print('API.SH:'); print((base/'api.sh').read_text(encoding='utf-8'))
t=(base/'app.js').read_text(encoding='utf-8')
for term in ['function renderClients','function loadClients','function loadPage','startPolling','stopPolling','function apiCall','function hnapSet','PAGE_META']:
    i=t.find(term)
    print('\n===== '+term+' at '+str(i)); print(t[i:i+1800] if i>=0 else 'NONE')
