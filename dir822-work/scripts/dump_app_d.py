import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
L=(b/'nexus/app.js').read_text(encoding='utf-8').splitlines()
# locate renderClients
for i,l in enumerate(L,1):
    if 'function renderClients' in l or 'data-action="block' in l or 'block-' in l or 'updateClientsTable' in l or 'clientsBody' in l:
        print('HIT',i,l[:200])
for a,bn in [(1085,1240),(1260,1400),(2280,2580),(2650,2782)]:
    print(f'===== {a}-{bn} =====')
    for i in range(a-1,min(bn,len(L))):
        print(f'{i+1}: {L[i]}')
