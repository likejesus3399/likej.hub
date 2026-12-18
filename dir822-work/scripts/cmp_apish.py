import requests, pathlib, hashlib
loc=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\api.sh').read_bytes()
r=requests.get('http://192.168.0.1/docs/nexus/api.sh',timeout=10)
print('local',len(loc),hashlib.md5(loc).hexdigest(),'remote',r.status_code,len(r.content),hashlib.md5(r.content).hexdigest())
print('equal',loc==r.content)
txt=r.content.decode('utf-8')
for i,line in enumerate(txt.splitlines(),1):
    dq=line.count('"'); sq=line.count("'"); bt=line.count('`')
    if dq%2 or sq%2 or bt%2:
        print('ODD',i,'dq',dq,'sq',sq,'bt',bt,repr(line))
