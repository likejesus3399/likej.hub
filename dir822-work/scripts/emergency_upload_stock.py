import requests, pathlib, time, sys
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
stock=base/'firmware'/'DIR-822_REVC_FIRMWARE_v3.15B02'/'DIR822C1_FW315WWb02.bin'
data=stock.read_bytes()
print('uploading',len(data),'bytes')
t0=time.time()
try:
    with open(stock,'rb') as f:
        r=requests.post('http://192.168.0.1/', files={'userfile':('DIR822C1_FW315WWb02.bin',f,'application/octet-stream')}, timeout=(5,240))
    print('status',r.status_code,'dt',round(time.time()-t0,1),'len',len(r.content))
    print(r.text[:600])
except Exception as e:
    print('EXC',type(e).__name__,str(e),'dt',round(time.time()-t0,1))
