import requests
base='https://api.github.com/repos/ggbruno/openwrt/contents/target/linux/realtek/'
for sub in ['rtl8197d','image','base-files','dts','files-4.14']:
    r=requests.get(base+sub+'?ref=Realtek',timeout=20)
    print('===',sub,r.status_code)
    a=r.json()
    if isinstance(a,list):
        print(' '.join(x['name']+('/' if x['type']=='dir' else '') for x in a))
    else: print(str(a)[:200])
