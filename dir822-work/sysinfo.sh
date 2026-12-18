#!/bin/sh
echo "== mtd offsets"
for n in 0 1 2 3 4 5 6 7; do
  echo -n "mtd$n "
  cat /sys/class/mtd/mtd$n/offset 2>/dev/null
  echo -n " "
  cat /sys/class/mtd/mtd$n/size 2>/dev/null
done
echo "== seama"
/usr/sbin/seama --help 2>&1
echo "== flash"
/usr/sbin/flash --help 2>&1
echo "== openssl"
/usr/sbin/openssl version 2>&1
