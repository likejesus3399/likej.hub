import pathlib,re
d=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\cgibin').read_bytes()
print('len',len(d))
for pat in [b'account',b'passwd',b'Password',b'/device',b'/runtime',b'hnap',b'Admin',b'login_',b'PrivateKey']:
    print('===',pat)
    seen=set()
    for m in re.finditer(re.escape(pat),d):
        s=m.start(); a=s
        while a>0 and 32<=d[a-1]<127: a-=1
        e=s
        while e<len(d) and 32<=d[e]<127: e+=1
        key=(a,e)
        if key in seen: continue
        seen.add(key)
        print(hex(a),repr(d[a:e][:300]))
