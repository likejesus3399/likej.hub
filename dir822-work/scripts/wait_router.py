import requests,time,socket
def probe(port=80,path='/'):
    s=socket.socket(); s.settimeout(1)
    try:
        s.connect(('192.168.0.1',port)); s.close(); return True
    except Exception as e:
        return False
t0=time.time()
while time.time()-t0<180:
    if probe(80):
        try:
            r=requests.get('http://192.168.0.1/',timeout=3)
            print(round(time.time()-t0,1),'HTTP',r.status_code,len(r.content),'504?',b'System Repair' in r.content,'login?',b'login' in r.content.lower(),flush=True)
            if b'System Repair' not in r.content:
                for path in ['/info/Login.html','/']:
                    try:
                        x=requests.get('http://192.168.0.1'+path,timeout=4)
                        print(' ',path,x.status_code,len(x.content),x.text[:120].replace('\n',' '),flush=True)
                    except Exception as e: print(' ',path,'ERR',e,flush=True)
                print('telnet23',probe(23),'cve49152',probe(49152),flush=True)
                break
        except Exception as e:
            print(round(time.time()-t0,1),'HTTP ERR',type(e).__name__,flush=True)
    else:
        print(round(time.time()-t0,1),'port80 down',flush=True)
    time.sleep(5)
