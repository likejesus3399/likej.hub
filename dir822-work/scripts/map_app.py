import pathlib,re
p=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\nexus\\app.js')
lines=p.read_text(encoding='utf-8').splitlines()
print('lines',len(lines),'bytes',p.stat().st_size)
for i,l in enumerate(lines,1):
    if re.search(r'(^|\\s)(async )?function (loadClients|renderClients|parseClients|clientFiltered|loadTraffic|renderTraffic|startTraffic|stopTraffic|startPolling|stopPolling|navigate|renderPage|openModal|closeModal|showModal|apiCall|hnap|refreshPage|saveClient|init|boot|toast|esc|fmtDuration|fmtRate|fmtBytes|renderTrafficMonitor|drawSpark)', l) or 'data-action="edit-client"' in l or 'reset-traffic' in l or 'traffic-card' in l or 'trafficState' in l or 'conntrack' in l.lower():
        print(i, l[:220])
