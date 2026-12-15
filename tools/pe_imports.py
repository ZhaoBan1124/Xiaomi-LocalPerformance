import struct
def imports(path):
    b=path.read_bytes()
    if b[:2]!=b'MZ':return [],[],None,{}
    u16=lambda x:struct.unpack_from('<H',b,x)[0]
    u32=lambda x:struct.unpack_from('<I',b,x)[0]
    pe=u32(0x3c);opt=pe+24;is64=u16(opt)==0x20b;dd=opt+(112 if is64 else 96)
    secs=[]
    for i in range(u16(pe+6)):
        s=opt+u16(pe+20)+40*i;secs.append((u32(s+12),max(u32(s+8),u32(s+16)),u32(s+20)))
    def raw(rva):
        for start,size,offset in secs:
            if start<=rva<start+size:return offset+rva-start
        return rva
    def z(rva):
        p=raw(rva);return b[p:b.index(b'\0',p)].decode('ascii')
    names=[];rva=u32(dd+8)
    if rva:
        p=raw(rva)
        while u32(p+12):names.append(z(u32(p+12)));p+=20
    regular=names;names=[];delay=u32(dd+13*8)
    if delay:
        p=raw(delay)
        while u32(p) or u32(p+4):
            if u32(p)&1:names.append(z(u32(p+4)))
            else:raise ValueError('Non-RVA delay import in '+path.name)
            p+=32
    return sorted(set(regular),key=str.lower),sorted(set(names),key=str.lower),'x64' if is64 else 'x86',dict(entryRva=hex(u32(opt+16)),sections=u16(pe+6),machine=hex(u16(pe+4)))
