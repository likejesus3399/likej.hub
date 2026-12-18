import pathlib, shutil
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
p=base/'nexus'/'app.js'
t=p.read_text(encoding='utf-8')
print('orig size', p.stat().st_size)
old='  var blockTimer = null;\n'
assert old in t
t=t.replace(old, old+'  var navSeq = 0;\n', 1)
old_nav='''  async function navigate(page, force) {
    if (!PAGE_META[page]) page = 'dashboard';
    state.page = page;
    renderNav();
    menuClose();
    if (pageTitle) pageTitle.textContent = PAGE_META[page][0];
    document.title = 'DIR-822 C1 · ' + PAGE_META[page][0];
    view.innerHTML = loadingHtml('正在讀取「' + PAGE_META[page][0] + '」設定…');
    try {
      await LOADERS[page]();
    } catch (e) {
      console.error(e);
      if (String(e.message || e) !== 'unauthorized') toast('讀取設定失敗：' + (e.message || e), 'error');
    }
    renderPage();
    if (page === 'dashboard') startPolling(); else stopPolling();
    if (page === 'clients') startTrafficPolling(); else stopTrafficPolling();
  }'''
new_nav='''  async function navigate(page, force) {
    if (!PAGE_META[page]) page = 'dashboard';
    var myNav = ++navSeq;
    state.page = page;
    renderNav();
    menuClose();
    if (pageTitle) pageTitle.textContent = PAGE_META[page][0];
    document.title = 'DIR-822 C1 · ' + PAGE_META[page][0];
    view.innerHTML = loadingHtml('正在讀取「' + PAGE_META[page][0] + '」設定…');
    try {
      await LOADERS[page]();
    } catch (e) {
      if (myNav !== navSeq) return;
      console.error(e);
      if (String(e.message || e) !== 'unauthorized') toast('讀取設定失敗：' + (e.message || e), 'error');
    }
    if (myNav !== navSeq) return;
    renderPage();
    if (page === 'dashboard') startPolling(); else stopPolling();
    if (page === 'clients') startTrafficPolling(); else stopTrafficPolling();
  }'''
assert old_nav in t, 'navigate anchor not found'
t=t.replace(old_nav,new_nav,1)
old_toast=r'\u81ea\u8a2d\u5206\u9418\u6578\u9700\u70ba 1\u201310080 \u7684\u6574\u6578'
new_toast=r'\u81ea\u8a02\u5206\u9418\u6578\u9700\u70ba 1\u201310080 \u7684\u6574\u6578'
assert t.count(old_toast)==1, ('toast count', t.count(old_toast))
t=t.replace(old_toast,new_toast,1)
old_form='<form data-form="block-client" data-index="\' + index + \'">'
assert old_form in t, 'form anchor missing'
t=t.replace(old_form,'<form data-form="block-client" data-index="\' + index + \'" novalidate>',1)
p.write_text(t,encoding='utf-8',newline='\n')
print('patched size', p.stat().st_size)
dst=base/'extracted'/'rootfs'/'htdocs'/'web'/'nexus'/'app.js'
shutil.copyfile(p,dst)
print('synced rootfs', dst.stat().st_size)
bk=base/'backup'; bk.mkdir(exist_ok=True)
for s,d in [('extracted/custom_fixed.seama','custom_fixed_v8.seama'),('extracted/r.bin','r_v8.bin'),('extracted/rootfs_nostock.squashfs','rootfs_nostock_v8.squashfs'),('extracted/rootfs.list','rootfs.list.v8'),('extracted/up.bin','up_v8.bin'),('firmware/DIR822C1_FW315WWb02_custom_plain.bin','DIR822C1_FW315WWb02_custom_plain_v8.bin')]:
    sp=base/s
    if sp.exists(): shutil.copyfile(sp, bk/d)
print('v8 backups done')
