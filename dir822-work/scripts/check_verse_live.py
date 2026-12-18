import requests
for path in ['/docs/versetest/login.htm','/docs/versetest/styles.css','/docs/versetest/hmac_md5.js']:
    r=requests.get('http://192.168.0.1'+path,timeout=8)
    print(path,r.status_code,len(r.content))
r=requests.get('http://192.168.0.1/docs/versetest/login.htm',timeout=8)
print('zh', '神愛世人，甚至將獨生子賜給他們，叫一切信他的不至滅亡，反得永生' in r.text, 'en', 'For God so loved the world, that he gave his only begotten Son, that whosoever believeth in him should not perish, but have everlasting life.' in r.text)
css=requests.get('http://192.168.0.1/docs/versetest/styles.css',timeout=8)
print('css verse', '.login-verse' in css.text, 'width360', 'min(360px, 100%)' in css.text)
