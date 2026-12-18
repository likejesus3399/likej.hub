import pathlib,shlex
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted')
root=base/'rootfs'
keep={'en-us.js','zh-tw.js','zh-cn.js'}
lst=base/'rootfs.list'
lines=lst.read_text(encoding='utf-8').splitlines()
out=[]; removed=[]
for l in lines:
    toks=shlex.split(l)
    if toks and toks[0]=='file' and '/htdocs/web/js/localization/' in toks[1]:
        name=toks[1].rsplit('/',1)[-1]
        if name not in keep:
            p=root/toks[-1]
            if p.exists(): p.unlink()
            removed.append((name, toks[1]))
            continue
    out.append(l)
lst.write_text('\n'.join(out)+'\n', encoding='utf-8', newline='\n')
print('removed', removed)
print('list lines', len(out))
