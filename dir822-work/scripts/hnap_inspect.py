import requests, sys
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from hnap_common import *
s=requests.Session()
st,res,priv,ck,_,_=login(s,'59203399')
print('LOGIN',st,res)
for a,inner in [('GetDeviceSettings',''),('GetWLanRadioSettings','<RadioID>RADIO_2.4GHz</RadioID>'),('GetWLanRadioSecurity','<RadioID>RADIO_2.4GHz</RadioID>'),('GetWLanRadioSettings','<RadioID>RADIO_5GHz</RadioID>'),('GetWLanRadioSecurity','<RadioID>RADIO_5GHz</RadioID>'),('GetWanSettings',''),('GetRouterLanSettings','')]:
    st,t=call(s,a,inner,priv,ck)
    print('===',a,inner,st)
    print(t[:2200])
