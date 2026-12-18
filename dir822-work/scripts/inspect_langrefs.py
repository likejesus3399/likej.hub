import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
for rel in ['Wizard.html','info/Login.html','webaccess/index.php']:
    t=(root/rel).read_text(errors='replace')
    for term in ['localization/version','localization/builddate','LANG_VER']:
        for m in list(re.finditer(re.escape(term),t))[:2]:
            i=m.start(); print('====',rel,term,i); print(t[max(0,i-400):i+500].replace('\n',' '))
