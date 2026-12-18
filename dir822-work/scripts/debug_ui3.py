import sys, time
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from cdp_lib import open_page, close_page, wait_js
chrome, ws = open_page(9337, r'C:\Users\likejesus\AppData\Local\Temp\opencode\chrometest_dbg3', 'http://192.168.0.1/nexus/login.htm', '59203399')
try:
    ws.eval("window.__cnt=0; window.__iv=setInterval(function(){window.__cnt++;}, 200); true")
    time.sleep(2.2)
    print('count after 2.2s', ws.eval("window.__cnt"), ws.eval("JSON.stringify({hidden:document.hidden,vs:document.visibilityState,hasFocus:document.hasFocus()})"))
    ws.eval("clearInterval(window.__iv); true")
    print('raf', ws.eval("new Promise(function(res){var n=0; function f(){n++; if(n>3) res(n); else requestAnimationFrame(f);} requestAnimationFrame(f);})"))
finally:
    close_page(chrome, ws)
