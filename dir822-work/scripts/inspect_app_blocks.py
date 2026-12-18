import pathlib,re
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
L=p.read_text(encoding='utf-8').splitlines()
print('lines',len(L),'bytes',p.stat().st_size)
def show(a,b):
    print('=====',a,b)
    for i in range(a-1,min(b,len(L))): print(f'{i+1}: {L[i]}')
# locate key markers
marks={}
for i,l in enumerate(L,1):
    for key in ['state.blocks','function parseBlockList','function loadBlocks','function updateClientsTable','function renderClientRow','function openBlockClient','function doBlockClient','function doUnblockClient','kind === \'block-client\'','action === \'block-client\'','action === \'unblock-client\'','async function loadClients','function startTrafficPolling','function updateBlockCountdown']:
        if key in l: marks.setdefault(key,[]).append(i)
print(marks)
for key in ['state.blocks','function parseBlockList','function loadBlocks','function updateClientsTable','function renderClientRow','function openBlockClient','function doBlockClient','function doUnblockClient']:
    for n in marks.get(key,[])[:1]:
        show(max(1,n-2),min(len(L),n+35))
