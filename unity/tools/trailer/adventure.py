from synth import *
BPM = 96; B = 60 / BPM; BAR = 4 * B
import json, sys
SEC = json.loads(sys.argv[1]) if len(sys.argv) > 1 else {"build": 10, "riser": 30, "main": 35, "brk": 75, "climax": 80, "end": 100, "len": 108}
T = Track(SEC["len"])
def nbars(a, b): return max(1, int(round((b - a) / BAR)))
chords1 = [['D2','D3','F3','A3'], ['Bb1','Bb2','D3','F3'], ['F2','F3','A3','C4'], ['C2','C3','E3','G3']]
chords2 = [['D2','D3','F3','A3'], ['Bb1','Bb2','D3','F3'], ['G1','G2','Bb2','D3'], ['A1','A2','C#3','E3']]
def chord_at(bar, prog): return prog[bar % 4]
# --- intro 0-10s: drone + choir swell + distant drums
IL = SEC['build']; T.add(0, pad(note_hz(nn('D2')), IL), gain=0.22); T.add(0, pad(note_hz(nn('A2')), IL), gain=0.15)
T.add(IL*0.25, choir(note_hz(nn('D4')), IL*0.75, 0.6), pan=-0.2, gain=0.35); T.add(IL*0.5, choir(note_hz(nn('A4')), IL*0.5, 0.6), pan=0.2, gain=0.3)
for b in range(1, int(IL / BAR) + 1): T.add(IL - b * BAR, taiko(0.6, 50), gain=0.8)
# --- build 10-30s: string ostinato, low brass, drums growing (8 bars)
t0 = SEC['build']
for bar in range(int((SEC['riser'] - t0) / BAR + 0.999)):
    ch = chord_at(bar, chords1); root = nn(ch[1])
    for i in range(8):   # eighths
        n = [root, root + 7, root + 12, root + 7][i % 4]
        T.add(t0 + bar*BAR + i*B/2, strings(note_hz(n), B/2*0.9, 0.7, 2200), pan=-0.3, gain=0.35)
    for n in ch[1:]: T.add(t0 + bar*BAR, strings(note_hz(nn(n)+12), BAR*0.95, 0.5, 1800), pan=0.3, gain=0.18)
    T.add(t0 + bar*BAR, brass(note_hz(nn(ch[0])+12), BAR*0.5, 0.6), gain=0.35)
    T.add(t0 + bar*BAR, taiko(0.9, 48), gain=1.0)
    if bar >= 2: T.add(t0 + bar*BAR + 2*B, taiko(0.7, 60), gain=0.8)
    if bar >= 4:
        for k in (1.5, 3, 3.5): T.add(t0 + bar*BAR + k*B, taiko(0.45, 75), gain=0.6)
# --- riser 30-35
RL = SEC['main'] - SEC['riser']; T.add(SEC['riser'], snare_roll(RL, 0.9), gain=0.5); T.add(SEC['riser'], choir(note_hz(nn('A3')), RL, 0.8), gain=0.3)
T.add(SEC['riser'], strings(note_hz(nn('A2')), RL, 0.8, 3000), gain=0.25)
# --- main theme 35-75 (16 bars)
t1 = SEC['main']; MB = int((SEC['brk'] - t1) / BAR + 0.999)
melody = [  # (beat offset within 4-bar phrase, note, beats)
    (0, 'D4', 3), (3, 'E4', 1), (4, 'F4', 2), (6, 'G4', 1), (7, 'A4', 1), (8, 'C5', 3), (11, 'A4', 1), (12, 'G4', 2), (14, 'E4', 2),
]
melody2 = [(0, 'D4', 2), (2, 'F4', 2), (4, 'Bb4', 3), (7, 'A4', 1), (8, 'G4', 2), (10, 'Bb4', 2), (12, 'A4', 4)]
for bar in range(MB):
    prog = chords1 if (bar // 4) % 2 == 0 else chords2
    ch = chord_at(bar, prog); root = nn(ch[1]); tb = t1 + bar * BAR
    for i in range(8): T.add(tb + i*B/2, strings(note_hz([root, root+7, root+12, root+15 if 'F3' in ch or 'Bb2' in ch else root+16][i % 4] if i%4!=3 else root+7), B/2*0.9, 0.75, 2600), pan=-0.35, gain=0.32)
    for n in ch[1:]:
        T.add(tb, strings(note_hz(nn(n)+12), BAR*0.98, 0.6, 2200), pan=0.35, gain=0.2)
        T.add(tb, choir(note_hz(nn(n)+12), BAR*0.98, 0.7), gain=0.12)
    T.add(tb, brass(note_hz(nn(ch[0])), BAR*0.9, 0.7), gain=0.3)
    # drums: full pattern
    for k, v, pch in [(0, 1.0, 46), (1.5, 0.6, 70), (2, 0.9, 58), (3, 0.5, 75), (3.5, 0.7, 70)]: T.add(tb + k*B, taiko(v, pch), gain=0.95)
    if bar % 4 == 3: T.add(tb + 3*B, snare_roll(B, 0.6), gain=0.4)
    if bar % 4 == 0: T.add(tb, hit(0.6), gain=0.5)
for ph, mel in [(0, melody), (4, melody2), (8, melody), (12, melody2)]:
    for off, n, d in mel:
        if t1 + ph*BAR + off*B >= SEC['brk'] - 0.2: continue
        T.add(t1 + ph*BAR + off*B, brass(note_hz(nn(n)), d*B*0.95, 0.95), pan=0.05, gain=0.55)
        if ph >= 8: T.add(t1 + ph*BAR + off*B, brass(note_hz(nn(n)-12), d*B*0.95, 0.8), gain=0.3)
# --- breakdown 75-80: choir alone, heartbeat drum
BL = SEC['climax'] - SEC['brk']; T.add(SEC['brk'], choir(note_hz(nn('D4')), BL, 0.8), gain=0.35); T.add(SEC['brk'], choir(note_hz(nn('F4')), BL, 0.7), gain=0.25); T.add(SEC['brk'], pad(note_hz(nn('D2')), BL), gain=0.3)
for k in range(int(BL / (BAR/2))): T.add(SEC['brk'] + k*BAR/2, taiko(0.5, 42), gain=0.9)
T.add(SEC['climax'] - 1.5, snare_roll(1.5, 1.0), gain=0.6)
# --- climax 80-100 (8 bars), double drums
t2 = SEC['climax']
for bar in range(int((SEC['end'] - t2) / BAR + 0.999)):
    ch = chord_at(bar, chords2 if bar % 8 >= 4 else chords1); root = nn(ch[1]); tb = t2 + bar*BAR
    for i in range(16): T.add(tb + i*B/4, strings(note_hz([root, root+12, root+7, root+12][i % 4]), B/4*0.9, 0.8, 3000), pan=-0.35, gain=0.25)
    for n in ch[1:]:
        T.add(tb, strings(note_hz(nn(n)+12), BAR, 0.7, 2600), pan=0.35, gain=0.22); T.add(tb, choir(note_hz(nn(n)+12), BAR, 0.8), gain=0.16)
        T.add(tb, brass(note_hz(nn(n)), BAR*0.9, 0.8), gain=0.16)
    for k in range(8): T.add(tb + k*B/2, taiko(0.85 if k % 2 == 0 else 0.55, 46 if k % 4 == 0 else 66), gain=0.9)
    if bar % 2 == 0: T.add(tb, hit(0.7), gain=0.55)
for ph, mel in [(0, melody), (4, melody2)]:
    for off, n, d in mel:
        if t2 + ph*BAR + off*B >= SEC['end'] - 0.2: continue
        T.add(t2 + ph*BAR + off*B, brass(note_hz(nn(n)+12), d*B*0.95, 1.0), gain=0.45);
        T.add(t2 + ph*BAR + off*B, brass(note_hz(nn(n)), d*B*0.95, 1.0), gain=0.4)
# --- ending 100: big D chord + hit, tail
for n in ['D2', 'D3', 'A3', 'D4', 'F4', 'A4']: T.add(SEC['end'], strings(note_hz(nn(n)), 5, 0.9, 2400), gain=0.25); T.add(SEC['end'], choir(note_hz(nn(n)), 5, 0.8), gain=0.12)
T.add(SEC['end'], brass(note_hz(nn('D3')), 3, 1.0), gain=0.5); T.add(SEC['end'], taiko(1.0, 40), gain=1.2); T.add(SEC['end'], hit(1.0), gain=0.7)
write(T, '/home/claude/work/music/adventure.wav')
print('done')
