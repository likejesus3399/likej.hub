import requests, sys
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from hnap_common import *
pw=sys.argv[1] if len(sys.argv)>1 else '59203399'
s=requests.Session()
st,res,priv,ck,r1,r2=login(s,'')
print('login empty:',st,res)
enc=aes_encrypt128(priv,pw)
print('enc:',enc[:40],'... len',len(enc))
inner='<DeviceName>DIR-822</DeviceName><AdminPassword>%s</AdminPassword><PresentationURL>http://dlinkrouter.local/</PresentationURL><CAPTCHA>false</CAPTCHA><ChangePassword>true</ChangePassword>' % enc
st,r=call(s,'SetDeviceSettings',inner,priv,ck)
print('set status',st)
print(r[:1500])
# test new login
s2=requests.Session()
st,res,priv2,ck2,_,r3=login(s2,pw)
print('login new pw:',st,res)
if res!='success':
    print(r3[:800])
s3=requests.Session()
st,res,priv3,ck3,_,r4=login(s3,'')
print('login empty after:',st,res)
