import requests, sys, json
base='http://192.168.0.1'
zh='神愛世人，甚至將獨生子賜給他們，叫一切信他的不至滅亡，反得永生'
en='For God so loved the world, that he gave his only begotten Son, that whosoever believeth in him should not perish, but have everlasting life.'
for p in ['/','/info/Login.html','/info/MobileLogin.html']:
    r=requests.get(base+p,timeout=8)
    print(p,r.status_code,len(r.content),'/nexus/login.htm' in r.text)
for p in ['/nexus/login.htm','/docs/nexus/login.htm']:
    r=requests.get(base+p,timeout=8)
    print(p,r.status_code,len(r.content),'zh',zh.encode('utf-8') in r.content,'en',en.encode('utf-8') in r.content,'label',b'login-verse' in r.content)
r=requests.get(base+'/nexus/styles.css',timeout=8)
print('css',r.status_code,len(r.content),'.login-verse' in r.text,'min(360px' in r.text)
for p in ['/WiFi.html','/Admin.html','/css/style.css','/js/libajax.js','/image/','/config/deviceinfo.js']:
    r=requests.get(base+p,timeout=8)
    print('old',p,r.status_code,len(r.content))
r=requests.get(base+'/nexus/api.php?action=status',timeout=8)
print('api unauth',r.status_code,r.text.strip())
