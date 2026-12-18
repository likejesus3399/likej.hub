import requests, hashlib, pathlib
r=requests.get('http://192.168.0.1/docs/versetest/login.htm',timeout=8)
zh='神愛世人，甚至將獨生子賜給他們，叫一切信他的不至滅亡，反得永生'.encode('utf-8')
en=b'For God so loved the world, that he gave his only begotten Son, that whosoever believeth in him should not perish, but have everlasting life.'
print('LIVE',r.status_code,len(r.content),'zh',zh in r.content,'en',en in r.content)
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted')
for n in ['custom_fixed.seama','r.bin','up.bin']:
    d=(b/n).read_bytes()
    print(n,len(d),'md5',hashlib.md5(d).hexdigest())
seama=(b/'custom_fixed.seama').read_bytes()
pad=seama+b'\xff'*(0x780000-len(seama))
print('mtd1_expected_md5',hashlib.md5(pad).hexdigest())
