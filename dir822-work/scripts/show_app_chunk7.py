import pathlib
L=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js').read_text(encoding='utf-8').splitlines()
def show(a,b):
    print('=====',a,b)
    for i in range(a-1,min(b,len(L))): print(f'{i+1}: {L[i]}')
show(300,430)
show(700,780)
show(1810,1898)
show(2260,2410)
