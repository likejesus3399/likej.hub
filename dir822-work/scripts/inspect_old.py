import pathlib,re
root=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\htdocs\\web')
t=(root/'Internet.html').read_text(errors='replace')
for term in ['SetWanSettings/Type','SetWanSettings/Username','SetWanSettings/Password','DHCPPPoE','StaticPPoE','SetWanSettings/ConfigDNS','SetWanSettings/ServiceName','AutoReconnect','MaxIdleTime','MacClone']:
    i=t.find(term)
    print('== INT',term,i)
    if i>=0: print(t[max(0,i-350):i+500].replace('\\n',' '))
t=(root/'System.html').read_text(errors='replace') if (root/'System.html').exists() else ''
print('System exists',len(t))
for term in ['SetDeviceSettings','ChangePassword','AdminPassword','getcfg.php','Backup','SetFactoryDefault','Reboot']:
    i=t.find(term)
    print('== SYS',term,i)
    if i>=0: print(t[max(0,i-400):i+700].replace('\\n',' '))
