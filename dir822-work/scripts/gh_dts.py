import requests, re
for n in range(100,112):
    try:
        r=requests.get(f'https://forum.openwrt.org/t/70975/{n}.json',timeout=15)
        if not r.ok: continue
        p=r.json().get('post_stream',{}).get('posts',[{}])[0]
        txt=re.sub('<[^>]+>','',p.get('cooked',''))
        if any(k in txt for k in ['DIR-822','DIR822','822 C1','822']):
            print('=== post',p.get('post_number'),p.get('username'))
            print(txt[:3000])
    except Exception as e: print(n,e)
print('=== dts')
for p in ['target/linux/realtek/dts/RTL819X.dtsi','target/linux/realtek/files-4.14/arch/mips/boot/dts/realtek/rtl8197d.dts','target/linux/realtek/base-files/etc/board.d/02_network','target/linux/realtek/base-files/lib/realtek.sh','target/linux/realtek/rtl8197d/config-4.14']:
    r=requests.get('https://raw.githubusercontent.com/ggbruno/openwrt/Realtek/'+p,timeout=20)
    print('---',p,r.status_code,len(r.text))
    print(r.text[:4500])
