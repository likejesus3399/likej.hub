rm -f /var/run/tt
/usr/sbin/telnetd -l /usr/sbin/login -u Alphanetworks:wrgac43s_dlink.2015_dir822c1 -i br0 >/var/run/tt 2>&1 &
sleep 1
echo TT:
cat /var/run/tt
echo NETSTAT:
netstat -ln 2>&1
