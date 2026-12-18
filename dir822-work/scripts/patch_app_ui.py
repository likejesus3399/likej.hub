import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
def rep(old,new):
    global t
    if old not in t: raise SystemExit('NOT FOUND: '+old[:100])
    t=t.replace(old,new,1)
rep("""    if (c.signal) return c.signal;
    if (c.type === 'LAN') return '有線';
    return '—';""",
"""    if (c.signal) return c.signal;
    return '—';""")
rep("""return '<tr><td><strong>' + esc(r.name || '未命名') + '</strong></td><td>' + esc(r.srcInterface) + '</td><td class="mono">' + esc(r.srcStart || '—') + '</td><td>' + esc(r.destInterface) + '</td><td class="mono">' + esc(r.destStart || '—') + '</td><td>' + esc(r.protocol) + '</td><td class="mono">' + esc(r.portStart) + (r.portEnd && r.portEnd !== r.portStart ? '–' + esc(r.portEnd) : '') + '</td>' +""",
"""return '<tr><td><strong>' + esc(r.name || '未命名') + '</strong></td><td>' + esc(r.srcInterface) + '</td><td class="mono">' + esc(r.srcStart || '—') + (r.srcEnd && r.srcEnd !== r.srcStart ? '–' + esc(r.srcEnd) : '') + '</td><td>' + esc(r.destInterface) + '</td><td class="mono">' + esc(r.destStart || '—') + (r.destEnd && r.destEnd !== r.destStart ? '–' + esc(r.destEnd) : '') + '</td><td>' + esc(r.protocol) + '</td><td class="mono">' + (r.portStart ? esc(r.portStart) + (r.portEnd && r.portEnd !== r.portStart ? '–' + esc(r.portEnd) : '') : '—') + '</td>' +""")
p.write_text(t, encoding='utf-8', newline='\n')
print('patched', len(t))
