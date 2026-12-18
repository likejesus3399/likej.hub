#!/bin/sh
cmp -l /dev/mtdblock/1 /var/firmware.seama > /var/run/diffs.txt 2>&1
wc -l /var/run/diffs.txt
sed -n '1,12p' /var/run/diffs.txt
echo ----TAIL----
sed -n '$p' /var/run/diffs.txt
