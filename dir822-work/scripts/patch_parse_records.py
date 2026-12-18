import pathlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work')
for p in [base/'nexus'/'app.js', base/'extracted'/'nexustest_stage'/'app.js']:
    t=p.read_text(encoding='utf-8')
    old="""  function parseConntrack(text) {
    var out = [];
    String(text || '').split(/\\r?\\n/).forEach(function (line) {"""
    new="""  function parseConntrack(text) {
    var out = [];
    var txt = String(text || '');
    txt = txt.replace(/use=(\\d+)(?=\\s*(?:tcp|udp|icmp|unknown|ipv4|ipv6)\\b)/g, 'use=$1\\n');
    txt.split(/\\r?\\n/).forEach(function (line) {"""
    if old in t:
        t=t.replace(old,new,1)
        p.write_text(t,encoding='utf-8',newline='\n')
        print('patched parser',p)
    elif 'txt = txt.replace(/use=' in t:
        print('already patched',p)
    else:
        print('PATTERN NOT FOUND',p)
