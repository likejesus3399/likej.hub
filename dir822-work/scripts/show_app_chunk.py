import pathlib
p=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\nexus\\app.js')
L=p.read_text(encoding='utf-8').splitlines()
def show(a,b):
    print('===== lines',a,'-',b)
    for i in range(a-1,min(b,len(L))): print(f'{i+1}: {L[i]}')
show(1240,1390)
