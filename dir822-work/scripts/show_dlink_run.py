import pathlib
p=pathlib.Path(r'C:\Users\likejesus\AppData\Local\Temp\opencode\dlink\dlink_run.py')
print(p.read_text(encoding='utf-8')[:9000])
