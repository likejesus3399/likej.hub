import sys, time, json
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from cdp_lib import open_page, close_page, wait_js
chrome, ws = open_page(9335, r'C:\Users\likejesus\AppData\Local\Temp\opencode\chrometest_dbg', 'http://192.168.0.1/nexus/login.htm', '59203399')
try:
    print('visibility before', ws.eval("JSON.stringify({hidden:document.hidden,vs:document.visibilityState})"))
    ws.eval("document.querySelector('.nav-item[data-page=\"clients\"]').click(); true")
    wait_js(ws, "document.body.innerText.indexOf('暫時封鎖')>=0", 15)
    ws.eval("document.querySelector('[data-action=\"block-client\"]').click(); true")
    wait_js(ws, "!!document.querySelector('form[data-form=\"block-client\"]')")
    ws.eval("document.querySelector('form[data-form=\"block-client\"] button[name=\"duration\"][value=\"custom\"]').click(); true")
    time.sleep(0.8)
    print('after empty click', ws.eval("JSON.stringify({toasts:Array.from(document.querySelectorAll('.toast')).map(function(t){return t.textContent}), modal:!!document.querySelector('form[data-form=\"block-client\"]'), html:document.getElementById('toastRoot').innerHTML, bodyText:document.body.innerText.slice(0,200)})"))
    print('vis after', ws.eval("JSON.stringify({hidden:document.hidden,vs:document.visibilityState})"))
finally:
    close_page(chrome, ws)
