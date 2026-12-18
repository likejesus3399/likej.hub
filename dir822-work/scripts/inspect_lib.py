import pathlib
root=pathlib.Path(r'G:\\impl\\likej.hub\\dir822-work\\extracted\\rootfs\\htdocs\\web')
t=(root/'js/libajax.js').read_text(errors='replace')
print(t[:2600])
print('=== HNAP.js ===')
print((root/'js/HNAP.js').read_text(errors='replace')[:5200])
