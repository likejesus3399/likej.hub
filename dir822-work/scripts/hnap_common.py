import hashlib,hmac,time,requests,re
from cryptography.hazmat.primitives.ciphers import Cipher, algorithms, modes
NS='http://purenetworks.com/HNAP1/'
URL='http://192.168.0.1/HNAP1/'

def call(s, action, inner='', key='withoutloginkey', cookie=None):
    sa='"%s%s"' % (NS, action)
    ts=str(int(time.time()))
    auth=hmac.new(key.encode(), (ts+sa).encode(), hashlib.md5).hexdigest().upper()+' '+ts
    body='<?xml version="1.0" encoding="utf-8"?><soap:Envelope xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body><%s xmlns="%s">%s</%s></soap:Body></soap:Envelope>' % (action, NS, inner, action)
    h={'SOAPAction':sa, 'HNAP_AUTH':auth, 'Content-Type':'text/xml; charset=utf-8'}
    if cookie: h['Cookie']='uid='+cookie
    r=s.post(URL, data=body.encode(), headers=h, timeout=15)
    return r.status_code, r.text

def tag(xml, name):
    m=re.search(r'<%s>(.*?)</%s>'%(name,name), xml, re.S)
    return m.group(1).strip() if m else None

def login(s, pw=''):
    st,r1=call(s,'Login','<Action>request</Action><Username>Admin</Username><LoginPassword></LoginPassword><Captcha></Captcha>')
    ch=tag(r1,'Challenge'); ck=tag(r1,'Cookie'); pk=tag(r1,'PublicKey')
    priv=hmac.new((pk+pw).encode(), ch.encode(), hashlib.md5).hexdigest().upper()
    lp=hmac.new(priv.encode(), ch.encode(), hashlib.md5).hexdigest().upper()
    st,r2=call(s,'Login','<Action>login</Action><Username>Admin</Username><LoginPassword>'+lp+'</LoginPassword><Captcha></Captcha>',priv,ck)
    return st, tag(r2,'LoginResult'), priv, ck, r1, r2

def aes_encrypt128(priv, text):
    key=bytes.fromhex(priv[:32])
    raw=text.encode('latin1')
    if len(raw)>64: raise ValueError('too long')
    data=raw+b'\x00'*(64-len(raw))
    c=Cipher(algorithms.AES(key), modes.ECB()).encryptor()
    out=c.update(data)+c.finalize()
    return out.hex()
