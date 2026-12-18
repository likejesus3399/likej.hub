import hashlib,hmac,time,requests,re
base='http://192.168.0.1'; pw='59203399'
s=requests.Session(); url=base+'/HNAP1/'; ns='http://purenetworks.com/HNAP1/'
def call(action,inner='',key='withoutloginkey',cookie=None):
    sa='"'+ns+action+'"'; ts=str(int(time.time()))
    auth=hmac.new(key.encode(),(ts+sa).encode(),hashlib.md5).hexdigest().upper()+' '+ts
    body='<?xml version="1.0" encoding="utf-8"?><soap:Envelope xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body><'+action+' xmlns="'+ns+'">'+inner+'</'+action+'></soap:Body></soap:Envelope>'
    h={'SOAPAction':sa,'HNAP_AUTH':auth,'Content-Type':'text/xml; charset=utf-8'}
    if cookie: h['Cookie']='uid='+cookie
    r=s.post(url,data=body.encode(),headers=h,timeout=10)
    return r
def tag(x,n):
    m=re.search(r'<'+n+r'>(.*?)</'+n+r'>',x,re.S); return m.group(1).strip() if m else None
r1=call('Login','<Action>request</Action><Username>Admin</Username><LoginPassword></LoginPassword><Captcha></Captcha>')
print('r1 headers',r1.headers)
ch=tag(r1.text,'Challenge'); ck=tag(r1.text,'Cookie'); pk=tag(r1.text,'PublicKey')
priv=hmac.new((pk+pw).encode(),ch.encode(),hashlib.md5).hexdigest().upper()
lp=hmac.new(priv.encode(),ch.encode(),hashlib.md5).hexdigest().upper()
r2=call('Login','<Action>login</Action><Username>Admin</Username><LoginPassword>'+lp+'</LoginPassword><Captcha></Captcha>',priv,ck)
print('r2 headers',r2.headers)
print('cookies',s.cookies.get_dict())
print('r2',r2.text[:500])
for path in ['getcfg.php','version.php','docs/test_probe.php','dlsyslog.cgi']:
    rr=s.post(base+'/'+path,data={'SERVICES':'RUNTIME.DEVICE'},timeout=10) if path=='getcfg.php' else s.get(base+'/'+path,timeout=10)
    print(path,rr.status_code,len(rr.text),rr.text[:300].replace('\n',' '))
# try manual cookie header with ck
for hname in ['Cookie']:
    rr=requests.post(base+'/getcfg.php',data={'SERVICES':'RUNTIME.DEVICE'},headers={'Cookie':'uid='+ck},timeout=10)
    print('manual',rr.status_code,rr.text[:300].replace('\n',' '))
