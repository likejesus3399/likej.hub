import pathlib
t=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js').read_text(encoding='utf-8')
def show(term, before=0, after=1200, nth=0):
    idx=-1
    for _ in range(nth+1):
        idx=t.find(term, idx+1)
    print('===== TERM',term,'at',idx)
    if idx<0: return
    print(t[max(0,idx-before):idx+after])
for term, after in [
 ('var state =', 2200),
 ('function navigate', 2600),
 ('function stopPolling', 2400),
 ('function loadClients', 1500),
 ('function renderClients', 3200),
 ('load-clients', 800),
 ('function drawChart', 2000),
 ('updateDashboardLive', 1800),
 ('saveClient(', 1800),
]:
    show(term, 0, after)
