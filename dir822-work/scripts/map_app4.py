import pathlib, re
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
L=p.read_text(encoding='utf-8').splitlines()
for i,l in enumerate(L,1):
    if re.search(r'function [A-Za-z0-9_]+\(', l) and any(k in l for k in ['renderClients','loadClients','startTraffic','stopTraffic','startPolling','stopPolling','initTraffic','updateDashboard','navigate','refreshPage','openEditClient','openRebootModal','doReboot','boot','init','applyClients','renderClientModal','showClient','editClient']):
        print('FN',i,l.strip()[:180])
print('--- key refs ---')
for i,l in enumerate(L,1):
    if any(k in l for k in ['trafficTimer','trafficPoll','loadTraffic()','loadTraffic(','setInterval','clearInterval','DOMContentLoaded','state.blocks','reset-traffic','edit-client','delete-lease','clientsBody','macfilters','navigatePage']):
        print(i, l.strip()[:200])
