import sys, bisect, re
from elftools.elf.elffile import ELFFile
from capstone import *
p=r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\cgibin'
f=open(p,'rb'); e=ELFFile(f)
syms={}
for secname in ['.dynsym','.symtab']:
    sec=e.get_section_by_name(secname)
    if not sec: continue
    for i in range(sec.num_symbols()):
        try:
            s=sec.get_symbol(i)
            if s.name and s.entry.st_value: syms[s.entry.st_value]=s.name
        except: pass
addrs=sorted(syms)
def sym_at(a, exact=False):
    i=bisect.bisect_right(addrs,a)-1
    if i>=0:
        base=addrs[i]
        if exact and base!=a: return None
        return syms[base]+('+0x%x'%(a-base) if a!=base else '')
    return None
dyn=e.get_section_by_name('.dynsym')
gotbase=0x439b60; localno=11; gotsym=12; total=294
gotmap={}
for idx in range(gotsym,total):
    s=dyn.get_symbol(idx)
    gotmap[gotbase+4*(localno+(idx-gotsym))]=s.name
segs=[]
for sec in e.iter_sections():
    if sec['sh_addr'] and sec['sh_type'] in ('SHT_PROGBITS',):
        segs.append((sec['sh_addr'],sec['sh_addr']+sec['sh_size'],sec.data(),sec.name))
def read_vaddr(a,n):
    for s,e2,data,name in segs:
        if s<=a and a+n<=e2:
            return data[a-s:a-s+n]
    return None
def cstr(a):
    out=b''
    while True:
        b=read_vaddr(a+len(out),1)
        if not b or b==b'\x00': break
        out+=b
        if len(out)>200: break
    try: return out.decode('utf-8')
    except: return out.decode('latin1')
md=Cs(CS_ARCH_MIPS, CS_MODE_MIPS32+CS_MODE_BIG_ENDIAN)
name=sys.argv[1]
if name.startswith('0x'): start=int(name,16); size=int(sys.argv[2],16) if len(sys.argv)>2 else 0x400
else:
    cand=[a for a,n in syms.items() if n==name]
    if not cand: print('not found',name); sys.exit(1)
    start=cand[0]; size=int(sys.argv[2],16) if len(sys.argv)>2 else 0x400
code=read_vaddr(start,size)
print('===',name,hex(start),'size',hex(size))
insns=list(md.disasm(code,start))
for idx,ins in enumerate(insns):
    a=ins.address; note=''
    s=sym_at(a,exact=True)
    if s: note=' <'+s+'>'
    ops=ins.op_str
    if ins.mnemonic in ('lw','sw') and '($gp)' in ops:
        m=re.match(r'\$t9, (-?0x[0-9a-f]+)\(\$gp\)',ops)
        if m:
            off=int(m.group(1),16)
            if off>=0x8000: off-=0x10000
            addr=0x441b50+off
            if addr in gotmap: note+=' [GOT '+gotmap[addr]+']'
    if ins.mnemonic.startswith('b') or ins.mnemonic in ('j','jal'):
        try:
            t=int(ops,16); st=sym_at(t)
            if st: note+=' -> '+st
            elif t in gotmap: note+=' -> '+gotmap[t]
        except: pass
    # detect lui/addiu pairs for string addresses
    if ins.mnemonic=='lui':
        m=re.match(r'(\$\w+), (0x[0-9a-f]+)',ops)
        if m and idx+1<len(insns):
            reg,hi=m.group(1),int(m.group(2),16)<<16
            nxt=insns[idx+1]
            m2=re.match(r'(\$\w+), (-?0x[0-9a-f]+)\(\$'+re.escape(reg)+r'\)',nxt.op_str)
            if nxt.mnemonic=='addiu' and m2 and m2.group(1)!=reg:
                lo=int(m2.group(2),16)
                if lo>=0x8000: lo-=0x10000
                addr=(hi+lo)&0xffffffff
                cs=cstr(addr)
                if cs and len(cs)>=2 and all(32<=ord(c)<=126 or c in '\r\n\t' for c in cs):
                    note+=' STR@%x=%r'%(addr,cs[:120])
    print('%08x: %-8s %-30s%s' % (a, ins.mnemonic, ops, note))
