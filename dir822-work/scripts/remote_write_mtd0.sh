echo START
wget -O /var/tmp/r.bin "http://192.168.0.250:8000/F/r.bin"
ls -l /var/tmp/r.bin
/usr/sbin/openssl md5 /var/tmp/r.bin
sync
cat /var/tmp/r.bin > /dev/mtdblock/0
echo WROTE_RC=$?
sync
cat /dev/mtdblock/0 | /usr/sbin/openssl md5
echo READBACK_DONE
echo END
