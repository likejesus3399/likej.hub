import sys,re
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient(); res,uid,priv=c.login(); print('LOGIN',res)
for act in ['GetClientInfo']:
    r=c.call(act, key=priv, cookie=uid)
    print(act, r.status_code, len(r.text))
    print(r.text[:6000])
