import sys, re, bisect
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
def sym_at(a):
    i=bisect.bisect_right(addrs,a)-1
    if i>=0:
        base=addrs[i]
        return syms[base]+('+0x%x'%(a-base) if a!=base else '')
    return ''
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
        if s<=a and a+n<=e2: return data[a-s:a-s+n]
    return None
def cstr(a):
    out=b''
    while True:
        b=read_vaddr(a+len(out),1)
        if not b or b==b'\x00': break
        out+=b
        if len(out)>160: break
    try: return out.decode('utf-8')
    except: return out.decode('latin1')
md=Cs(CS_ARCH_MIPS, CS_MODE_MIPS32+CS_MODE_BIG_ENDIAN)
start=int(sys.argv[1],16); end=int(sys.argv[2],16)
segs_data=[]
for s,e2,data,name in segs:
    if s<end and e2>start:
        a=max(start,s); b=min(end,e2)
        segs_data.append((a,data[a-s:b-s]))
insns=[]
for a,b in segs_data:
    insns += list(md.disasm(b,a))
# resolve lui/addiu pairs: map (reg, addiu_addr) -> addr
pair={}
for i,ins in enumerate(insns):
    m=re.match(r'(\$\w+), (0x[0-9a-f]+)',ins.op_str)
    if ins.mnemonic=='lui' and m:
        reg=m.group(1); hi=int(m.group(2),16)<<16
        for j in range(i+1,min(len(insns),i+25)):
            nxt=insns[j]
            parts=[x.strip() for x in nxt.op_str.split(',')]
            if nxt.mnemonic=='addiu' and len(parts)==3 and parts[0]==reg and parts[1]==reg:
                try: lo=int(parts[2],16)
                except: lo=None
                if lo is not None:
                    if lo>=0x8000: lo-=0x10000
                    pair[(reg,nxt.address)]=(hi+lo)&0xffffffff
                    break
            # if reg overwritten, stop
            if re.match(r'\$?'+re.escape(reg)+r'\b', nxt.op_str) and nxt.mnemonic in ('lui','addiu','ori','li','move','lw'):
                # writes? skip rough
                pass
for ins in insns:
    a=ins.address; ops=ins.op_str; note=''
    st=sym_at(a)
    if st and st.split('+')[0] in syms.values() and a in syms: note=' <'+st+'>'
    if ins.mnemonic in ('lw','sw') and '($gp)' in ops:
        m=re.match(r'\$t9, (-?0x[0-9a-f]+)\(\$gp\)',ops)
        if m:
            off=int(m.group(1),16)
            if off>=0x8000: off-=0x10000
            addr=0x441b50+off
            if addr in gotmap: note+=' [GOT '+gotmap[addr]+']'
    if ins.mnemonic in ('addiu','ori'):
        m=re.match(r'(\$\w+),',ops)
        if m and (m.group(1),a) in pair:
            addr=pair[(m.group(1),a)]
            cs=cstr(addr)
            if cs and len(cs)>=2 and all(32<=ord(c)<=126 or c in '\r\n\t' for c in cs):
                note+=' STR@%x=%r'%(addr,cs)
    if ins.mnemonic.startswith('b') or ins.mnemonic in ('j','jal'):
        try:
            t=int(ops,16); st2=sym_at(t)
            if st2: note+=' -> '+st2
        except: pass
    print('%08x: %-8s %-30s%s' % (a, ins.mnemonic, ops, note))
