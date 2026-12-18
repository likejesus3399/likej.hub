import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
L=(b/'nexus/app.js').read_text(encoding='utf-8').splitlines()
ranges=[(120,235),(312,450),(620,875)]
for a,bn in ranges:
    print('===',a,bn)
    for i in range(a-1,min(bn,len(L))): print(f'{i+1}: {L[i][:400]}')
