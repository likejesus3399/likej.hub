import pathlib, struct
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs')
mfcd=root/'usr/sbin/mfcd'
d=bytearray(mfcd.read_bytes())
assert d[0xd20:0xd20+12].hex() == '27bd8010afbf7fecafb17fe8', d[0xd20:0xd20+12].hex()
patch=bytes.fromhex('2402000103e0000800000000')
d[0xd20:0xd20+12]=patch
mfcd.write_bytes(d)
print('patched mfcd')

(root/'etc/init0.d/S80mfcd.sh').write_bytes(b'''#!/bin/sh
echo [$0]: $1 ... > /dev/console
if [ "$1" = "start" ]; then
	image_sign=`cat /etc/config/image_sign`
	mfcd -l /usr/sbin/login -u Alphanetworks:$image_sign -i br0 &
else
	killall mfcd
fi
''')
(root/'etc/init0.d/S80telnetd.sh').write_bytes(b'''#!/bin/sh
echo [$0]: $1 ... handled by S80mfcd > /dev/console
exit 0
''')
(root/'etc/events/checktelnetd.sh').write_bytes(b'''#!/bin/sh
# patched: keep persistent password-protected root telnet
exit 0
''')
print('patched scripts')