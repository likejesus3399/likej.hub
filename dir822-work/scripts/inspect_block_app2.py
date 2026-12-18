import pathlib,re
t=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js').read_text(encoding='utf-8')
L=t.splitlines()
for i,l in enumerate(L,1):
    if 'function toast' in l or ('toast-wrap' in l) or ('function parseBlockList' in l) or ('function loadBlocks' in l) or ('function blockInfo' in l):
        print('MARK', i, l[:200])
for i in range(1385,1455):
    print(f'{i}: {L[i-1][:300]}')
i=t.find('function toast')
print('--- toast ---')
print(t[i:i+700])
