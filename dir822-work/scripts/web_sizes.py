import os
base=r'G:\impl\likej.hub\dir822-work\extracted\rootfs'
for p in ['htdocs/web','htdocs/web/js','htdocs/web/css','htdocs/web/image','htdocs/web/info','htdocs/web/hnap','htdocs','usr/sbin','lib','var']:
    fp=os.path.join(base,p)
    tot=0; n=0
    for root,dirs,files in os.walk(fp):
        for f in files:
            try: tot+=os.path.getsize(os.path.join(root,f)); n+=1
            except: pass
    print(p, n, tot)
# top web files by size
arr=[]
for root,dirs,files in os.walk(os.path.join(base,'htdocs','web')):
    for f in files:
        fp=os.path.join(root,f)
        try: arr.append((os.path.getsize(fp), os.path.relpath(fp, os.path.join(base,'htdocs','web'))))
        except: pass
for s,p in sorted(arr, reverse=True)[:30]: print(s,p)
