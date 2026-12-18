import pathlib,re
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
L=p.read_text(encoding='utf-8').splitlines()
for i,l in enumerate(L,1):
    if re.search(r'loadTraffic\(|trafficTimer|setInterval|clearInterval|setTimeout|poll|loadClients\(\)|async function loadClients|function renderClients|edit-client|delete-lease', l):
        print(i, l[:220])
