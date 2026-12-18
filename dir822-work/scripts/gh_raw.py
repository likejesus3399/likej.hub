import requests
paths=[
 'target/linux/realtek/dts/DIR822C1.dts',
 'target/linux/realtek/rtl8197d/target.mk',
 'target/linux/realtek/rtl8197d/profiles/',
 'target/linux/realtek/image/Makefile',
 'target/linux/realtek/Makefile',
 'README.md'
]
for p in paths:
    u='https://raw.githubusercontent.com/ggbruno/openwrt/Realtek/'+p
    r=requests.get(u,timeout=20)
    print('===',p,r.status_code,len(r.text))
    print(r.text[:2500])
