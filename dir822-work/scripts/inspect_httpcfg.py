import pathlib,re
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\etc\services\HTTP\httpcfg.php')
t=p.read_text(encoding='utf-8',errors='replace')
for term in ['authcgi','Index.html','Login.html','Author','Public','Access','Authentication','acl','Auth','htm']:
    idxs=[m.start() for m in re.finditer(re.escape(term),t)]
    print('=====',term,idxs[:12],len(idxs))
    for i in idxs[:3]:
        print(t[max(0,i-400):i+700])
        print('---')
