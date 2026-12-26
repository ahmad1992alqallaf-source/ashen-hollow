from synth import *
BPM = 104; B = 60 / BPM; BAR = 3 * B   # a 3/4 folk lilt
import json, sys
SEC = json.loads(sys.argv[1]) if len(sys.argv) > 1 else {"town": 8.1, "breath": 27.9, "work": 30.5, "full": 50.7, "end": 66.4, "len": 72}
T = Track(SEC["len"])
def nb(a, b): return max(1, int(round((b - a) / BAR)))
prog = [['G2','G3','B3','D4'], ['C3','C4','E4','G4'], ['E2','E3','G3','B3'], ['D3','D4','F#4','A4']]
prog2 = [['C3','C4','E4','G4'], ['G2','G3','B3','D4'], ['A2','A3','C4','E4'], ['D3','D4','F#4','A4']]
mel_a = [(0,'D5',1),(1,'B4',1),(2,'G4',1),(3,'A4',2),(5,'B4',1),(6,'C5',1.5),(7.5,'B4',0.5),(8,'A4',1),(9,'G4',2),(11,'F#4',1)]
mel_b = [(0,'E5',1),(1,'D5',1),(2,'C5',1),(3,'B4',2),(5,'G4',1),(6,'A4',1),(7,'B4',1),(8,'C5',1),(9,'D5',3)]
def bars(t0, n, p, density=1.0, flute_mel=None, drums=True, strings_on=False, brightness=1.0):
    for bar in range(n):
        ch = p[bar % 4]; tb = t0 + bar * BAR; root = nn(ch[0])
        # lute: bass on 1, chord arpeggio on 2 and 3 (and the "and"s when dense)
        T.add(tb, pluck(note_hz(root), BAR, 0.9), pan=-0.1, gain=0.5)
        arp = [nn(x) for x in ch[1:]] + [nn(ch[2]) + 12]
        steps = 6 if density > 0.6 else 3
        for i in range(steps):
            t = tb + (i + (1 if steps == 3 else 0)) * (BAR / 6 if steps == 6 else B)
            if steps == 6 and i == 0: continue
            T.add(t, pluck(note_hz(arp[i % len(arp)]), B, 0.55 * brightness), pan=-0.35, gain=0.32)
        if strings_on:
            for x in ch[1:]: T.add(tb, strings(note_hz(nn(x)), BAR, 0.45, 1500), pan=0.3, gain=0.14)
        T.add(tb, pad(note_hz(root), BAR, 0.4), gain=0.12)
        if drums:
            T.add(tb, frame_drum(0.8), gain=0.5); T.add(tb + 2 * B, frame_drum(0.45), gain=0.35)
            for k in range(6): T.add(tb + k * B / 2, shaker(0.5 if k % 2 else 0.3), pan=0.4, gain=0.25)
    if flute_mel:
        for ph in range(0, n, 4):
            mel = flute_mel[(ph // 4) % len(flute_mel)]
            for off, nt, d in mel: T.add(t0 + ph * BAR + off * B, flute(note_hz(nn(nt)), d * B * 0.95, 0.9), pan=0.15, gain=0.33)
# morning: lute alone, a harp-like shimmer
bars(0, nb(0, SEC["town"]), prog, density=0.3, drums=False)
for i, n in enumerate(['G5','D5','B4','G4','B4','D5']): T.add(1 + i * 0.35, pluck(note_hz(nn(n)), 1, 0.4), pan=0.5, gain=0.25)
# the town wakes: drums, flute theme
bars(SEC["town"], nb(SEC["town"], SEC["breath"]), prog, density=1.0, flute_mel=[mel_a, mel_b])
# a breath
bars(SEC["breath"], nb(SEC["breath"], SEC["work"]), prog, density=0.3, drums=False)
# the workshops: strings warm in, second progression
bars(SEC["work"], nb(SEC["work"], SEC["full"]), prog2, density=1.0, flute_mel=[mel_b, mel_a], strings_on=True)
# full: strings, choir softly
t3 = SEC["full"]; nf = nb(t3, SEC["end"])
bars(t3, nf, prog, density=1.0, flute_mel=[mel_a, mel_b], strings_on=True, brightness=1.1)
for ph in range(0, nf, 4):
    for x in prog[0][1:]: T.add(t3 + ph * BAR, choir(note_hz(nn(x) + 12), min(4, nf - ph) * BAR * 0.95, 0.6), gain=0.07)
# ending: G chord ring-out
tend = SEC["end"]
for x in ['G2','D3','G3','B3','D4','G4']: T.add(tend, pluck(note_hz(nn(x)), 4, 0.8), gain=0.35); T.add(tend, strings(note_hz(nn(x)), 4, 0.5, 1500), gain=0.12)
T.add(tend + 0.2, flute(note_hz(nn('G5')), 3.5, 0.8), gain=0.3)
T.add(tend, frame_drum(1.0), gain=0.6)
write(T, '/home/claude/work/music/artisan.wav')
print('done')
