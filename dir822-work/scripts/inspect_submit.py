import pathlib
t=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js').read_text(encoding='utf-8')
i=t.find("addEventListener('submit'")
print('SUBMIT AT', i)
print(t[i-300:i+900])
print('--- toastRoot html ---')
h=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\index.htm').read_text(encoding='utf-8')
j=h.find('toastRoot'); print(h[j-150:j+150])
