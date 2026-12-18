/usr/sbin/telnetd -l /usr/sbin/login -u Alphanetworks:wrgac43s_dlink.2015_dir822c1 -i br0 >/var/run/tt 2>&1 < /dev/null &
sleep 1
echo TT
cat /var/run/tt
echo TCP
cat /proc/net/tcp | cut -c1-100
