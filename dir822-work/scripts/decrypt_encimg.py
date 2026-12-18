import pathlib,hashlib
from cryptography.hazmat.primitives.ciphers import Cipher, algorithms, modes
sign=b'wrgac43s_dlink.2015_dir822c1'
pbf=b"2q02Oz+DDDKjLmMENiZN+3M8VucG4rYfKNpsEntCcsep1jdFIs3wnXySKRGNCGmfzYHzJEPD3GbX\ne/AF4zbvpjuPlmq58fHuph587JdKHrtAUlrli4/FkiKXBfDFbn2"
print('pbf len',len(pbf),pbf[0x20:0x40],pbf[0x60:0x70])
def xor(data):
    out=bytearray(); xb=1; off=0
    for db in data:
        out.append(db ^ xb ^ sign[off])
        xb+=1; off+=1
        if xb>0xfb: xb=0
        if off>=len(sign): off=0
    return bytes(out)
key=xor(pbf[0x20:0x40]); iv=xor(pbf[0x60:0x70])
print('key',key.hex(),'iv',iv.hex())
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\firmware')
for name in ['DIR-822_REVC_FIRMWARE_v3.15B02/DIR822C1_FW315WWb02.bin','DIR-822_REVC_FIRMWARE_3.15B03_HOTFIX/DIR822C1_FW315WWb03.bin']:
    d=(b/name).read_bytes()
    print('===',name,len(d),hex(len(d)),len(d)%16)
    # unpadded decrypt
    dec=Cipher(algorithms.AES(key),modes.CBC(iv)).decryptor()
    pt=dec.update(d)+dec.finalize()
    print('pt head',pt[:96].hex())
    print('pt magic',pt[:4].hex(),'meta',int.from_bytes(pt[4:8],'big'),'payload',int.from_bytes(pt[8:12],'big'),'md5',pt[12:28].hex())
    print('pt tail',pt[-64:].hex())
    if name.endswith('b02.bin'):
        pathlib.Path(r'G:\impl\likej.hub\dir822-work\firmware\dec_b02.bin').write_bytes(pt)
