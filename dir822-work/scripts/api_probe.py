import requests, re, json
base='http://192.168.0.1'
s=requests.Session()
for path in ['/session.cgi','/authentication.cgi','/getcfg.php','/hedwig.cgi','/pigwidgeon.cgi','/version.php','/captcha.cgi']:
    try:
        r=s.get(base+path,timeout=5)
        print('GET',path,r.status_code,len(r.content),r.text[:160].replace('\n',' '))
    except Exception as e: print('ERR',path,e)
r=s.post(base+'/session.cgi',data={'REPORT_METHOD':'xml','ACTION':'login_plaintext','USER':'admin','PASSWD':'59203399','CAPTCHA':''},timeout=8)
print('LOGIN',r.status_code,repr(r.text[:1000]),'cookies',s.cookies.get_dict())
r=s.post(base+'/getcfg.php',data={'SERVICES':'RUNTIME.DEVICE,DEVICE.ACCOUNT,WIFI.PHYINF,RUNTIME.CLIENTS,INET.WAN-1,DHCPS4.LAN-1,PFWD.NAT-1,FIREWALL,QOS,RUNTIME.INF.WAN-1'},timeout=10)
print('GETCFG',r.status_code,len(r.text),r.text[:5000])
