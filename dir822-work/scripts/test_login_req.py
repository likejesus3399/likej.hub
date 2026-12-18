import requests
body='<?xml version="1.0" encoding="utf-8"?><soap:Envelope xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance" xmlns:xsd="http://www.w3.org/2001/XMLSchema" xmlns:soap="http://schemas.xmlsoap.org/soap/envelope/"><soap:Body><Login xmlns="http://purenetworks.com/HNAP1/"><Action>request</Action><Username>Admin</Username><LoginPassword></LoginPassword><Captcha></Captcha></Login></soap:Body></soap:Envelope>'
import sys,time,hmac,hashlib
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
ts=str(int(time.time())%2000000000)
sa='"http://purenetworks.com/HNAP1/Login"'
auth=hmac.new(b'withoutloginkey',(ts+sa).encode(),hashlib.md5).hexdigest().upper()+' '+ts
r=requests.post('http://192.168.0.1/HNAP1/',data=body.encode(),headers={'Content-Type':'text/xml; charset=utf-8','SOAPAction':sa,'HNAP_AUTH':auth},timeout=10)
print(r.status_code, r.text[:1000])
c=RouterClient('59203399'); c.login(); print('routerclient ok')
