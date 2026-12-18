#!/bin/sh
echo "-- first 64 bytes --"
dd if=/dev/mtdblock/1 bs=64 count=1 of=/var/tmp/head 2>/dev/null
/usr/sbin/openssl md5 /var/tmp/head
echo "-- chunk from 0x150000 --"
dd if=/dev/mtdblock/1 bs=4096 skip=336 of=/var/tmp/chunk 2>/dev/null
/usr/sbin/openssl md5 /var/tmp/chunk
echo "-- rootfs at 0x150060 --"
dd if=/var/tmp/chunk bs=96 skip=1 of=/var/tmp/rootpart 2>/dev/null
/usr/sbin/openssl md5 /var/tmp/rootpart
ls -l /var/tmp/rootpart /var/tmp/chunk /var/tmp/head
head -c 4 /var/tmp/rootpart
echo ""
rm -f /var/tmp/chunk /var/tmp/rootpart /var/tmp/head
echo DONE
