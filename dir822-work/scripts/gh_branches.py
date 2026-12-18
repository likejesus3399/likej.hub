import requests
for branch in ['lexra','master','openwrt-23.05']:
    r=requests.get('https://api.github.com/repos/ggbruno/openwrt/git/trees/'+branch+'?recursive=1',timeout=30)
    print('=== branch',branch,r.status_code)
    if r.ok:
        t=r.json().get('tree',[])
        for x in t:
            p=x['path']
            if ('target/linux/realtek' in p or 'target/linux/lexra' in p or 'DIR822' in p or 'dir822' in p) and x['type']=='blob':
                print(p)
# forum thread more posts
u='https://forum.openwrt.org/t/working-realtek-soc-rtl8196e-97d-97f-in-last-master/70975.json?print=true'
r=requests.get(u,timeout=20)
print('=== forum',r.status_code)
if r.ok:
    d=r.json(); posts=d.get('post_stream',{}).get('posts',[])
    print('posts',len(posts), 'stream', len(d.get('post_stream',{}).get('stream',[])))
    for i in [0]:
        print(list(d.keys()))
