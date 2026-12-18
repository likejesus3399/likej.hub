import pathlib
b=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted')
for name in ['orig_fixed.seama','custom_fixed.seama']:
    d=(b/name).read_bytes()
    print('===',name,len(d))
    print('head',d[:0x60].hex())
    # dump first 0x400 ascii
    import re
    print(re.sub(rb'[^ -~\n]',b'.',d[:0x400]).decode('latin1'))
