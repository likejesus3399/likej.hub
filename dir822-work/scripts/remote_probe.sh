echo MTD
cat /proc/mtd
echo PART
cat /proc/partitions
echo DEV
ls /dev/mtd* /dev/mtdblock* 2>/dev/null
echo CMD
ls /sbin /usr/sbin | grep -E 'mtd|flash|seama|upgrade|reboot'
echo END
