import os,pathlib
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
for name in ['fwupdater','seama','cgibin']:
    hits=list(root.rglob(name))
    print(name)
    for p in hits[:10]:
        try:
            st=os.lstat(p)
            link=os.readlink(p) if os.path.islink(p) else ''
            print(' ',str(p.relative_to(root)),st.st_size,st.st_mode,link)
        except Exception as e:
            print(' ',p,e)
