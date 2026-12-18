import pathlib
L=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js').read_text(encoding='utf-8').splitlines()
for i in range(2700,len(L)): print(f'{i+1}: {L[i]}')
