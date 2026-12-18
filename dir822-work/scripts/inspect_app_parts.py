import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
L=(b/'nexus/app.js').read_text(encoding='utf-8').splitlines()
for a,bn in [(300,455),(500,560),(995,1045),(1055,1125),(1415,1565),(1850,1895)]:
    print('===',a,bn)
    for i in range(a-1,min(bn,len(L))): print(f'{i+1}: {L[i][:340]}')
