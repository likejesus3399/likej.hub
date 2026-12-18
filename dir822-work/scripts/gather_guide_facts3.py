import pathlib,os
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
web=b/'extracted'/'rootfs'/'htdocs'/'web'
print('web entries:')
for name in sorted(os.listdir(web)):
    p=web/name
    try: st=os.lstat(p); print(name, 'link' if os.path.islink(p) else ('dir' if os.path.isdir(p) else st.st_size))
    except Exception as e: print(name,'ERR',e)
print('etc/config:')
cfg=b/'extracted'/'rootfs'/'etc'/'config'
for name in sorted(os.listdir(cfg)):
    p=cfg/name
    print(name, 'dir' if os.path.isdir(p) else p.stat().st_size)
print('init0.d:')
for name in sorted(os.listdir(b/'extracted'/'rootfs'/'etc'/'init0.d')):
    print(name)
print('backup FULL');
for p in sorted((b/'backup').iterdir()): print(p.name,p.stat().st_size)
print('nexus/dev tests');
for d in ['nexus-dev','ui-prototype']:
    q=b/d
    if q.exists(): print(d, [x.name for x in list(q.iterdir())[:20]])
