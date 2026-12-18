echo START
cat /proc/mtd
ls -l /usr/sbin/flash
ls /usr/sbin
ls /usr/bin
head -c 64 /dev/mtdblock/0 | /usr/sbin/openssl enc -base64 -A
echo
head -c 64 /dev/mtdblock/1 | /usr/sbin/openssl enc -base64 -A
echo
echo END
