import subprocess, sys, glob
src, out = sys.argv[1], sys.argv[2]
fs = sorted(glob.glob(src + '/*/peek_02.jpg'))
args = []; fl = []
for i, f in enumerate(fs):
    args += ['-i', f]; lab = f.split('/')[-2]
    fl.append(f"[{i}]scale=480:270,drawtext=fontfile=/root/.fonts/Manrope.ttf:text='{lab}':x=8:y=8:fontsize=22:fontcolor=yellow[v{i}]")
n = len(fs)
while n % 4: args += ['-f', 'lavfi', '-i', 'color=black:s=480x270:d=1']; fl.append(f"[{n}]null[v{n}]"); n += 1
rows = [''.join(f'[v{r*4+c}]' for c in range(4)) + f'hstack=4[r{r}]' for r in range(n // 4)]
fc = ';'.join(fl + rows) + ';' + ''.join(f'[r{r}]' for r in range(n // 4)) + f'vstack={n//4}'
subprocess.run(['ffmpeg', '-loglevel', 'error', '-y', *args, '-filter_complex', fc, '-frames:v', '1', out], check=True)
