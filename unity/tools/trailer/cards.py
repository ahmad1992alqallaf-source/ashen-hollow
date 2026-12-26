# Title cards and text overlays for the Ashen Hollow trailers (cairo -> ffmpeg).
import cairocffi as cairo, numpy as np, subprocess, math, random, sys
W, H, FPS = 1920, 1080, 30
def text_layer(ctx, txt, size, y, alpha, font="Marcellus", spacing=0.12, color=(1.0, 0.86, 0.58), glow=True):
    ctx.select_font_face(font, cairo.FONT_SLANT_NORMAL, cairo.FONT_WEIGHT_NORMAL); ctx.set_font_size(size)
    # letter spacing by hand
    chars = list(txt); widths = [ctx.text_extents(c)[4] for c in chars]; gap = size * spacing
    total = sum(widths) + gap * (len(chars) - 1); x = (W - total) / 2
    if glow:
        for rr, a in [(10, 0.05), (6, 0.08), (3, 0.12)]:
            xx = x
            for c, w in zip(chars, widths):
                for dx, dy in [(-rr,0),(rr,0),(0,-rr),(0,rr)]:
                    ctx.move_to(xx + dx, y + dy); ctx.set_source_rgba(1.0, 0.55, 0.2, a * alpha); ctx.show_text(c)
                xx += w + gap
    xx = x
    for c, w in zip(chars, widths):
        ctx.move_to(xx, y); ctx.set_source_rgba(color[0], color[1], color[2], alpha); ctx.show_text(c); xx += w + gap
def card(path, lines, secs=3.0, embers=True, bg=(0.02, 0.015, 0.012)):
    """lines: [(text, size, y, font, delay)]"""
    n = int(secs * FPS); rnd = random.Random(len(path))
    parts = [[rnd.uniform(0, W), rnd.uniform(0, H), rnd.uniform(0.6, 2.6), rnd.uniform(15, 45), rnd.uniform(0, 6.28)] for _ in range(90)]
    p = subprocess.Popen(['ffmpeg', '-y', '-loglevel', 'error', '-f', 'rawvideo', '-pix_fmt', 'bgra', '-s', f'{W}x{H}', '-r', str(FPS), '-i', '-',
                          '-c:v', 'libx264', '-pix_fmt', 'yuv420p', '-crf', '16', '-preset', 'medium', path], stdin=subprocess.PIPE)
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H)
    for f in range(n):
        t = f / FPS; ctx = cairo.Context(surf)
        g = cairo.RadialGradient(W/2, H/2, 50, W/2, H/2, W*0.7); g.add_color_stop_rgb(0, bg[0]*3, bg[1]*2.5, bg[2]*2); g.add_color_stop_rgb(1, *bg)
        ctx.set_source(g); ctx.paint()
        if embers:
            for pt in parts:
                x = pt[0] + math.sin(t * 0.8 + pt[4]) * 20; y = (pt[1] - t * pt[3]) % H
                a = 0.35 + 0.35 * math.sin(t * 2 + pt[4])
                rg = cairo.RadialGradient(x, y, 0, x, y, pt[2] * 4); rg.add_color_stop_rgba(0, 1, 0.6, 0.25, a); rg.add_color_stop_rgba(1, 1, 0.4, 0.1, 0)
                ctx.set_source(rg); ctx.arc(x, y, pt[2] * 4, 0, 6.283); ctx.fill()
        for (txt, size, y, font, delay) in lines:
            fin = min(1, max(0, (t - delay) / 0.7)); fout = min(1, max(0, (secs - t) / 0.5)); a = fin * fout
            if a > 0: text_layer(ctx, txt, size, y - (1 - fin) * 12, a, font, 0.12 if font == "Marcellus" else 0.25,
                                 (1.0, 0.86, 0.58) if font == "Marcellus" else (0.92, 0.92, 0.95), font == "Marcellus")
        p.stdin.write(bytes(surf.get_data()))
    p.stdin.close(); p.wait()
def overlay_png(path, txt, size=54, y=None, sub=None):
    """a lower-third caption with transparency, for laying over a shot"""
    surf = cairo.ImageSurface(cairo.FORMAT_ARGB32, W, H); ctx = cairo.Context(surf)
    y = y or H - 190
    text_layer(ctx, txt, size, y, 1.0, "Marcellus", 0.14)
    if sub: text_layer(ctx, sub, int(size * 0.42), y + size * 0.85, 0.9, "Manrope", 0.3, (0.92, 0.92, 0.95), False)
    surf.write_to_png(path)
if __name__ == "__main__":
    card('/home/claude/work/edit/test_card.mp4', [("ASHEN HOLLOW", 120, 560, "Marcellus", 0.2), ("A WORLD THAT REMEMBERS", 30, 630, "Manrope", 1.0)], 3.0)
    print('ok')
