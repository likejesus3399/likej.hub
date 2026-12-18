import pathlib
L=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js').read_text(encoding='utf-8').splitlines()
def show(a,b):
    print('=====',a,b)
    for i in range(a-1,min(b,len(L))): print(f'{i+1}: {L[i]}')
show(1350,1425)
show(2410,2500)
show(2500,2614)
