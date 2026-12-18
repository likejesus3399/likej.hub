import requests,re,json
for n in [103,104,105,110,120,150]:
    r=requests.get(f'https://forum.openwrt.org/t/working-realtek-soc-rtl8196e-97d-97f-in-last-master/70975/{n}.json',timeout=20)
    print('===',n,r.status_code,len(r.text))
    if r.ok:
        d=r.json()
        posts=d.get('post_stream',{}).get('posts',[])
        print('nposts',len(posts),'first',posts[0].get('post_number') if posts else None)
        for p in posts[:3]:
            txt=re.sub('<[^>]+>','',p.get('cooked',''))
            print('--',p.get('post_number'),p.get('username'), txt[:1500].replace('\n',' '))
