import pathlib,re
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
app=(b/'app.js').read_text(encoding='utf-8')
for term in ['var state = {','function fmtRate','function fmtBytes','function fmtUptime','function navigate(','function loadClients(','function renderClients(','function startPolling(','function stopPolling(','async function loadTraffic','if (action === \'refresh\')','function handleAction','data-action="refresh"','function drawTrafficChart']:
    i=app.find(term)
    print('=====',term,i)
    if i>=0: print(app[max(0,i-100):i+1400])
css=(b/'styles.css').read_text(encoding='utf-8')
for term in ['.card ','.card-head','.card-title','.mono','.table-wrap','.traffic-grid','--muted','--faint']:
    i=css.find(term)
    print('=====CSS',term,i, css[max(0,i-80):i+380] if i>=0 else '')
print('=====api.sh')
print((b/'api.sh').read_text(encoding='utf-8'))
