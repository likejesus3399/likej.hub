import pathlib
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
verse = '''      <figure class="login-verse" aria-label="約翰福音 3:16">
        <figcaption>約翰福音 3:16 · John 3:16</figcaption>
        <blockquote lang="zh-Hant">神愛世人，甚至將獨生子賜給他們，叫一切信他的不至滅亡，反得永生</blockquote>
        <p class="verse-en" lang="en">For God so loved the world, that he gave his only begotten Son, that whosoever believeth in him should not perish, but have everlasting life.</p>
      </figure>
'''
needle = '''      </div>
      <p class="login-note">Firmware v3.15B02-custom · DIR-822 C1 · RTL8197D</p>'''
for n in ['login.htm','login.html']:
    p=base/n
    t=p.read_text(encoding='utf-8')
    if 'login-verse' not in t:
        if needle not in t: raise SystemExit('needle missing in '+n)
        t=t.replace(needle, '      </div>\n'+verse+'      <p class="login-note">Firmware v3.15B02-custom · DIR-822 C1 · RTL8197D</p>',1)
        p.write_text(t,encoding='utf-8',newline='\n')
        print('patched',n,len(t))
cssp=base/'styles.css'
css=cssp.read_text(encoding='utf-8')
marker='/* Login verse */'
if marker not in css:
    add='''
/* Login verse */
.login-verse {
  width: min(380px, 100%);
  margin: 22px 0 0;
  padding: 16px 18px 15px;
  border: 1px solid rgba(120, 180, 255, 0.16);
  border-left: 2px solid rgba(34, 211, 238, 0.65);
  border-radius: 14px;
  background: linear-gradient(135deg, rgba(34, 211, 238, 0.06), rgba(139, 92, 246, 0.07));
  text-align: left;
}
.login-verse figcaption {
  margin-bottom: 7px;
  font-size: 10.5px;
  font-weight: 600;
  letter-spacing: 0.12em;
  text-transform: uppercase;
  color: rgba(34, 211, 238, 0.85);
}
.login-verse blockquote {
  margin: 0;
  font-size: 13px;
  font-weight: 500;
  line-height: 1.7;
  color: #e2e8f0;
}
.login-verse .verse-en {
  margin: 7px 0 0;
  font-size: 11px;
  font-style: italic;
  line-height: 1.6;
  color: var(--faint);
}
'''
    css=css.rstrip()+add
    cssp.write_text(css,encoding='utf-8',newline='\n')
    print('patched styles.css',len(css))
