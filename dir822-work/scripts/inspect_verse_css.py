import pathlib
t=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\styles.css').read_text(encoding='utf-8')
for term in ['.login-shell','.login-panel','.login-card','.login-note','.login-verse']:
    i=t.find(term)
    print('=====',term)
    print(t[i:i+700])
