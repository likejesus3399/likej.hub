import hashlib,hmac,time,requests,re
BASE='http://192.168.0.1'
NS='http://purenetworks.com/HNAP1/'
class RouterClient:
    def __init__(self, pw='59203399'):
        self.s=requests.Session(); self.pw=pw; self.uid=None; self.priv=None
    def call(self, action, inner='', key='withoutloginkey', cookie=None):
        sa='"%s%s"' % (NS, action); ts=str(int(time.time()))
        auth=hmac.new(key.encode(), (ts+sa).encode(), hashlib.md5).hexdigest().upper()+' '+ts
        body='<?xml version="1.0" encoding="utf-8"?><soap:Envelope xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body><%s xmlns="%s">%s</%s></soap:Body></soap:Envelope>' % (action, NS, inner, action)
        h={'SOAPAction':sa,'HNAP_AUTH':auth,'Content-Type':'text/xml; charset=utf-8'}
        if cookie: h['Cookie']='uid='+cookie
        return self.s.post(BASE+'/HNAP1/', data=body.encode(), headers=h, timeout=15)
    def tag(self, xml, name):
        m=re.search(r'<%s>(.*?)</%s>'%(name,name), xml, re.S)
        return m.group(1).strip() if m else None
    def login(self):
        r1=self.call('Login','<Action>request</Action><Username>Admin</Username><LoginPassword></LoginPassword><Captcha></Captcha>')
        ch=self.tag(r1.text,'Challenge'); ck=self.tag(r1.text,'Cookie'); pk=self.tag(r1.text,'PublicKey')
        priv=hmac.new((pk+self.pw).encode(), ch.encode(), hashlib.md5).hexdigest().upper()
        lp=hmac.new(priv.encode(), ch.encode(), hashlib.md5).hexdigest().upper()
        r2=self.call('Login','<Action>login</Action><Username>Admin</Username><LoginPassword>'+lp+'</LoginPassword><Captcha></Captcha>',priv,ck)
        self.uid=ck; self.priv=priv
        return self.tag(r2.text,'LoginResult'), ck, priv
    def legacy_headers(self):
        ts=str(int(time.time())%2000000000)
        sig=hmac.new(self.priv.encode(), (ts+self.uid).encode(), hashlib.md5).hexdigest().upper()+' '+ts
        return {'HNAP_AUTH':sig, 'Cookie':'uid='+self.uid}
    def getcfg(self, services):
        return self.s.post(BASE+'/getcfg.php', data={'SERVICES':services}, headers=self.legacy_headers(), timeout=15)
    def get(self, path, **kw):
        return self.s.get(BASE+path, headers=self.legacy_headers(), timeout=20, **kw)
    def post(self, path, data=None, **kw):
        return self.s.post(BASE+path, data=data, headers=self.legacy_headers(), timeout=30, **kw)
