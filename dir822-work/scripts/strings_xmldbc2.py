import pathlib,re
b=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\usr\\sbin\\xmldb').read_bytes()
strs=[x.decode('ascii','ignore') for x in re.findall(rb'[ -~]{3,}', b)]
for i,t in enumerate(strs):
    if 'Usage: xmldbc' in t:
        print('\n'.join(strs[i-5:i+80]))
        break
print('--- delete strings ---')
for t in strs:
    if any(k in t.lower() for k in ['del','remove','erase','-e ','-a ']):
        print(t[:200])
