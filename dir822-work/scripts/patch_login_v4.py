import pathlib,re
base=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus')
# ---- login.htm ----
p=base/'login.htm'
t=p.read_text(encoding='utf-8')
hero=re.search(r'<section class="login-hero">.*?</section>', t, re.S)
if not hero: raise SystemExit('no hero')
hero_orig=hero.group(0)
mark=re.search(r'<div class="brand-mark"[^>]*>.*?</div>', hero_orig, re.S)
if not mark: raise SystemExit('no mark')
mark_html=mark.group(0)
# remove old panel verse first
t=re.sub(r'\s*<figure class="login-verse"[^>]*>.*?</figure>', '', t, count=1, flags=re.S)
new_hero = '''<section class="login-hero">
      <div class="hero-brand">
        ''' + mark_html + '''
        <div class="brand-text"><strong>DIR-822 C1</strong><span>路由器管理介面</span></div>
      </div>
      <figure class="login-verse hero-verse" aria-label="約翰福音 3:16">
        <figcaption>約翰福音 3:16 · John 3:16</figcaption>
        <blockquote lang="zh-Hant">神愛世人，甚至將獨生子賜給他們，叫一切信他的不至滅亡，反得永生</blockquote>
        <p class="verse-en" lang="en">For God so loved the world, that he gave his only begotten Son, that whosoever believeth in him should not perish, but have everlasting life.</p>
      </figure>
      <div class="hero-metrics">
        <div><strong>DIR-822 C1</strong><span>D-Link 無線路由器</span></div>
        <div><strong>2.4G + 5G</strong><span>雙頻 Wi-Fi</span></div>
        <div><strong>HNAP</strong><span>加密登入驗證</span></div>
      </div>
    </section>'''
t=re.sub(r'<section class="login-hero">.*?</section>', lambda m: new_hero, t, count=1, flags=re.S)
t=t.replace('<title>NEXUS · 登入</title>','<title>DIR-822 C1 · 登入</title>')
p.write_text(t,encoding='utf-8',newline='\n')
(base/'login.html').write_text(t,encoding='utf-8',newline='\n')
print('login patched',len(t),'NEXUS count',t.count('NEXUS'))
# ---- index ----
for n in ['index.htm','index.html']:
    p=base/n
    t=p.read_text(encoding='utf-8')
    t=t.replace('<title>NEXUS · DIR-822 C1 控制中心</title>','<title>DIR-822 C1 · 控制中心</title>')
    t=t.replace('<strong>NEXUS</strong><span>DIR-822 C1</span>','<strong>DIR-822 C1</strong><span>路由器管理介面</span>')
    p.write_text(t,encoding='utf-8',newline='\n')
    print(n,'NEXUS count',t.count('NEXUS'))
# ---- app.js ----
p=base/'app.js'
t=p.read_text(encoding='utf-8')
for old,new in [
    ("'NEXUS · '", "'DIR-822 C1 · '"),
    ('NEXUS 診斷主控台','DIR-822 C1 診斷主控台'),
    ('NEXUS 控制台','DIR-822 C1 控制台'),
    ('（自訂 NEXUS）','（DIR-822 自訂韌體）'),
    ('nexus://diagnostics','dir822://diagnostics'),
]:
    t=t.replace(old,new)
p.write_text(t,encoding='utf-8',newline='\n')
print('app NEXUS count',t.count('NEXUS'))
# ---- styles.css append overrides ----
p=base/'styles.css'
t=p.read_text(encoding='utf-8')
extra = '''

/* ===== Login v4: prominent Scripture hero, DIR-822 C1 branding ===== */
.login-hero { padding: 36px 42px 32px; }
.login-hero .login-verse {
  width: 100%;
  max-width: 520px;
  margin: auto 0;
  padding: 28px 30px 26px;
  border: 1px solid rgba(120, 180, 255, 0.22);
  border-left: 3px solid rgba(34, 211, 238, 0.9);
  border-radius: 20px;
  background: linear-gradient(140deg, rgba(34, 211, 238, 0.12), rgba(139, 92, 246, 0.12) 55%, rgba(7, 13, 25, 0.5));
  box-shadow: 0 22px 60px rgba(0, 0, 0, 0.28), inset 0 0 40px rgba(34, 211, 238, 0.04);
  text-align: left;
}
.login-hero .login-verse figcaption {
  display: flex;
  align-items: center;
  gap: 10px;
  margin-bottom: 18px;
  font-size: 12px;
  letter-spacing: 0.14em;
  color: rgba(34, 211, 238, 0.95);
}
.login-hero .login-verse figcaption::before {
  content: "";
  width: 26px;
  height: 1px;
  background: rgba(34, 211, 238, 0.7);
}
.login-hero .login-verse blockquote {
  margin: 0;
  font-size: clamp(22px, 2.35vw, 29px);
  font-weight: 600;
  line-height: 1.75;
  letter-spacing: 0.04em;
  color: #f8fbff;
  text-shadow: 0 1px 18px rgba(0, 0, 0, 0.3);
}
.login-hero .login-verse .verse-en {
  margin: 20px 0 0;
  padding-top: 16px;
  border-top: 1px solid rgba(120, 180, 255, 0.14);
  font-size: 13.5px;
  font-style: italic;
  line-height: 1.75;
  color: #b9c8dd;
}
@media (max-width: 1020px) {
  .login-shell { grid-template-columns: 1fr; max-width: 600px; }
  .login-hero { display: flex; padding: 24px 26px 22px; border-right: 0; border-bottom: 1px solid var(--line); }
  .login-hero .hero-brand { margin: 0 auto; }
  .login-hero .hero-metrics { display: none; }
  .login-hero .login-verse { margin: 20px auto 0; max-width: 100%; padding: 20px 20px 18px; border-radius: 16px; }
  .login-hero .login-verse figcaption { margin-bottom: 12px; font-size: 11px; }
  .login-hero .login-verse blockquote { font-size: 19px; line-height: 1.7; letter-spacing: 0.02em; }
  .login-hero .login-verse .verse-en { margin-top: 12px; padding-top: 11px; font-size: 12px; line-height: 1.65; }
  .login-panel { padding: 26px 24px 30px; min-height: 0; }
}
@media (max-width: 720px) {
  .login-hero { padding: 20px 18px 18px; }
  .login-hero .login-verse { margin-top: 16px; padding: 18px 16px 16px; }
  .login-hero .login-verse blockquote { font-size: 17px; line-height: 1.65; }
  .login-hero .login-verse .verse-en { font-size: 11.5px; }
  .login-panel { padding: 24px 20px 28px; }
}
'''
if 'Login v4: prominent Scripture hero' not in t:
    t = t + extra
p.write_text(t,encoding='utf-8',newline='\n')
print('styles',len(t))
