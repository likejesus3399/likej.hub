import requests,sys,time,re
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from hnap_common import *
# import custom AES funcs from test_custom_aes? copy minimal from hnap_common_custom
from hnap_custom_aes import aes_encrypt128_custom, aes_decrypt128_custom
s=requests.Session()
st,res,priv,ck,_,_=login(s,'59203399')
print('login',st,res,'priv',priv)
def show(label, st, txt):
    print(label, st, re.sub(r'\s+',' ',txt)[:600])
# get WPS state
st,t=call(s,'GetWiFiVerifyAlpha','',priv,ck)
show('GetWiFiVerifyAlpha',st,t)
# disable wps
st,t=call(s,'SetWiFiVerifyAlpha','<WPS><enable>false</enable></WPS>',priv,ck)
show('SetWiFiVerifyAlpha',st,t)
keyenc=aes_encrypt128_custom(priv,'uyekv15400')
emptyenc=aes_encrypt128_custom(priv,'')
for rid in ['RADIO_2.4GHz','RADIO_5GHz']:
    inner=('<Enabled>true</Enabled><Type>WPA2-PSK</Type><Encryption>AES</Encryption>'
           '<KeyRenewal>3600</KeyRenewal><Key>%s</Key>'
           '<RadiusIP1></RadiusIP1><RadiusPort1>0</RadiusPort1><RadiusSecret1>%s</RadiusSecret1>'
           '<RadiusIP2></RadiusIP2><RadiusPort2>0</RadiusPort2><RadiusSecret2>%s</RadiusSecret2>'
           '<RadioID>%s</RadioID>') % (keyenc,emptyenc,emptyenc,rid)
    st,t=call(s,'SetWLanRadioSecurity',inner,priv,ck)
    show('SetWLanRadioSecurity '+rid,st,t)
print('waiting 12s for WLAN restart...')
time.sleep(12)
# verify via HNAP new session (old session may remain)
s2=requests.Session()
st,res,priv2,ck2,_,_=login(s2,'59203399')
print('relogin',st,res)
for rid in ['RADIO_2.4GHz','RADIO_5GHz']:
    st,t=call(s2,'GetWLanRadioSecurity','<RadioID>%s</RadioID>'%rid,priv2,ck2)
    print('===',rid,st)
    for k in ['Enabled','Type','Encryption','KeyRenewal']:
        print(' ',k,tag(t,k))
    k=tag(t,'Key')
    print('  key decrypt',repr(aes_decrypt128_custom(priv2,k)) if k else None)
st,t=call(s2,'GetWiFiVerifyAlpha','',priv2,ck2)
show('GetWiFiVerifyAlpha after',st,t)
