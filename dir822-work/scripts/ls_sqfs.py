import os, pathlib
b=pathlib.Path(r'G:\impl\likej.hub\dir822-work\tools\sqfsng\squashfs-tools-ng-1.3.2-mingw64')
for root,dirs,files in os.walk(b):
    lvl=root[len(str(b)):].count(os.sep)
    if lvl>2: continue
    print(root)
    for f in files[:30]: print('  ',f)
