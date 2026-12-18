import pathlib
root=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs')
for sub in ['bin','sbin','usr/bin','usr/sbin']:
    p=root/sub
    names=sorted(x.name for x in p.iterdir()) if p.exists() else []
    print(sub, [n for n in names if n in ['sh','ash','busybox','sed','grep','egrep','sleep','mktemp','mv','rm','mkdir','touch','date','tr','cut','cat','wc','cmp','head','tail','awk','printf','echo','kill','killall','ps','expr','test','true','false','sort','uniq','xargs','cp','ln','ls','chmod','id','basename','dirname','readlink']])
