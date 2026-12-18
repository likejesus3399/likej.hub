import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
t=(b/'nexus/app.js').read_text(encoding='utf-8')
L=t.splitlines()
for a,bn in [(145,265),(620,875),(2040,2140),(2450,2525),(2745,2782)]:
    print('===',a,bn)
    for i in range(a-1,min(bn,len(L))): print(f'{i+1}: {L[i][:360]}')
