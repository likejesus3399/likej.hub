import pathlib
L=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js').read_text(encoding='utf-8').splitlines()
for i in range(1253,1353): print(f'{i+1}: {L[i]}')
