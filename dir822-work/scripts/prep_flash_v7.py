import pathlib,hashlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
s=(b/'extracted'/'custom_fixed.seama').read_bytes()
pad=s+b'\xff'*(0x780000-len(s))
print('expected_mtd1_md5',hashlib.md5(pad).hexdigest())
print('seama_md5',hashlib.md5(s).hexdigest())
print('flash_body exists', (b/'extracted'/'flash_body_v2.sh').exists())
up="""echo UPLOAD_START
rm -f /var/firmware.seama
wget -q -O /var/firmware.seama http://192.168.0.250:8000/F/custom_fixed.seama
wget -q -O /var/run/doflash.sh http://192.168.0.250:8000/F/flash_body_v2.sh
ls -l /var/firmware.seama /var/run/doflash.sh
/usr/sbin/openssl md5 /var/firmware.seama
echo UPLOAD_END
"""
(b/'extracted'/'up_v7.sh').write_text(up,encoding='utf-8',newline='\n')
