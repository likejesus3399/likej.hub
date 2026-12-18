import pathlib, shutil
base = pathlib.Path(r'G:\impl\likej.hub\dir822-work')
nexus = base / 'nexus'
stage = base / 'extracted' / 'nexustest_stage'
if stage.exists(): shutil.rmtree(stage)
stage.mkdir(parents=True)
for f in ['api.php','api.sh','app.js','styles.css','index.htm','index.html','login.htm','login.html','hmac_md5.js','AES.js']:
    shutil.copyfile(nexus/f, stage/f)
p = stage / 'api.php'
t = p.read_text(encoding='utf-8').replace('/var/htdocs/web/nexus/api.sh', '/var/htdocs/web/nexustest/api.sh')
p.write_text(t, encoding='utf-8', newline='\n')
print('stage files', len(list(stage.iterdir())))
