import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
L=(b/'nexus/app.js').read_text(encoding='utf-8').splitlines()
for a,bn in [(1400,1545),(1840,1970),(2000,2070),(2330,2520),(2520,2635),(2635,2782)]:
    print('===',a,bn)
    for i in range(a-1,min(bn,len(L))): print(f'{i+1}: {L[i][:330]}')
