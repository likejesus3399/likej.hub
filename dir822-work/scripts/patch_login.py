import pathlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
p=base/'login.html'
t=p.read_text(encoding='utf-8')
old="""          privateKey = hmacUpper(publicKey + password, challenge);
          var loginPassword = hmacUpper(privateKey, challenge);"""
new="""          privateKey = hmacUpper(publicKey + password, challenge);
          document.cookie = 'uid=' + encodeURIComponent(cookie) + '; path=/; max-age=86400; SameSite=Lax';
          var loginPassword = hmacUpper(privateKey, challenge);"""
if old not in t:
    raise SystemExit('target not found')
t=t.replace(old,new,1)
p.write_text(t,encoding='utf-8',newline='\n')
(base/'login.htm').write_text(t,encoding='utf-8',newline='\n')
print('patched', len(t.encode('utf-8')))
