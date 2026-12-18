echo START
/bin/busybox head -c 64 /dev/mtdblock/0 | /usr/sbin/openssl enc -base64 -A
echo
/bin/busybox head -c 64 /dev/mtdblock/1 | /usr/sbin/openssl enc -base64 -A
echo
/bin/busybox --list | grep -E 'dd|head|od|hex|mtd|flash|cp|md5'
/bin/busybox dd --help 2>&1 | /bin/busybox head -8
ls -l /dev/root
cat /proc/mounts
echo END
