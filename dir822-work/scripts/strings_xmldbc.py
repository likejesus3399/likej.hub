import pathlib,re
p=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\usr\\sbin\\xmldb')
b=p.read_bytes()
strs=re.findall(rb'[ -~]{4,}', b)
out=[]
for x in strs:
    t=x.decode('ascii','ignore')
    if any(k in t.lower() for k in ['usage','option','xmldb','xml','-s','-g','-d','-r','-w','-n','-t','-l','-p','-f']):
        out.append(t)
print('\n'.join(out[:300]))
