# Ashen Hollow trailer music: a small offline synth (numpy). Two cues: "adventure" (epic, D minor) and "artisan" (warm folk, G major).
import numpy as np, sys, wave
SR = 44100
rng = np.random.default_rng(7)
def note_hz(n): return 440.0 * 2 ** ((n - 69) / 12)
NAMES = {'C':0,'D':2,'E':4,'F':5,'G':7,'A':9,'B':11}
def nn(s):  # "D3", "Bb2", "F#4"
    p = NAMES[s[0]]; i = 1
    if s[i] in '#b': p += 1 if s[i] == '#' else -1; i += 1
    return 12 * (int(s[i:]) + 1) + p
def env(n, a, d, s, r, sus_len):
    a, d, r = int(a*SR), int(d*SR), int(r*SR); L = max(n, 1)
    e = np.ones(L) * s
    e[:min(a, L)] = np.linspace(0, 1, min(a, L), endpoint=False)
    if a < L: e[a:min(a+d, L)] = np.linspace(1, s, min(a+d, L) - a, endpoint=False)
    rs = int(sus_len*SR)
    if rs < L: e[rs:] = s * np.exp(-np.arange(L - rs) / max(r, 1) * 5)
    return e
def lowpass(x, cut):
    X = np.fft.rfft(x); f = np.fft.rfftfreq(len(x), 1/SR); X *= 1 / (1 + (f / cut) ** 4); return np.fft.irfft(X, len(x))
def saw(f, t, voices=5, det=0.12):
    out = np.zeros_like(t)
    for v in range(voices):
        ff = f * 2 ** ((v - (voices-1)/2) * det / 12); ph = rng.random()
        out += 2 * ((ff * t + ph) % 1) - 1
    return out / voices
class Track:
    def __init__(self, secs): self.L = int(secs * SR); self.l = np.zeros(self.L); self.r = np.zeros(self.L)
    def add(self, t0, sig, pan=0.0, gain=1.0):
        i = int(t0 * SR); j = min(self.L, i + len(sig)); 
        if i >= self.L: return
        s = sig[:j-i] * gain
        self.l[i:j] += s * np.sqrt(0.5 * (1 - pan)); self.r[i:j] += s * np.sqrt(0.5 * (1 + pan))
# ---- instruments ----
def strings(f, dur, vel=1.0, bright=2500):
    n = int((dur + 1.2) * SR); t = np.arange(n) / SR
    vib = 1 + 0.004 * np.sin(2 * np.pi * 5.2 * t) * np.clip(t / 0.6, 0, 1)
    x = saw(f * vib, t, 7, 0.18); x = lowpass(x, bright)
    return x * env(n, 0.35, 0.3, 0.85, 1.0, dur) * vel
def pad(f, dur, vel=1.0):
    n = int((dur + 2.0) * SR); t = np.arange(n) / SR
    x = sum(np.sin(2*np.pi*f*k*t + rng.random()*6) / k**1.6 for k in range(1, 7)) + 0.4*saw(f, t, 5, 0.25)
    x = lowpass(x, 1600); return x * env(n, 1.2, 0.5, 0.8, 1.8, dur) * vel
def choir(f, dur, vel=1.0):
    n = int((dur + 1.5) * SR); t = np.arange(n) / SR
    x = saw(f * (1 + 0.006*np.sin(2*np.pi*4.6*t)), t, 9, 0.3)
    # vowel "ah" formants
    X = np.fft.rfft(x); fr = np.fft.rfftfreq(n, 1/SR)
    H = sum(a / (1 + ((fr - fc) / bw) ** 2) for fc, bw, a in [(800, 120, 1.0), (1150, 140, 0.6), (2900, 220, 0.25)])
    x = np.fft.irfft(X * (H + 0.02), n); x /= (np.abs(x).max() + 1e-9)
    return x * env(n, 0.6, 0.4, 0.8, 1.2, dur) * vel
def brass(f, dur, vel=1.0):
    n = int((dur + 0.6) * SR); t = np.arange(n) / SR
    e = env(n, 0.06, 0.2, 0.75, 0.4, dur)
    x = saw(f, t, 4, 0.08); x = lowpass(x * (0.4 + 0.6 * e), 900 + 2600 * vel)
    return x * e * vel
def pluck(f, dur, vel=1.0):  # a lute/harp pluck: decaying harmonics, the high ones dying first
    n = int((dur + 1.6) * SR); t = np.arange(n) / SR; x = np.zeros(n)
    for k in range(1, 12):
        if f * k > 9000: break
        x += np.sin(2*np.pi*f*k*t*(1 + 0.0004*k*k) + rng.random()) * np.exp(-t * (1.6 + 0.9 * k)) / k ** 1.1
    x += 0.15 * lowpass(rng.standard_normal(n), 4000) * np.exp(-t * 60)
    return x * vel
def flute(f, dur, vel=1.0):
    n = int((dur + 0.5) * SR); t = np.arange(n) / SR
    vib = 1 + 0.005 * np.sin(2*np.pi*5.5*t) * np.clip((t - 0.3) / 0.5, 0, 1)
    x = np.sin(2*np.pi*f*vib*t) + 0.25*np.sin(4*np.pi*f*vib*t) + 0.08*np.sin(6*np.pi*f*vib*t)
    x += 0.04 * lowpass(rng.standard_normal(n), 3000)
    return x * env(n, 0.08, 0.1, 0.85, 0.25, dur) * vel
def taiko(vel=1.0, pitch=55):
    n = int(1.6 * SR); t = np.arange(n) / SR
    f = pitch * (1 + 1.4 * np.exp(-t * 18))
    x = np.sin(2*np.pi*np.cumsum(f)/SR) * np.exp(-t * 4.5) + 0.35 * lowpass(rng.standard_normal(n), 900) * np.exp(-t * 22)
    return x * vel
def snare_roll(dur, vel=1.0):
    n = int(dur * SR); t = np.arange(n) / SR
    x = lowpass(rng.standard_normal(n), 6000) * (0.5 + 0.5 * np.sin(2*np.pi*14*t) ** 2)
    return x * (t / dur) ** 2 * vel
def hit(vel=1.0):  # cymbal-ish swell/crash
    n = int(3.0 * SR); t = np.arange(n) / SR
    x = rng.standard_normal(n); X = np.fft.rfft(x); fr = np.fft.rfftfreq(n, 1/SR); X *= (fr > 3000); x = np.fft.irfft(X, n)
    return x * np.exp(-t * 1.6) * vel * 0.5
def shaker(vel=1.0):
    n = int(0.12 * SR); t = np.arange(n) / SR; x = rng.standard_normal(n); X = np.fft.rfft(x); fr = np.fft.rfftfreq(n, 1/SR); X *= (fr > 5000); return np.fft.irfft(X, n) * np.exp(-t*40) * vel
def frame_drum(vel=1.0):
    n = int(0.5 * SR); t = np.arange(n) / SR; f = 110 * (1 + 0.6*np.exp(-t*30))
    return (np.sin(2*np.pi*np.cumsum(f)/SR) * np.exp(-t*9) + 0.3*lowpass(rng.standard_normal(n), 2500)*np.exp(-t*30)) * vel
def reverb(x, secs=2.8, wet=0.32):
    n = int(secs * SR); t = np.arange(n) / SR
    ir = rng.standard_normal(n) * np.exp(-t * 6.9 / secs); ir = lowpass(ir, 5000); ir[0] = 0
    L = len(x) + n; N = 1 << (L - 1).bit_length()
    y = np.fft.irfft(np.fft.rfft(x, N) * np.fft.rfft(ir, N), N)[:len(x)]
    y /= (np.abs(ir).sum() ** 0.5 * 6); return x * (1 - wet) + y * wet * 3
def write(tr, path):
    l, r = reverb(tr.l), reverb(tr.r)
    m = max(np.abs(l).max(), np.abs(r).max()) + 1e-9; l, r = l / m * 0.89, r / m * 0.89
    # soft clip a touch for glue
    l, r = np.tanh(l * 1.2) / np.tanh(1.2), np.tanh(r * 1.2) / np.tanh(1.2)
    fade = int(2.5 * SR); l[-fade:] *= np.linspace(1, 0, fade); r[-fade:] *= np.linspace(1, 0, fade)
    st = np.stack([l, r], 1); st = (st * 32767).astype(np.int16)
    with wave.open(path, 'wb') as w: w.setnchannels(2); w.setsampwidth(2); w.setframerate(SR); w.writeframes(st.tobytes())
