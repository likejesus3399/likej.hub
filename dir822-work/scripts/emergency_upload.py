import pathlib, requests, time, sys, hashlib
f=pathlib.Path(sys.argv[1])
d=f.read_bytes()
print('file',f.name,len(d),hashlib.sha256(d).hexdigest(),flush=True)
t0=time.time()
try:
    with requests.Session() as s:
        r=s.post('http://192.168.0.1/', files={'userfile':('DIR822C1_FW315WWb02_custom.bin', d, 'application/octet-stream')}, timeout=(5,180), headers={'Connection':'close'})
        print('RESP',r.status_code,'dt=%.1f'%(time.time()-t0),'len',len(r.content),repr(r.content[:500]),flush=True)
except Exception as e:
    print('EXC dt=%.1f'%(time.time()-t0),repr(e),flush=True)
