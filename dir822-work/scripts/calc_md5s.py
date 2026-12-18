import pathlib, hashlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
f=(b/'extracted/custom_fixed.seama').read_bytes()
def md(x): return hashlib.md5(x).hexdigest()
print('len', len(f), 'hex', hex(len(f)))
print('file', md(f))
print('padff 0x780000', md(f + b'\xff'*(0x780000-len(f))))
print('pad00 0x780000', md(f + b'\x00'*(0x780000-len(f))))
print('up.bin', md((b/'extracted/up.bin').read_bytes()))
print('r.bin', md((b/'extracted/r.bin').read_bytes()))
# check if actual 76798a could be v8 file with trailing or partial? compare tail bytes of local file
print('tail', f[-32:].hex())
# read old v8 backup? custom_fixed_v8.seama
p8=b/'backup/custom_fixed_v8.seama'
if p8.exists():
    g=p8.read_bytes(); print('v8 padff', md(g+b'\xff'*(0x780000-len(g))))
