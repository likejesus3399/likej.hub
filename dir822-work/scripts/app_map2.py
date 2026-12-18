import pathlib,re
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
t=(b/'nexus/app.js').read_text(encoding='utf-8')
L=t.splitlines()
print('LEN', len(t), 'LINES', len(L))
for kw in ['block-on','blocks','loadBlock','renderBlock','blocklist','blockList','BLOCK','定時','限時','封鎖','renew-wan','wan-type','saveNetwork','loadNetwork','renderInternet','loadInternet','internetStatus','wanStatus','GetWanSettings','SetWanSettings','SetWAN','Reboot','apiCall','hnap(','schedules','schedule','排程']:
    hits=[i+1 for i,l in enumerate(L) if kw in l]
    print(f'{kw}: {len(hits)} hits {hits[:90]}')
