import pathlib,hashlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
orig=pathlib.Path(r'G:\impl\likej.hub\dir822-work\firmware\dec_b02.bin').read_bytes()
custom=(base/'extracted/custom_fixed.seama').read_bytes()
plain=orig[:0x34]+custom+orig[0x68d094:]
out=base/'firmware'/'DIR822C1_FW315WWb02_custom_plain.bin'
out.write_bytes(plain)
print(out,len(plain),hashlib.sha256(plain).hexdigest())
