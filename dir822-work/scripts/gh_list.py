import requests
for path in ['target/linux?ref=Realtek','target/linux/realtek?ref=Realtek','target/linux/rtl819x?ref=Realtek','target/linux/lexra?ref=lexra']:
    r=requests.get('https://api.github.com/repos/ggbruno/openwrt/contents/'+path,timeout=20)
    print('===',path,r.status_code)
    try:
        a=r.json()
        if isinstance(a,list): print(' '.join(x['name'] for x in a))
        else: print(str(a)[:300])
    except Exception as e: print(r.text[:300])
