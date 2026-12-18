
import re, pathlib
# parse Sbox from AES.js to avoid transcription errors
txt=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web\js\AES.js').read_text(errors='ignore')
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
    d=sub(d,SBOX)
    d=shift(d,SHIFT)
    return d
def decrypt_block(d,key16):
    d=shift(d,INVSHIFT)
    d=sub(d,INV)
    d=[d[i]^key16[i] for i in range(16)]
    return d
def hexstr2array(b,n):
    a=[0]*n
    for c in range(n):
        if c < len(b)//2: a[c]=int(b[c*2:c*2+2],16)
        else: a[c]=0
    return a
def aes_encrypt128(priv,text):
    l=''.join(format(ord(ch),'x') for ch in text)
    key=hexstr2array(priv[:32],32)
    f=hexstr2array(l,64)
    out=[]
    for e in range(4):
        c=encrypt_block(f[e*16:e*16+16],key[:16])
        out+=c
    return ''.join('%02x'%x for x in out)
def aes_decrypt128(priv,enc):
    key=hexstr2array(priv[:32],32)
    g=hexstr2array(enc,64)
    out=[]
    for e in range(4):
        c=decrypt_block(g[e*16:e*16+16],key[:16])
        out+=c
    hs=''.join('%02x'%x for x in out)
    res=[]
    for i in range(0,len(hs),2):
        pair=hs[i:i+2]
        if pair=='00': break
        res.append(chr(int(pair,16)))
    return ''.join(res)
# quick self-test
p='ABCDEF0123456789ABCDEF0123456789'
for msg in ['59203399','uyekv15400','']:
    e=aes_encrypt128(p,msg); print('enc',msg, e[:32],len(e),'dec',repr(aes_decrypt128(p,e)))
# decrypt current key from prior response? We'll call hnap fresh
import requests,sys
sys.path.insert(0,r'G:\impl\likej.hub\dir822-work\scripts')
from hnap_common import *
s=requests.Session()
st,res,priv,ck,_,_=login(s,'59203399')
st,t=call(s,'GetWLanRadioSecurity','<RadioID>RADIO_2.4GHz</RadioID>',priv,ck)
key=tag(t,'Key')
print('priv',priv,'keylen',len(key),'decrypted key',repr(aes_decrypt128(priv,key)))
