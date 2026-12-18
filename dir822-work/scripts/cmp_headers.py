import pathlib,hashlib,struct
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
files=['backup/custom_fixed_prev.seama','extracted/custom_fixed.seama','extracted/up.bin','backup/r_prev_working.bin','extracted/r.bin','firmware/dec_b02.bin','firmware/DIR822C1_FW315WWb02_custom_plain.bin','backup/dir822-full-flash-8MB.bin']
for f in files:
    p=b/f
    d=p.read_bytes()
    print('====',f,len(d),hex(len(d)),hashlib.sha256(d).hexdigest()[:16])
    print(d[:96].hex())
    print(repr(d[:80]))
