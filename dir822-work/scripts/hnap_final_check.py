import requests,sys,re
sys.path.insert(0, r'G:\\impl\\likej.hub\\dir822-work\\scripts')
from hnap_common import *
s=requests.Session()
st,res,priv,ck,_,_=login(s,'59203399')
print('login',st,res)
st,t=call(s,'GetDeviceSettings','',priv,ck)
for line in t.splitlines():
    if any(k in line.lower() for k in ['wizard','password','config','account','lan','wan','ssid']):
        print(line.strip()[:300])
for act,inner in [('GetRouterLanSettings',''),('GetWanSettings','')]:
    st,t=call(s,act,inner,priv,ck)
    print('===',act)
    print(re.sub(r'\\s+',' ',t)[:1500])
