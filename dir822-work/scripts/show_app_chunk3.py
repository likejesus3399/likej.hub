import pathlib,re
p=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\nexus\\app.js')
L=p.read_text(encoding='utf-8').splitlines()
for i,l in enumerate(L,1):
    if re.search(r'function (openEditClient|openRebootModal|doReboot|openAddLease|loadClients|refreshPage)', l):
        print(i,l[:200])
def show(a,b):
    print('=====',a,b)
    for i in range(a-1,min(b,len(L))): print(f'{i+1}: {L[i]}')
# find openEditClient
for i,l in enumerate(L,1):
    if 'function openEditClient' in l:
        show(i-10,i+110); break
for i,l in enumerate(L,1):
    if 'function openRebootModal' in l:
        show(i-5,i+95); break
