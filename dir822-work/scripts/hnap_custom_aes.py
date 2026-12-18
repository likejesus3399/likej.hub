import re, pathlib
txt=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\htdocs\\web\\js\\AES.js').read_text(errors='ignore')
m=re.search(r'AES_Sbox=new Array\(([^)]*)\)',txt)
SBOX=[int(x) for x in m.group(1).split(',')]
INV=[0]*256
for i,v in enumerate(SBOX): INV[v]=i
SHIFT=[0,5,10,15,4,9,14,3,8,13,2,7,12,1,6,11]
INVSHIFT=[0]*16
for i,v in enumerate(SHIFT): INVSHIFT[v]=i
def sub(d,sbox): return [sbox[x] for x in d]
def shift(d,tab): return [d[tab[a]] for a in range(16)]
def encrypt_block(d,key16):
    d=[d[i]^key16[i] for i in range(16)]
    return shift(sub(d,SBOX),SHIFT)
def decrypt_block(d,key16):
    d=sub(shift(d,INVSHIFT),INV)
    return [d[i]^key16[i] for i in range(16)]
def hexstr2array(b,n):
    a=[0]*n
    for c in range(n):
        a[c]=int(b[c*2:c*2+2],16) if c < len(b)//2 else 0
    return a
def aes_encrypt128_custom(priv,text):
    l=''.join(format(ord(ch),'x') for ch in text)
    key=hexstr2array(priv[:32],32)
    f=hexstr2array(l,64)
    out=[]
    for e in range(4): out+=encrypt_block(f[e*16:e*16+16],key[:16])
    return ''.join('%02x'%x for x in out)
def aes_decrypt128_custom(priv,enc):
    key=hexstr2array(priv[:32],32)
    g=hexstr2array(enc,64)
    out=[]
    for e in range(4): out+=decrypt_block(g[e*16:e*16+16],key[:16])
    hs=''.join('%02x'%x for x in out)
    res=[]
    for i in range(0,len(hs),2):
        pair=hs[i:i+2]
        if pair=='00': break
        res.append(chr(int(pair,16)))
    return ''.join(res)
