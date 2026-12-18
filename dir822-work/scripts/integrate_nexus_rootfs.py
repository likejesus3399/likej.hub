import pathlib, shutil
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
nexus=base/'nexus'
root=base/'extracted'/'rootfs'
dest=root/'htdocs'/'web'/'nexus'
dest.mkdir(parents=True, exist_ok=True)
files=['login.htm','login.html','index.htm','index.html','styles.css','hmac_md5.js','AES.js','app.js','api.php','api.sh']
for f in files:
    shutil.copyfile(nexus/f, dest/f)
# init script
script = b'#!/bin/sh\nif [ "$1" = "start" ]; then\n  mkdir -p /var/htdocs/web\n  rm -rf /var/htdocs/web/nexus\n  ln -s /htdocs/web/nexus /var/htdocs/web/nexus\nfi\n'
(root/'etc'/'init0.d'/'S20nexus.sh').write_bytes(script)
# update list
lst=base/'extracted'/'rootfs.list'
lines=lst.read_text(encoding='utf-8').splitlines()
keep=[l for l in lines if '/htdocs/web/nexus' not in l and '/etc/init0.d/S20nexus.sh' not in l]
keep.append('dir /htdocs/web/nexus 0775 0 0')
for f in sorted(files):
    keep.append('file /htdocs/web/nexus/%s 0664 0 0 htdocs/web/nexus/%s' % (f,f))
keep.append('file /etc/init0.d/S20nexus.sh 0775 0 0 etc/init0.d/S20nexus.sh')
lst.write_text('\n'.join(keep)+'\n', encoding='utf-8', newline='\n')
print('integrated',len(files),'files; list lines',len(keep))
for f in files:
    print(f,(dest/f).stat().st_size)
