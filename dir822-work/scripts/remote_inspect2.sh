echo START
cat /sys/class/mtd/mtd0/name
cat /sys/class/mtd/mtd1/name
cat /sys/class/mtd/mtd0/offset 2>&1
cat /sys/class/mtd/mtd1/offset 2>&1
cat /proc/cmdline
ls -l /dev/mtd*
ls /sbin/mtd* /usr/sbin/mtd* /bin/dd /usr/bin/dd /bin/hexdump /usr/bin/hexdump /sbin/flash* /usr/sbin/flash* /sbin/erase* /usr/sbin/erase* 2>&1
dd if=/dev/mtdblock/0 bs=4 count=1 2>/dev/null | hexdump -C
dd if=/dev/mtdblock/1 bs=64 count=1 2>/dev/null | hexdump -C
echo END
