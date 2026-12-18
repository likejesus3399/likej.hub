import pathlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
for f in ['blockctl.sh','blockd.sh']:
    t=(base/f).read_text(encoding='utf-8')
    print('====',f,'len',len(t),'CRLF',t.count('\r\n'))
    for i,l in enumerate(t.splitlines(),1):
        print(f'{i}: {l}')
