import pathlib,re
root=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\htdocs\web')
def dump(fn, terms, pre=400, post=1800, maxn=4):
    p=root/fn
    if not p.exists():
        print('MISSING', fn); return
    t=p.read_text(errors='replace')
    print('########', fn, len(t))
    for term in terms:
        n=0
        for m in re.finditer(re.escape(term), t):
            i=m.start(); n+=1
            print('=====',fn,term,i)
            print(t[max(0,i-pre):i+post].replace('\n',' '))
            if n>=maxn: break
dump('WiFi.html', ['SetWLanRadioSettings/RadioID','SetWLanRadioSecurity/RadioID','id="channelWidth','id="channel_','id="securityType'], 500, 1800, 2)
