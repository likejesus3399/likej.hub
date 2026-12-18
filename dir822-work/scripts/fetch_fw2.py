import requests, pathlib, zipfile, hashlib
out=pathlib.Path(r'G:\impl\likej.hub\dir822-work\firmware'); out.mkdir(exist_ok=True)
base='https://legacyfiles.us.dlink.com'
# list full dir
r=requests.get(base+'/DIR-822/Firmware/',timeout=20)
import re
links=re.findall(r'HREF="([^"]+)"',r.text)
print('links:'); [print(x) for x in links]
target=[x for x in links if '3.15' in x and x.lower().endswith('.zip')]
print('targets',target)
for t in target:
    fn=out/pathlib.PurePosixPath(t).name
    if not fn.exists():
        rr=requests.get(base+t,timeout=120)
        print('get',t,rr.status_code,len(rr.content))
        fn.write_bytes(rr.content)
    print(fn.name,fn.stat().st_size,hashlib.md5(fn.read_bytes()).hexdigest())
    with zipfile.ZipFile(fn) as z:
        print('zip:',[(i.filename,i.file_size) for i in z.infolist()])
        z.extractall(out/fn.stem)
