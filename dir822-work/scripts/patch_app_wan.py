import pathlib
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js')
t=p.read_text(encoding='utf-8')
def rep(old,new):
    global t
    if old not in t: raise SystemExit('NOT FOUND: '+old[:120])
    t=t.replace(old,new,1)

rep("""      }).join('') + '</div>';
    if (type === 'dhcp') {""",
"""      }).join('') + '</div>' +
      '<div class="field" style="max-width:420px;margin-bottom:16px"><label>MAC Clone（複製 PC MAC）</label>' + switchHtml(!!w.macCloneEnable, 'wan.macCloneEnable') + '</div>';
    if (type === 'dhcp') {""")

rep("""      inner = '<Type>DHCP</Type><MacAddress>' + xmlEsc(w.mac || '') + '</MacAddress><MTU>' + xmlEsc(w.mtu || '1500') + '</MTU>' +""",
"""      inner = '<Type>DHCP</Type><MacAddress>' + xmlEsc(w.macCloneEnable ? (w.mac || '') : '') + '</MacAddress><MTU>' + xmlEsc(w.mtu || '1500') + '</MTU>' +""")
rep("""      inner = '<Type>Static</Type><MacAddress>' + xmlEsc(w.mac || '') + '</MacAddress><IPAddress>' + xmlEsc(w.ipaddr) + '</IPAddress><SubnetMask>' + xmlEsc(w.mask) + '</SubnetMask>' +""",
"""      inner = '<Type>Static</Type><MacAddress>' + xmlEsc(w.macCloneEnable ? (w.mac || '') : '') + '</MacAddress><IPAddress>' + xmlEsc(w.ipaddr) + '</IPAddress><SubnetMask>' + xmlEsc(w.mask) + '</SubnetMask>' +""")
rep("""        '<MacAddress>' + xmlEsc(w.mac || '') + '</MacAddress><ConfigDNS><Primary>' + xmlEsc(w.dns1 || '') + '</Primary><Secondary>' + xmlEsc(w.dns2 || '') + '</Secondary></ConfigDNS>';""",
"""        '<MacAddress>' + xmlEsc(w.macCloneEnable ? (w.mac || '') : '') + '</MacAddress><ConfigDNS><Primary>' + xmlEsc(w.dns1 || '') + '</Primary><Secondary>' + xmlEsc(w.dns2 || '') + '</Secondary></ConfigDNS>';""")

p.write_text(t, encoding='utf-8', newline='\n')
print('patched', len(t))
