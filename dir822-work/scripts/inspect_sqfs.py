import pathlib, struct, lzma
for name in ['rootfs.squashfs','rootfs_rebuilt.squashfs']:
    d=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted')/name
    d=d.read_bytes()
    print('===',name,len(d))
    print('sb',d[:96].hex())
    hdr=struct.unpack('<H',d[0x60:0x62])[0]
    print('hdr at 0x60',hex(hdr))
    data=d[0x62:0x62+(hdr&0x7fff)]
    print('data start',data[:32].hex(),'len',len(data))
    for what,fn in [('default',lambda x:lzma.decompress(x)),('alone',lambda x:lzma.decompress(x,format=lzma.FORMAT_ALONE))]:
        try: y=fn(data); print(what,'ok',len(y),y[:32])
        except Exception as e: print(what,'err',str(e)[:100])
    for lc,lp,pb,dictsize in [(3,0,2,131072),(3,0,2,65536),(3,0,2,1<<16),(3,0,2,1<<24)]:
        try:
            y=lzma.decompress(data,format=lzma.FORMAT_RAW,filters=[{'id':lzma.FILTER_LZMA1,'dict_size':dictsize,'lc':lc,'lp':lp,'pb':pb}])
            print('raw',dictsize,'ok',len(y),y[:32])
        except Exception as e: print('raw',dictsize,'err',str(e)[:80])
