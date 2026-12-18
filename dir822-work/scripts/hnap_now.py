import hashlib,hmac,time,requests,re
s=requests.Session(); url='http://192.168.0.1/HNAP1/'; ns='http://purenetworks.com/HNAP1/'
def call(action, inner='', key='withoutloginkey', cookie=None):
    sa='"'+ns+action+'"'; ts=str(int(time.time()))
    auth=hmac.new(key.encode(),(ts+sa).encode(),hashlib.md5).hexdigest().upper()+' '+ts
    body='<?xml version="1.0" encoding="utf-8"?><soap:Envelope xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body><'+action+' xmlns="'+ns+'">'+inner+'</'+action+'></soap:Body></soap:Envelope>'
    h={'SOAPAction':sa,'HNAP_AUTH':auth,'Content-Type':'text/xml; charset=utf-8'}
    if cookie: h['Cookie']='uid='+cookie
    r=s.post(url,data=body.encode(),headers=h,timeout=15)
    return r.status_code,r.text
def tag(x,n):
    m=re.search(r'<'+n+r'>(.*?)</'+n+r'>',x,re.S); return m.group(1).strip() if m else None
def login(pw=''):
    st,r1=call('Login','<Action>request</Action><Username>Admin</Username><LoginPassword></LoginPassword><Captcha></Captcha>')
    ch=tag(r1,'Challenge'); ck=tag(r1,'Cookie'); pk=tag(r1,'PublicKey')
    priv=hmac.new((pk+pw).encode(),ch.encode(),hashlib.md5).hexdigest().upper()
    lp=hmac.new(priv.encode(),ch.encode(),hashlib.md5).hexdigest().upper()
    st,r2=call('Login','<Action>login</Action><Username>Admin</Username><LoginPassword>'+lp+'</LoginPassword><Captcha></Captcha>',priv,ck)
    print('LOGIN',st,tag(r2,'LoginResult'))
    return priv,ck
priv,ck=login('')
for a,inner in [('GetRouterLanSettings',''),('GetWLanRadioSettings','<RadioID>RADIO_2.4GHz</RadioID>'),('GetWLanRadioSecurity','<RadioID>RADIO_2.4GHz</RadioID>'),('GetWLanRadioSettings','<RadioID>RADIO_5GHz</RadioID>'),('GetWLanRadioSecurity','<RadioID>RADIO_5GHz</RadioID>'),('GetDeviceSettings','')]:
    st,t=call(a,inner,priv,ck)
    print('===',a,inner,st)
    print(t[:2500])
