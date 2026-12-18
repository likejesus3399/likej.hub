import sys, time, json
sys.path.insert(0, r'G:\impl\likej.hub\dir822-work\scripts')
from cdp_lib import open_page, close_page, wait_js
chrome, ws = open_page(9340, r'C:\Users\likejesus\AppData\Local\Temp\opencode\chrometest_dbg6', 'http://192.168.0.1/nexus/login.htm', '59203399')
try:
    ws.eval("""(function(){
      window.__log=[]; window.__clears=[]; window.__fetches=[]; window.__timers=[];
      var oi=window.setInterval; var oc=window.clearInterval;
      window.setInterval=function(fn,ms){
        var id=oi(function(){ window.__log.push(ms+':'+(window.__log.length)); try{return fn();}catch(e){window.__log.push('ERR '+(e&&e.stack||e));} }, ms);
        window.__timers.push({id:id,ms:ms});
        return id;
      };
      window.clearInterval=function(id){ window.__clears.push(id); return oc(id); };
      var of=window.fetch;
      window.fetch=function(){ window.__fetches.push(String(arguments[0]).slice(0,80)); return of.apply(this, arguments); };
    })(); true""")
    ws.eval("document.querySelector('.nav-item[data-page=\"clients\"]').click(); true")
    wait_js(ws, "document.body.innerText.indexOf('暫時封鎖')>=0", 15)
    for i in range(7):
        print(i, ws.eval("JSON.stringify({timers:window.__timers,clears:window.__clears,log:window.__log,fetches:window.__fetches.length,last:window.__fetches.slice(-3)})"))
        time.sleep(1)
finally:
    close_page(chrome, ws)
