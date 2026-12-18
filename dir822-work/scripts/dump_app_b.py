import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
L=(b/'nexus/app.js').read_text(encoding='utf-8').splitlines()
for a,bn in [(1475,1560),(1560,1800)]:
    print(f'===== {a}-{bn} =====')
    for i in range(a-1,min(bn,len(L))):
        print(f'{i+1}: {L[i]}')
