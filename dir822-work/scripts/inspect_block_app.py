import pathlib
L=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js').read_text(encoding='utf-8').splitlines()
for a,b in [(2380,2445),(2678,2702),(2525,2545)]:
    print('---',a,b)
    for i in range(a-1,min(b,len(L))):
        print(f'{i+1}: {L[i][:340]}')
