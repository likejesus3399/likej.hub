echo CMDLINE
cat /proc/cmdline
echo PART
cat /proc/partitions
echo MTDSYS
for i in 0 1 2 3 4 5 6 7 8; do
  echo -n "mtd$i "
  cat /sys/class/mtd/mtd$i/name 2>/dev/null
  echo -n " off="; cat /sys/class/mtd/mtd$i/offset 2>/dev/null
  echo -n " size="; cat /sys/class/mtd/mtd$i/size 2>/dev/null
done
echo CMDS
which sha256sum md5sum head dd hexdump od 2>&1
echo ROOT
ls -la /
