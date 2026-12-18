echo TT
cat /var/run/tt 2>&1
echo TCP
cat /proc/net/tcp
echo DEV
devdata get -e mfcmode
devdata get -e ALWAYS_TN
echo HEX
/usr/sbin/openssl enc -base64 -A -in /dev/mtdblock/4 > /var/run/d4.b64
cat /var/run/d4.b64 | cut -c1-200
