import pathlib
p=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\nexus\\app.js')
L=p.read_text(encoding='utf-8').splitlines()
def show(a,b):
    print('===== lines',a,'-',b)
    for i in range(a-1,min(b,len(L))): print(f'{i+1}: {L[i]}')
show(190,260)
show(700,745)
show(960,1030)
show(1790,1885)
show(2325,2395)
show(2570,2614)
