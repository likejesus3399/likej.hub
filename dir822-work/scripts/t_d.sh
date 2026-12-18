for i in 0 1 2 3 4 5 6 7 8; do echo -n "mtd$i "; cat /sys/class/mtd/mtd$i/name 2>/dev/null; done
