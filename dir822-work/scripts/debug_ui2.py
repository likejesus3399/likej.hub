import sys, time, json
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from cdp_lib import open_page, close_page, wait_js
from router_api import RouterClient
cli=RouterClient(); print('login', cli.login()[0])
def block(t): return cli.get('/nexus/api.php?action=block&target='+t).text.strip()
print('add', repr(block('add:ec:9a:0c:11:fb:7c:120:192.168.0.250')))
time.sleep(1)
chrome=None; ws=None
try:
    chrome, ws = open_page(9336, r'C:\Users\likejesus\AppData\Local\Temp\opencode\chrometest_dbg2', 'http://192.168.0.1/nexus/login.htm', '59203399')
    ws.eval("document.querySelector('.nav-item[data-page=\"clients\"]').click(); true")
    wait_js(ws, "document.body.innerText.indexOf('上網封鎖中')>=0", 15)
    samples=[]
    for i in range(9):
        txt=ws.eval("(function(){var e=document.querySelector('[data-block-remaining]'); return e?e.textContent:'NONE';})()")
        samples.append(txt)
        time.sleep(0.8)
    print('samples', samples)
    errs=[str(e.get('params',{}).get('exceptionDetails',{}).get('text')) for e in ws.events if e.get('method')=='Runtime.exceptionThrown']
    print('errs', errs[:3])
finally:
    if chrome: close_page(chrome, ws)
    print('remove', repr(block('remove:ec:9a:0c:11:fb:7c')))
    time.sleep(2)
    print('list', repr(block('list')))
