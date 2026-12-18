import requests,pathlib
urls={
 'encimg.rs':'https://raw.githubusercontent.com/devttys0/delink/main/src/encimg.rs',
 'delink_repo':'https://api.github.com/repos/devttys0/delink/contents/src',
}
for k,u in urls.items():
    r=requests.get(u,timeout=20)
    print('===',k,r.status_code,len(r.content))
    if k.endswith('.rs'):
        pathlib.Path(r'G:\impl\likej.hub\dir822-work\scripts\encimg.rs').write_bytes(r.content)
        print(r.text[:6000])
    else:
        print(r.text[:2000])
