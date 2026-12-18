import pathlib
L=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js').read_text(encoding='utf-8').splitlines()
for a,b in [(1875,1975)]:
    for i in range(a-1,b): print(f'{i+1}: {L[i][:300]}')
