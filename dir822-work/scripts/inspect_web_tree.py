import os,pathlib
web=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
for e in sorted(os.scandir(web), key=lambda x:x.name.lower()):
    if e.is_dir(follow_symlinks=False):
        n=0; sz=0
        for dp,dn,fn in os.walk(e.path):
            for f in fn:
                try: sz+=os.path.getsize(os.path.join(dp,f)); n+=1
                except: pass
        print('DIR ',e.name,'files',n,'bytes',sz)
    elif e.is_symlink():
        print('LINK',e.name,'->',os.readlink(e.path))
    else:
        print('FILE',e.name,e.stat().st_size)
print('--- config dir'); 
for p in sorted((web/'config').rglob('*')): print(' ',p.relative_to(web))
print('--- info dir');
for p in sorted((web/'info').rglob('*')): print(' ',p.relative_to(web), p.stat().st_size if p.is_file() else '')
print('--- js top');
for p in sorted((web/'js').iterdir()): print(' ',p.name, 'DIR' if p.is_dir() else p.stat().st_size)
