import pathlib,re
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
print('API.SH len', (b/'api.sh').stat().st_size)
print((b/'api.sh').read_text(encoding='utf-8'))
print('API.PHP len', (b/'api.php').stat().st_size)
print((b/'api.php').read_text(encoding='utf-8'))
t=(b/'app.js').read_text(encoding='utf-8')
for term, pre, post in [
 ('function fmtRate(',0,1200),
 ('function loadClients(',0,1400),
 ('function renderClients(',0,2600),
 ('async function navigate(',0,1100),
 ('function startPolling(',0,1500),
 ('function stopPolling(',0,700),
 ("if (action === 'refresh')",500,600),
 ('function clientFiltered(',0,900),
 ('function drawTrafficChart(',0,1800),
]:
    i=t.find(term)
    print('\n====',term,'@',i)
    print(t[max(0,i-pre):i+post] if i>=0 else 'NOT FOUND')
