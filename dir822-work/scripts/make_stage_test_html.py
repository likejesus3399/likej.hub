import sys, pathlib, re
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from router_api import RouterClient
c=RouterClient('59203399'); res, uid, priv = c.login()
print('login', res, 'uidlen', len(uid), 'privlen', len(priv))
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
stage=base/'extracted'/'nexustest_stage'
html=(stage/'index.htm').read_text(encoding='utf-8')
inject = '<script>sessionStorage.setItem("Cookie","%s");sessionStorage.setItem("PrivateKey","%s");sessionStorage.setItem("Username","Admin");document.cookie="uid=%s; path=/";setTimeout(function(){var b=document.querySelector("[data-page=clients]");if(b)b.click();},900);</script>\n' % (uid, priv, uid)
html=html.replace('</head>', inject+'</head>', 1)
(stage/'test_traffic.htm').write_text(html, encoding='utf-8', newline='\n')
print('wrote test_traffic.htm', len(html))
