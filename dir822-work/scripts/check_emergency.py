import requests, pathlib, hashlib
r=requests.get('http://192.168.0.1/', timeout=5)
print('GET',r.status_code,len(r.content),r.text[:1200])
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\firmware')
stock=b/'DIR-822_REVC_FIRMWARE_v3.15B02'/'DIR822C1_FW315WWb02.bin'
print('stock exists',stock.exists(),stock.stat().st_size,hashlib.sha256(stock.read_bytes()).hexdigest())
stock2=b/'DIR822C1_FW315WWb02.bin'
print('stock top',stock2.exists(), stock2.read_bytes()==stock.read_bytes())
