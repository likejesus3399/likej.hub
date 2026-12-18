import pathlib
t=pathlib.Path(r'G:\impl\likej.hub\dir822-work\nexus\app.js').read_text(encoding='utf-8')
L=t.splitlines()
for kw in ['blockRemaining','fmtBlockCountdown','data-block-remaining','setInterval','loadBlocks','state.blocks','blockTimer','blocksAt']:
    print('===', kw)
    for i,l in enumerate(L,1):
        if kw in l: print(i, l[:240])
print('--- 340..440 ---')
for i in range(340,441): print(f'{i}: {L[i-1][:250]}')
print('--- around interval usage ---')
for i,l in enumerate(L,1):
    if 'setInterval' in l:
        for j in range(max(1,i-12), min(len(L),i+10)+1): print(f'{j}: {L[j-1][:250]}')
        print('-----')
