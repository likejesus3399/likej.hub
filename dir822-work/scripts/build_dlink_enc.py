import pathlib,hashlib
from cryptography.hazmat.primitives.ciphers import Cipher, algorithms, modes
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
flash=(base/'backup/dir822-full-flash-8MB.bin').read_bytes()
raw_mtd1=flash[0x50000:0x6dd060]
orig=pathlib.Path(r'G:\impl\likej.hub\dir822-work\firmware\dec_b02.bin').read_bytes()
print('raw mtd1 len',len(raw_mtd1),hex(len(raw_mtd1)),'sha',hashlib.sha256(raw_mtd1).hexdigest()[:16])
print('orig dec  len',len(orig),hex(len(orig)))
print('orig[0x34:0x34+len(raw)]==raw?',orig[0x34:0x34+len(raw_mtd1)]==raw_mtd1)
print('outer head',orig[:0x34].hex())
print('footer',orig[0x68d094:].hex(),len(orig[0x68d094:]))
custom_inner=(base/'extracted/custom_fixed.seama').read_bytes()
print('custom inner len',len(custom_inner),hex(len(custom_inner)),'sha',hashlib.sha256(custom_inner).hexdigest()[:16])
assert len(custom_inner)==len(raw_mtd1)
# verify custom inner md5 and header
paylen=int.from_bytes(custom_inner[8:12],'big')
print('custom paylen',paylen,hex(paylen),'inner total',0x40+paylen)
pay=custom_inner[0x40:0x40+paylen]
print('custom payload md5 computed',hashlib.md5(pay).hexdigest(),'header',custom_inner[12:28].hex())
# outer wrapper: head + inner + footer; footer size field at 0x68d0a0 is 0x68d094 = end of inner, same.
plain=orig[:0x34]+custom_inner+orig[0x68d094:]
print('plain len',len(plain),hex(len(plain)),'mod16',len(plain)%16)
assert len(plain)==len(orig)
sign=b'wrgac43s_dlink.2015_dir822c1'
pbf=b"2q02Oz+DDDKjLmMENiZN+3M8VucG4rYfKNpsEntCcsep1jdFIs3wnXySKRGNCGmfzYHzJEPD3GbX\ne/AF4zbvpjuPlmq58fHuph587JdKHrtAUlrli4/FkiKXBfDFbn2"
def xor(data):
    out=bytearray(); xb=1; off=0
    for db in data:
        out.append(db ^ xb ^ sign[off])
        xb+=1; off+=1
        if xb>0xfb: xb=0
        if off>=len(sign): off=0
    return bytes(out)
key=xor(pbf[0x20:0x40]); iv=xor(pbf[0x60:0x70])
enc=Cipher(algorithms.AES(key),modes.CBC(iv)).encryptor()
ct=enc.update(plain)+enc.finalize()
out=base/'firmware'/'DIR822C1_FW315WWb02_custom.bin'
out.write_bytes(ct)
print('encrypted custom',len(ct),hashlib.sha256(ct).hexdigest())
# verify decrypt exact and matches original encryption prefix? check header first 48 bytes differ? inner starts at 0x34; ciphertext blocks differ from 0x30 onward maybe
dec=Cipher(algorithms.AES(key),modes.CBC(iv)).decryptor()
pt=dec.update(ct)+dec.finalize()
print('roundtrip',pt==plain)
# also verify orig encryption reproduced from orig plain
enc2=Cipher(algorithms.AES(key),modes.CBC(iv)).encryptor(); ct2=enc2.update(orig)+enc2.finalize()
orig_bin=(base/'firmware/DIR-822_REVC_FIRMWARE_v3.15B02/DIR822C1_FW315WWb02.bin').read_bytes()
print('orig re-encrypt matches official?',ct2==orig_bin)
