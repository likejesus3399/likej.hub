import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
old="""    try {
      await hnapSet('SetDeviceSettings', inner);
      addEvent('管理員密碼已變更，請重新登入', 'warn');"""
new="""    try {
      if (state.admin) {
        var ad = state.admin;
        var innerAdm = '<HTTPS>' + (ad.https ? 'true' : 'false') + '</HTTPS><RemoteMgt>' + (ad.remoteMgt ? 'true' : 'false') + '</RemoteMgt>' +
          '<RemoteMgtPort>' + xmlEsc(ad.remotePort || '') + '</RemoteMgtPort><RemoteMgtHTTPS>' + (ad.remoteHttps ? 'true' : 'false') + '</RemoteMgtHTTPS>';
        await hnapSet('SetAdministrationSettings', innerAdm);
      }
      await hnapSet('SetDeviceSettings', inner);
      addEvent('管理員密碼已變更，請重新登入', 'warn');"""
if old not in t: raise SystemExit('NOT FOUND')
t=t.replace(old,new,1)
p.write_text(t, encoding='utf-8', newline='\n')
print('patched', len(t))
