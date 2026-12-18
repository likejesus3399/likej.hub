import pathlib,re
t=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\login.htm').read_text(encoding='utf-8')
print('hero has verse:', 'class="login-verse hero-verse"' in t.split('login-panel')[0])
print('panel has verse:', 'login-verse' in t.split('login-panel')[1])
print('DIR brand:', 'DIR-822 C1' in t, 'NEXUS' in t)
print('title:', re.search(r'<title>(.*?)</title>',t).group(1))
print(t[t.find('<section class="login-hero">'):t.find('<section class="login-panel">')][:1800])
