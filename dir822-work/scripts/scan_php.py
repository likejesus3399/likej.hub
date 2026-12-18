import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs')
files=list(root.rglob('*.php'))+list(root.rglob('*.cgi'))
texts=[]
for p in files:
    try: t=p.read_text(errors='replace')
    except: continue
    texts.append((str(p.relative_to(root)), t))
pats=[r'array\s*\(', r'=>', r'json_encode', r'json_decode', r'\bexec\s*\(', r'\bsystem\s*\(', r'shell_exec', r'\bpopen\s*\(', r'\$_GET', r'\$_POST', r'\$_SERVER', r'\$_COOKIE', r'\bisset\s*\(', r'file_get_contents', r'\bfopen\s*\(', r'\bdate\s*\(', r'substr\s*\(', r'strtoupper', r'preg_']
for pat in pats:
    m=[]
    for name,t in texts:
        if re.search(pat,t): m.append(name)
    print(pat, len(m), m[:10])
print('--- php header samples ---')
n=0
for name,t in texts:
    if name.endswith('.php'):
        print('##',name, repr(t[:120]))
        n+=1
        if n>=25: break
