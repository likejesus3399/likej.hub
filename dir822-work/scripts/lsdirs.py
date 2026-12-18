import os
for d in [r'G:\impl\likej.hub\dir822-work', r'G:\impl\likej.hub\dir822-work\scripts', r'G:\impl\likej.hub\dir822-work\extracted']:
    print('===',d)
    for x in sorted(os.listdir(d)):
        print(' ', x)
