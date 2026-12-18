import pathlib,sys
p=pathlib.Path(r'G:\impl\likej.hub\dir822-work\extracted\rootfs\etc\templates\hnap')/sys.argv[1]
t=p.read_text(errors='ignore')
if len(sys.argv)>2:
    a=int(sys.argv[2]); b=int(sys.argv[3]); print('\n'.join(t.splitlines()[a:b]))
else:
    print(t[:7000])
