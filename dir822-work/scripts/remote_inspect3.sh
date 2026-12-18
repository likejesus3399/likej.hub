echo START
cat /proc/mtd
ls -l /usr/sbin/flash
/usr/sbin/flash 2>&1
/usr/sbin/flash --help 2>&1
ls /usr/sbin | head -80
ls /usr/bin | head -80
ls /bin | head -80
head -c 64 /dev/mtdblock/0 | /usr/sbin/openssl enc -base64 -A
echo
head -c 64 /dev/mtdblock/1 | /usr/sbin/openssl enc -base64 -A
echo
echo END
