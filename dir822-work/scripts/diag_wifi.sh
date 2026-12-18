echo '--- ifconfig'
ifconfig -a
echo '--- ps'
ps
echo '--- logs'
ls -la /var/log /var/run 2>&1
echo '--- uptime'
cat /proc/uptime
