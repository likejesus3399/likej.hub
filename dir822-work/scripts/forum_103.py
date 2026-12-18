import requests,re
r=requests.get('https://forum.openwrt.org/t/working-realtek-soc-rtl8196e-97d-97f-in-last-master/70975/103.json',timeout=20)
d=r.json()
for p in d['post_stream']['posts']:
    if p['post_number'] in (103,104,105,106,107,108):
        txt=re.sub('<[^>]+>','',p.get('cooked',''))
        txt=txt.replace('&lt;','<').replace('&gt;','>').replace('&amp;','&')
        print('===',p['post_number'],p['username'])
        print(txt[:6000])
