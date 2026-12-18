import pathlib, hashlib
b=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted')
d=bytearray((b/'custom_fixed.seama').read_bytes())
meta=d[0x1c:0x40]
print('meta',meta)
assert meta.startswith(b'dev=/dev/mtdblock/1\x00')
newmeta=b'dev=/var/tmp/outdev\x00'+meta[20:]
assert len(newmeta)==len(meta)
d[0x1c:0x40]=newmeta
(b/'test_outdev.seama').write_bytes(d)
print('test len',len(d),'meta',d[0x1c:0x40])
print('md5 whole',hashlib.md5(d).hexdigest())
print('md5 payload',hashlib.md5(d[0x40:]).hexdigest(),'hdr',d[12:28].hex())
print('md5 first payloadlen',hashlib.md5(d[:0x68d020]).hexdigest())
print('md5 full len',len(d))
