import sys,urllib.request
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from telnet_run import Telnet
t=Telnet(); t.login()
for n in ['s1.sh','s2.sh','s3.sh','s4.sh','s5.sh','s6.sh']:
    url='http://192.168.0.250:8765/nexus-dev/probes/'+n
    print(t.run('/usr/bin/wget -q -O /var/htdocs/web/nexus-dev/probes/'+n+' '+url, timeout=10).strip()[-200:])
for n in ['s1.sh','s2.sh','s3.sh','s4.sh','s5.sh','s6.sh']:
    print('===',n)
    print(t.run('cd /var/htdocs/web/nexus-dev/probes && /bin/sh '+n+'; echo RC=$?', timeout=10))
t.close()
