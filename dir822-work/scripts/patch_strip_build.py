import pathlib, shutil, shlex, os
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
# 1) patch login.htm/login.html auto-redirect when valid session
for n in ['login.htm','login.html']:
    p=base/'nexus'/n
    t=p.read_text(encoding='utf-8')
    marker='var remember = document.getElementById(\'rememberMe\');'
    if 'validSessionCheck' not in t:
        assert marker in t
        snippet=marker+'''

      // validSessionCheck: if an existing HNAP session is still valid, skip login
      (function () {
        var c = sessionStorage.getItem('Cookie'), k = sessionStorage.getItem('PrivateKey');
        if (!c || !k) return;
        try {
          var ts = Math.floor(Date.now() / 1000) % 2000000000;
          var sa = '"http://purenetworks.com/HNAP1/GetDeviceSettings"';
          var au = String(hex_hmac_md5(k, ts + sa)).toUpperCase() + ' ' + ts;
          var body = '<?xml version="1.0" encoding="utf-8"?><soap:Envelope xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body><GetDeviceSettings xmlns="http://purenetworks.com/HNAP1/"></GetDeviceSettings></soap:Body></soap:Envelope>';
          fetch('/HNAP1/', { method: 'POST', credentials: 'same-origin', headers: { 'Content-Type': 'text/xml; charset=utf-8', 'SOAPAction': sa, 'HNAP_AUTH': au }, body: body })
            .then(function (r) { return r.text(); })
            .then(function (txt) { if (txt.indexOf('GetDeviceSettingsResult>OK<') >= 0) { window.location.replace('index.htm'); } else { throw new Error('stale'); } })
            .catch(function () { sessionStorage.removeItem('Cookie'); sessionStorage.removeItem('PrivateKey'); sessionStorage.removeItem('Username'); });
        } catch (e) { sessionStorage.removeItem('Cookie'); sessionStorage.removeItem('PrivateKey'); sessionStorage.removeItem('Username'); }
      })();'''
        t=t.replace(marker,snippet,1)
        p.write_text(t,encoding='utf-8',newline='\n')
        print('patched',n,len(t))
# 2) copy nexus files into rootfs
root=base/'extracted'/'rootfs'
dest=root/'htdocs'/'web'/'nexus'
for f in ['login.htm','login.html','index.htm','index.html','styles.css','hmac_md5.js','AES.js','app.js','api.php','api.sh']:
    shutil.copyfile(base/'nexus'/f, dest/f)
# 3) filter rootfs.list by existing paths
lst=base/'extracted'/'rootfs.list'
out=[]
removed=0
for line in lst.read_text(encoding='utf-8').splitlines():
    if not line.strip(): continue
    toks=shlex.split(line)
    kind=toks[0]; path=toks[1]
    if kind=='nod':
        out.append(line); continue
    fs=root/path.lstrip('/')
    if os.path.lexists(fs):
        out.append(line)
    else:
        removed+=1
lst.write_text('\n'.join(out)+'\n',encoding='utf-8',newline='\n')
print('list lines',len(out),'removed missing',removed)
# verify tree vs list paths
paths=set(shlex.split(l)[1].lstrip('/') for l in out)
missing=[]
for dp,dn,fn in os.walk(root):
    rel=os.path.relpath(dp,root).replace(os.sep,'/')
    if rel!='.' and rel not in paths: missing.append(rel)
    for f in fn:
        r=(rel+'/'+f).lstrip('./')
        if r not in paths: missing.append(r)
print('tree not in list',missing[:20],len(missing))
