# Builds a trailer from filmed shots + cards + music. Usage: python3 assemble.py <reel>
import subprocess, os, sys, json
sys.path.insert(0, '/home/claude/work/edit'); from cards import card, overlay_png, W, H, FPS
REEL = (sys.argv[1] if len(sys.argv) > 1 and sys.argv[1] in ('adventure','artisan') else 'adventure'); SRC = f'/mnt/user-data/uploads/AshenHollow/HeroShots/trailer_{REEL}'; OUT = f'/home/claude/work/edit/{REEL}'; os.makedirs(OUT, exist_ok=True)
XF = 0.45   # crossfade
def shot(name):
    for d in sorted(os.listdir(SRC)):
        if d.split('_', 1)[1] == name: return os.path.join(SRC, d, name + '.mp4')
    raise SystemExit('missing shot ' + name)
def run(cmd): subprocess.run(cmd, check=True)
BARS = 132   # 2.39:1 letterbox bars
def seg_clip(i, name, start, dur, caption=None, sub=None, speed=1.0):
    out = f'{OUT}/s{i:02d}.mp4'
    vf = f"setpts=PTS/{speed},trim=0:{dur},setpts=PTS-STARTPTS," if speed != 1.0 else f"trim=0:{dur},setpts=PTS-STARTPTS,"
    vf += ("eq=contrast=1.07:saturation=1.12:gamma=0.98,colorbalance=rs=0.03:bs=-0.03:rh=0.02:bh=0.03,vignette=PI/5,"
           f"drawbox=x=0:y=0:w=iw:h={BARS}:color=black:t=fill,drawbox=x=0:y=ih-{BARS}:w=iw:h={BARS}:color=black:t=fill")
    inputs = ['-ss', str(start), '-i', shot(name)]
    if caption:
        png = f'{OUT}/cap{i:02d}.png'; overlay_png(png, caption, 52, H - BARS - 70, sub)
        inputs += ['-loop', '1', '-i', png]
        fc = f"[0:v]{vf}[v];[1:v]format=rgba,fade=t=in:st=0.4:d=0.6:alpha=1,fade=t=out:st={max(1.0, dur-0.9)}:d=0.6:alpha=1[c];[v][c]overlay=0:0:shortest=1,format=yuv420p[o]"
        run(['ffmpeg', '-y', '-loglevel', 'error', *inputs, '-filter_complex', fc, '-map', '[o]', '-t', str(dur), '-r', str(FPS), '-c:v', 'libx264', '-crf', '16', '-preset', 'medium', '-an', out])
    else:
        run(['ffmpeg', '-y', '-loglevel', 'error', *inputs, '-vf', vf + ',format=yuv420p', '-t', str(dur), '-r', str(FPS), '-c:v', 'libx264', '-crf', '16', '-preset', 'medium', '-an', out])
    return out, dur
def seg_card(i, lines, dur):
    out = f'{OUT}/s{i:02d}.mp4'; card(out, lines, dur); return out, dur
def build(segs, music, total_fade=2.5, title=''):
    files = []
    for i, s in enumerate(segs):
        files.append(seg_clip(i, *s[1:]) if s[0] == 'clip' else seg_card(i, *s[1:]))
    # crossfade chain
    inputs = []; [inputs.extend(['-i', f]) for f, _ in files]
    fc = []; last = '[0:v]'; t = files[0][1]
    for k in range(1, len(files)):
        off = t - XF; lab = f'[x{k}]'
        fc.append(f"{last}[{k}:v]xfade=transition=fade:duration={XF}:offset={off:.3f}{lab}"); last = lab; t = off + files[k][1]
    total = t
    fc.append(f"{last}fade=t=in:st=0:d=0.8,fade=t=out:st={total-1.2:.3f}:d=1.2,format=yuv420p[v]")
    n = len(files)
    fc.append(f"[{n}:a]atrim=0:{total:.3f},afade=t=in:st=0:d=0.5,afade=t=out:st={total-total_fade:.3f}:d={total_fade}[a]")
    out = f'/home/claude/work/edit/Ashen_Hollow_{title}_Trailer.mp4'
    run(['ffmpeg', '-y', '-loglevel', 'error', *inputs, '-i', music, '-filter_complex', ';'.join(fc), '-map', '[v]', '-map', '[a]',
         '-c:v', 'libx264', '-crf', '17', '-preset', 'medium', '-pix_fmt', 'yuv420p', '-c:a', 'aac', '-b:a', '256k', '-movflags', '+faststart', out])
    print(out, round(total, 1), 's')
    return out
