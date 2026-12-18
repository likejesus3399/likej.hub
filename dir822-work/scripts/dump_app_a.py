import pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
L=(b/'nexus/app.js').read_text(encoding='utf-8').splitlines()
ranges=[(312,455),(455,620),(620,880),(950,1100)]
for a,bn in ranges:
    print(f'===== {a}-{bn} =====')
    for i in range(a-1,min(bn,len(L))):
        print(f'{i+1}: {L[i]}')
