import requests
r=requests.get('https://api.github.com/repos/openwrt/openwrt/git/trees/main?recursive=1',timeout=60)
print('status',r.status_code,'truncated',r.json().get('truncated'))
for x in r.json().get('tree',[]):
    p=x['path']
    if '822' in p and ('dlink' in p.lower() or 'dir' in p.lower()): print(p)
