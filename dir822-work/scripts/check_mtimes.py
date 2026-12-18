import pathlib,os,datetime
root=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs')
cnt={}
for p in list(root.rglob('*'))[:5000]:
    try:
        st=p.stat()
        ts=int(st.st_mtime)
        cnt[ts]=cnt.get(ts,0)+1
    except: pass
print('mtime bucket count',len(cnt))
for k,v in sorted(cnt.items(), key=lambda x:-x[1])[:10]:
    print(k, datetime.datetime.utcfromtimestamp(k), v)
print('files',sum(1 for p in root.rglob('*') if p.is_file()))
