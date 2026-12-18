import pathlib,re
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
t=(b/'app.js').read_text(encoding='utf-8')
m=re.search(r'var ICON_PATHS\s*=\s*\{(.{0,4000})', t, re.S)
print(m.group(0)[:1800] if m else 'no icon paths')
css=(b/'styles.css').read_text(encoding='utf-8')
for term in ['table-wrap','.table','table {','.card-sub']:
 for m in re.finditer(re.escape(term),css):
  print(term,m.start(),repr(css[m.start():m.start()+260]))
  break
