import sys, time, json
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from cdp_lib import open_page, close_page, wait_js
chrome, ws = open_page(9339, r'C:\Users\likejesus\AppData\Local\Temp\opencode\chrometest_dbg5', 'http://192.168.0.1/nexus/login.htm', '59203399')
try:
    ws.eval("""(function(){
      window.__timers=[]; window.__tick=0; window.__hb=0; window.__fetches=[];
      var oi=window.setInterval;
      oi(function(){ window.__hb++; }, 500);
      window.setInterval=function(fn,ms){
        window.__timers.push({ms:ms});
        return oi(function(){ window.__tick++; return fn(); }, ms);
      };
      var of=window.fetch;
      window.fetch=function(){ window.__fetches.push(String(arguments[0])); return of.apply(this, arguments); };
    })(); true""")
    ws.eval("document.querySelector('.nav-item[data-page=\"clients\"]').click(); true")
    wait_js(ws, "document.body.innerText.indexOf('暫時封鎖')>=0", 15)
    for i in range(7):
        st=ws.eval("JSON.stringify({hb:window.__hb,tick:window.__tick,hidden:document.hidden,vs:document.visibilityState,focus:document.hasFocus(),active:(document.querySelector('.nav-item.active')||{}).getAttribute?document.querySelector('.nav-item.active').getAttribute('data-page'):'none',fetches:window.__fetches.length,lastF:window.__fetches.slice(-2)})")
        print(i, st)
        time.sleep(1)
finally:
    close_page(chrome, ws)
