/usr/sbin/openssl enc -base64 -A -in /dev/mtdblock/4 | cut -c1-2000 > /var/run/d4.b64
cat /var/run/d4.b64
echo
