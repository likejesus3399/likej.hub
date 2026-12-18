import pathlib
for f in ['router_api.py','hnap_get.py','router_exec.py']:
 p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\scripts')/f
 print('=====',f); print(p.read_text(encoding='utf-8')[:3500])
