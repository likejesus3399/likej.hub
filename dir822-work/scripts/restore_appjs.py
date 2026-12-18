import requests, pathlib
r=requests.get('http://192.168.0.1/docs/nexus/app.js',timeout=20)
print('fetched',r.status_code,len(r.content))
t=r.content.decode('utf-8')
t=t.replace("'login.html'","'login.htm'")
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
p.write_text(t,encoding='utf-8',newline='\n')
print('wrote',len(t.encode('utf-8')))
