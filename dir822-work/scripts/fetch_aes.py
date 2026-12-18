import requests,pathlib
r=requests.get('https://raw.githubusercontent.com/devttys0/delink/main/src/aes.rs',timeout=20)
print(r.status_code,len(r.text))
print(r.text[:6000])
pathlib.Path(r'G:\impl\likej.hub\dir822-work\scripts\delink_aes.rs').write_text(r.text)
