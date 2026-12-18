import sys, time, json
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from cdp_lib import open_page, close_page, wait_js
chrome, ws = open_page(9338, r'C:\Users\likejesus\AppData\Local\Temp\opencode\chrometest_dbg4', 'http://192.168.0.1/nexus/login.htm', '59203399')
try:
    ws.eval("""(function(){
      window.__timers=[]; window.__tick=0; window.__err=''; window.__fetches=[];
      var oi=window.setInterval;
      window.setInterval=function(fn,ms){
        window.__timers.push({ms:ms,fn:String(fn).slice(0,120)});
        return oi(function(){ window.__tick++; try{ return fn(); }catch(e){ window.__err += String(e && e.stack || e) + ' | '; } }, ms);
      };
      var of=window.fetch;
      window.fetch=function(){ var u=arguments[0]; window.__fetches.push(String(u).slice(0,120)); return of.apply(this, arguments); };
    })(); true""")
    ws.eval("document.querySelector('.nav-item[data-page=\"clients\"]').click(); true")
    wait_js(ws, "document.body.innerText.indexOf('暫時封鎖')>=0", 15)
    print('after load', ws.eval("JSON.stringify({timers:window.__timers, tick:window.__tick, err:window.__err, fetches:window.__fetches.slice(-10)})"))
    time.sleep(5)
    print('after 5s', ws.eval("JSON.stringify({tick:window.__tick, err:window.__err, fetches:window.__fetches.slice(-12)})"))
finally:
    close_page(chrome, ws)
