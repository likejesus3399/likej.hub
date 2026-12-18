import requests, pathlib, time
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
for label,rel,fname in [
 ('dec_b02','firmware/dec_b02.bin','DIR822C1_FW315WWb02.bin'),
 ('custom_plain','firmware/DIR822C1_FW315WWb02_custom_plain.bin','DIR822C1_FW315WWb02.bin'),
]:
    p=base/rel
    print('==== try',label,p.stat().st_size,flush=True)
    t0=time.time()
    try:
        with open(p,'rb') as f:
            r=requests.post('http://192.168.0.1/', files={'userfile':(fname,f,'application/octet-stream')}, timeout=(5,30))
        print(label,'status',r.status_code,'dt',round(time.time()-t0,1),'len',len(r.content),repr(r.text[:200]),flush=True)
    except Exception as e:
        print(label,'EXC',type(e).__name__,str(e),'dt',round(time.time()-t0,1),flush=True)
    if 'Invalid image' not in locals().get('last', ''):
        pass
    # if response says upload complete? check
