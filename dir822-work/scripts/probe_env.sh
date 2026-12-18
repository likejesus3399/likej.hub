cat /proc/filesystems
echo MEM
cat /proc/meminfo
echo LOOP
ls -l /dev/loop* 2>&1
echo MOD
ls /lib/modules 2>&1
echo APPLETS
/bin/busybox --list 2>&1 | tr '\n' ' '
echo
echo SYNC_TEST
/bin/busybox sync
echo RC=$?
