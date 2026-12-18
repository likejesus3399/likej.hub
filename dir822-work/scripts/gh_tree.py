import requests
# forum thread json
u='https://forum.openwrt.org/t/working-realtek-soc-rtl8196e-97d-97f-in-last-master/70975.json'
try:
    r=requests.get(u,timeout=20)
    print('thread',r.status_code)
    d=r.json()
    posts=d.get('post_stream',{}).get('posts',[])
    for p in posts:
        t=p.get('cooked','')
        if 'DIR-822' in t or 'DIR822' in t or '822 C1' in t:
            print('--- post',p.get('post_number'), p.get('username'))
            print(t[:2500])
except Exception as e: print(e)
# get list drivers directories recursively via git tree API
r=requests.get('https://api.github.com/repos/ggbruno/openwrt/git/trees/8a0ccb93f3431bcf8f5c5d03d4acc2c8e442de67?recursive=1',timeout=30)
print('tree',r.status_code)
if r.ok:
    for x in r.json().get('tree',[]):
        p=x['path']
        if ('realtek' in p.lower() or '8192' in p.lower() or '8812' in p.lower() or 'DIR822' in p) and x['type']=='blob':
            print(p)
