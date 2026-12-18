import pathlib, shutil, os
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
root=base/'extracted'/'rootfs'
web=root/'htdocs'/'web'
for src,dst in [('extracted/custom_fixed.seama','backup/custom_fixed_v1.seama'),('extracted/r.bin','backup/r_v1.bin'),('extracted/rootfs.list','backup/rootfs.list.v1'),('extracted/rootfs_nexus.squashfs','backup/rootfs_nexus_v1.squashfs')]:
    shutil.copyfile(base/src, base/dst)
print('backed up v1 artifacts')
redir = '''<!doctype html>
<html lang="zh-Hant">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<meta http-equiv="cache-control" content="no-cache">
<meta http-equiv="refresh" content="0; url=/nexus/login.htm">
<title>NEXUS · 重新導向</title>
<script>location.replace('/nexus/login.htm');</script>
</head>
<body style="background:#071019;color:#d7e7f4;font-family:sans-serif;text-align:center;padding-top:80px">
<p>正在前往 NEXUS 管理介面…</p>
<p><a href="/nexus/login.htm" style="color:#22d3ee">若未自動跳轉，請點此處</a></p>
</body>
</html>
'''.encode('utf-8')
keep_html={'Index.html'}
removed=0
for p in list(web.iterdir()):
    name=p.name
    if p.is_dir():
        if name in ('nexus','hnap','js','info','docs'):
            continue
        shutil.rmtree(p); removed+=1; print('removed dir',name)
    else:
        if name.lower().endswith(('.html','.htm')) and name not in keep_html:
            p.unlink(); removed+=1
print('removed top html entries',removed)
(web/'Index.html').write_bytes(redir)
for p in list((web/'info').iterdir()):
    if p.name not in ('Login.html','MobileLogin.html'):
        if p.is_dir(): shutil.rmtree(p)
        else: p.unlink()
        print('removed info',p.name)
(web/'info'/'Login.html').write_bytes(redir)
(web/'info'/'MobileLogin.html').write_bytes(redir)
js=web/'js'
for p in list(js.iterdir()):
    if p.name=='localization' and p.is_dir(): continue
    if p.is_dir(): shutil.rmtree(p)
    else: p.unlink()
print('js remaining', [p.name for p in js.iterdir()])
loc=js/'localization'
if not loc.exists(): loc.mkdir()
print('info remaining', [p.name for p in (web/'info').iterdir()])
print('top remaining', sorted(p.name for p in web.iterdir()))
