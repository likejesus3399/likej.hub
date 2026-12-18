import pathlib
L=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js').read_text(encoding='utf-8').splitlines()
print('total', len(L))
for i in range(len(L)-130, len(L)):
    print(f'{i+1}: {L[i][:320]}')
