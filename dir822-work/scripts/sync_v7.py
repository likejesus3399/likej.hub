import pathlib, shutil, os
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
src=base/'nexus'; dst=base/'extracted'/'rootfs'/'htdocs'/'web'/'nexus'
prod=['AES.js','api.php','api.sh','app.js','blockctl.sh','blockd.sh','hmac_md5.js','index.htm','index.html','login.htm','login.html','styles.css']
for f in prod:
    s=src/f
    if not s.is_file(): raise SystemExit('missing '+f)
    shutil.copyfile(s, dst/f)
    print('copied', f, s.stat().st_size)
for f in ['login.php','test1.sh','test2.sh','test_traffic.htm','blocklib.sh','blocklib_old.sh']:
    p=dst/f
    if p.exists():
        p.unlink(); print('removed stale', f)
shutil.copyfile(base/'scripts'/'S99nexus_block.sh', base/'extracted'/'rootfs'/'etc'/'init0.d'/'S99nexus_block.sh')
print('copied S99nexus_block.sh')
# README update
rp=base/'docs'/'README.md'
t=rp.read_text(encoding='utf-8')
t=t.replace('登入頁設計與裝置流量監控。','登入頁設計、裝置流量監控與裝置限時上網封鎖。')
t=t.replace('7. [登入頁、十字架 Logo 與裝置流量監控](07-login-branding-traffic.md)\n8. [驗證清單與排錯](08-verification-troubleshooting.md)','7. [登入頁、十字架 Logo 與裝置流量監控](07-login-branding-traffic.md)\n8. [驗證清單與排錯](08-verification-troubleshooting.md)\n9. [常用指令速查](09-command-cheatsheet.md)\n10. [裝置限時上網封鎖](10-timed-device-block.md)')
t=t.replace('v5 十字架 Logo、v6 裝置流量監控','v5 十字架 Logo、v6 裝置流量監控、v7 裝置限時上網封鎖')
rp.write_text(t,encoding='utf-8',newline='\n')
print('README updated')
# rootfs.list additions
lp=base/'extracted'/'rootfs.list'
lines=lp.read_text(encoding='utf-8').splitlines()
adds=[
 'file /htdocs/web/nexus/blockctl.sh 0775 0 0 htdocs/web/nexus/blockctl.sh',
 'file /htdocs/web/nexus/blockd.sh 0775 0 0 htdocs/web/nexus/blockd.sh',
 'file /etc/init0.d/S99nexus_block.sh 0775 0 0 etc/init0.d/S99nexus_block.sh',
]
for a in adds:
    if a not in lines: lines.append(a)
lp.write_text('\n'.join(lines)+'\n',encoding='utf-8',newline='\n')
print('rootfs.list lines',len(lines))
print('rootfs nexus files:', sorted(p.name for p in dst.iterdir() if p.is_file()))
