import pathlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
t=(base/'login.htm').read_text(encoding='utf-8')
a=t.find('<section class="login-hero">'); b=t.find('<section class="login-panel">')
print('=== HERO HTML'); print(t[a:b])
c=t.find('<figure class="login-verse"'); d=t.find('</figure>',c)
print('=== VERSE HTML'); print(t[c:d+9])
css=(base/'styles.css').read_text(encoding='utf-8')
i=css.find('.login-hero {'); j=css.find('.login-card {',i)
print('=== CSS LOGIN HERO'); print(css[i:j])
k=css.find('.login-verse {'); l=css.find('/* Responsive */',k)
print('=== CSS VERSE'); print(css[k:l])
m=css.find('@media (max-width: 1020px)'); n=css.find('@media (max-width: 720px)',m)
seg=css[m:n]
print('=== MEDIA 1020 EXCERPT'); 
for idx,line in enumerate(seg.splitlines()):
    if any(x in line for x in ['login','hero','verse']): print(line)
