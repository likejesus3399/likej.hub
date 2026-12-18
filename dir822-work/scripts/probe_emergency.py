import pathlib, requests
flash=pathlib.Path(r'G:\impl\likej.hub\dir822-work\backup\dir822-full-flash-8MB.bin').read_bytes()
mtd1=flash[0x50000:0x7d0000]
tests={
 'mtd1_head64':mtd1[:64],
 'mtd1_head1k':mtd1[:1024],
 'zero64':b'\0'*64,
 'seama_only':bytes.fromhex('5ea3a417')+mtd1[4:64],
}
for name,data in tests.items():
    try:
        r=requests.post('http://192.168.0.1/',files={'userfile':(name+'.bin',data)},timeout=15)
        print(name,len(data),r.status_code,repr(r.content[:300]))
    except Exception as e: print(name,'ERR',repr(e))
