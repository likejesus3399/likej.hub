import pathlib,shlex,os
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
lst=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs.list')
paths=set()
for line in lst.read_text(encoding='utf-8').splitlines():
    if not line.strip(): continue
    tok=line.split()
    kind=tok[0]
    # handle quotes
    try: toks=shlex.split(line)
    except: toks=line.split()
    paths.add(toks[1].lstrip('/'))
actual=set()
for dp,dn,fn in os.walk(root):
    rel=os.path.relpath(dp,root).replace(os.sep,'/')
    if rel!='.': actual.add(rel)
    for f in fn:
        r=(rel+'/'+f).lstrip('./')
        actual.add(r)
print('list entries',len(paths),'actual entries',len(actual))
print('in list not tree:',sorted(paths-actual)[:30])
print('in tree not list:',sorted(actual-paths)[:60])
# check parent dirs listed for nexus/web/etc
for p in ['etc','etc/init0.d','htdocs','htdocs/web','htdocs/web/nexus']:
    print(p,'in list',p in paths,'in tree',p in actual)
