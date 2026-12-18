import requests
urls=[
 'https://raw.githubusercontent.com/ADCDS/openwrt-dlink-dir842-r1/main/README.md',
 'https://raw.githubusercontent.com/ADCDS/openwrt-dlink-dir842-r1/master/README.md',
 'https://api.github.com/repos/ggbruno/openwrt/contents/target/linux/realtek/files-4.14/drivers?ref=Realtek',
 'https://api.github.com/repos/ggbruno/openwrt/contents/target/linux/realtek/files-4.14/arch?ref=Realtek',
 'https://api.github.com/repos/ggbruno/openwrt/contents/package/kernel?ref=Realtek',
]
for u in urls:
    r=requests.get(u,timeout=20)
    print('===',u,r.status_code)
    if 'api.github' in u:
        if r.ok:
            a=r.json()
            if isinstance(a,list):
                for x in a: print(x['name'], x['type'])
            else: print(str(a)[:300])
        else: print(r.text[:200])
    else:
        print(r.text[:8000])
