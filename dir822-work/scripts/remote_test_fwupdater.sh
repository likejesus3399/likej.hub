echo START
rm -f /var/tmp/r.bin /var/tmp/outdev /var/tmp/test.seama
wget -O /var/tmp/test.seama "http://192.168.0.250:8000/F/test_outdev.seama"
ls -l /var/tmp/test.seama
/usr/sbin/fwupdater -i /var/tmp/test.seama -t FIRMWARE
echo RC=$?
ls -l /var/tmp/outdev
/usr/sbin/openssl md5 /var/tmp/outdev
echo END
