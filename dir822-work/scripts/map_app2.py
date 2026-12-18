import pathlib,re
p=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\nexus\\app.js')
L=p.read_text(encoding='utf-8').splitlines()
pats=[r'function (startTrafficPolling|stopTrafficPolling|updateTrafficUI|loadTraffic|apiCall|navigate|renderPage|init|openModal|closeModal|showModal|toast|fmtBytes|fmtDuration|esc|icon|parseClients|loadClients|saveClient|refreshPage|clientFiltered|trafficSparkline|renderClientModal|editClient|updateDashboardLive|startPolling|stopPolling)', r'DOMContentLoaded', r'async function init', r'function modal', r'function pageHead', r'data-action="edit-client"', r'action === .edit-client', r'if \(action ===', r'state\.page ===']
for i,l in enumerate(L,1):
    if any(re.search(x,l) for x in pats):
        print(i, l[:220])
