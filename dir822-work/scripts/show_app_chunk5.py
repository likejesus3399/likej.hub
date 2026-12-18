import pathlib
p=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\nexus\\app.js')
L=p.read_text(encoding='utf-8').splitlines()
for a,b in [(269,340),(930,950),(1765,1785),(1,70)]:
    print('====',a,b)
    for i in range(a-1,min(b,len(L))): print(f'{i+1}: {L[i]}')
