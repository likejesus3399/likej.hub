import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
L=p.read_text(encoding='utf-8').splitlines()
def show(a,b):
    print('=====',a,b)
    for i in range(a-1,min(b,len(L))): print(f'{i+1}: {L[i]}')
show(300,360)
show(700,770)
show(1280,1405)
show(1820,1885)
show(2360,2410)
