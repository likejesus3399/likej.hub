import pathlib
for p in ['G:/impl/likej.hub/dir822-work/nexus-dev/probes/t.sh']:
    b=pathlib.Path(p).read_bytes()
    print(repr(b))
