import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
t=(b/'nexus/app.js').read_text(encoding='utf-8')
L=t.splitlines()
for kw in ['RENDERERS','LOADERS','var state =','renderInternet','renew-wan','wan-type','loadClients','parseClients','clientsBody','renderClients','renderClientRow','function openModal','function closeModal','function parseBlockList','function loadBlocks','function blockRemaining','function startBlockTicker']:
    print('---',kw)
    for i,l in enumerate(L,1):
        if kw in l: print(i, l[:220])
print('=== internet render region ===')
for i,l in enumerate(L,1):
    if 'function renderInternet' in l or '網際網路' in l and ('pageHead' in l or 'card-title' in l):
        print(i,l[:200])
