echo START
rm -f /var/tmp/outdev /var/tmp/test.seama /var/tmp/r.bin
wget -O /var/firmware.seama "http://192.168.0.250:8000/F/custom_fixed.seama"
ls -l /var/firmware.seama
/usr/sbin/openssl md5 /var/firmware.seama
/usr/sbin/fwupdater -i /var/firmware.seama -t FIRMWARE
echo FWRC=$?
cat /dev/mtdblock/1 | /usr/sbin/openssl md5
echo READBACK_DONE
echo END
