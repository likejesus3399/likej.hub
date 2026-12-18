import pathlib,re
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
t=(b/'app.js').read_text(encoding='utf-8')
i=t.find('function icon(')
print(t[i:i+2200])
for term in ['var pollTimer','function apiCall','function refreshPage','function renderPage','function pageHead']:
 j=t.find(term); print('\n==',term,j); print(t[j:j+900] if j>=0 else '')
css=(b/'styles.css').read_text(encoding='utf-8')
for term in ['.table ','.badge','.btn-sm','.chips','.grid-2']:
 j=css.find(term); print('\nCSS==',term,j); print(css[j:j+500] if j>=0 else '')
