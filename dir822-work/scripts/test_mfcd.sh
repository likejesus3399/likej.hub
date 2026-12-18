devdata set -e ALWAYS_TN=1
echo SET=$?
devdata get -e ALWAYS_TN
mfcd -p 2323 -i br0 -t 100 >/var/run/mfcdtest 2>&1 &
sleep 1
cat /proc/net/tcp6 | grep 0913
cat /var/run/mfcdtest
