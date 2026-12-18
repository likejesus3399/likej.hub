import requests
paths=[
 'target/linux/realtek/image/Makefile',
 'target/linux/realtek/rtl8197d/config-4.14',
 'target/linux/realtek/rtl8197d/target.mk',
]
for p in paths:
    r=requests.get('https://raw.githubusercontent.com/ggbruno/openwrt/Realtek/'+p,timeout=20)
    print('===',p,r.status_code,len(r.text))
    if p.endswith('Makefile'): print(r.text[:12000])
# list profiles dir
r=requests.get('https://api.github.com/repos/ggbruno/openwrt/contents/target/linux/realtek/rtl8197d/profiles?ref=Realtek',timeout=20)
print('=== profiles',r.status_code)
if r.ok:
    for x in r.json(): print(x['name'])
