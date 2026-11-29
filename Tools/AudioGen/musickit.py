"""Dramon 칩튠 작곡·렌더링 도구 (numpy + ffmpeg).

- 음 이름: nm("C#5") → MIDI 번호, hz(m) → 주파수
- 악기(모두 직접 합성, 외부 샘플·사운드폰트 없음):
  pulse(사각파·칩튠 리드), tri(삼각파 베이스), harp(하프·뜯는 현), pizz(피치카토), marimba,
  flute, brass(금관), strings(현악 패드), choir(가사 없는 '아' 합창 패드), bell, glock, musicbox
- 타악기: kick, snare, hat, tom, crash, taiko, shaker
- Song: 박자·마디 기준으로 음을 배치 → render()로 스테레오 믹스(리버브 포함)
  loop=True면 끝에서 넘친 꼬리(울림)를 맨 앞에 겹쳐서 이음새 없이 반복되게 만듦
- master(): 체감 크기 맞춤 + 리미터(최대 -1 dBFS), save_ogg(): 스테레오 ogg 저장
"""
import subprocess
from collections import defaultdict

import numpy as np

SR = 44100
_NB = {"C": 0, "D": 2, "E": 4, "F": 5, "G": 7, "A": 9, "B": 11}


# ═════════════ 음 이름·화음 ═════════════
def _pc(s):
    n = _NB[s[0].upper()]
    i = 1
    while i < len(s) and s[i] in "#b":
        n += 1 if s[i] == "#" else -1
        i += 1
    return n % 12, s[i:]


def nm(s):
    """'C#5' → MIDI 번호 (C4 = 60)"""
    s = s.strip()
    n = _NB[s[0].upper()]
    i = 1
    while i < len(s) and s[i] in "#b":
        n += 1 if s[i] == "#" else -1
        i += 1
    return 12 * (int(s[i:]) + 1) + n


def hz(m):
    return 440.0 * 2.0 ** ((m - 69) / 12.0)


_Q = {
    "": [0, 4, 7], "m": [0, 3, 7], "7": [0, 4, 7, 10], "m7": [0, 3, 7, 10], "maj7": [0, 4, 7, 11],
    "sus2": [0, 2, 7], "sus4": [0, 5, 7], "dim": [0, 3, 6], "aug": [0, 4, 8], "add9": [0, 4, 7, 14],
    "madd9": [0, 3, 7, 14], "m9": [0, 3, 7, 10, 14], "7sus4": [0, 5, 7, 10], "6": [0, 4, 7, 9],
    "m6": [0, 3, 7, 9], "5": [0, 7], "m7b5": [0, 3, 6, 10], "maj9": [0, 4, 7, 11, 14],
}


def parse_chord(sym):
    sym = sym.strip()
    bass = None
    if "/" in sym:
        sym, b = sym.split("/")
        bass = _pc(b)[0]
    root, q = _pc(sym)
    return root, _Q[q], (root if bass is None else bass)


def chord_tones(sym, lo, n=None):
    """lo(MIDI) 위로 화음 구성음을 아래부터 n개 (기본: 구성음 수)"""
    r, ints, _ = parse_chord(sym)
    pcs = sorted(set((r + i) % 12 for i in ints))
    n = n or len(pcs)
    out, m = [], lo
    while len(out) < n:
        if m % 12 in pcs:
            out.append(m)
        m += 1
    return out


def bass_note(sym, lo):
    """lo 이상에서 가장 낮은 베이스 음 (슬래시 화음이면 / 뒤 음)"""
    _, _, b = parse_chord(sym)
    m = lo
    while m % 12 != b:
        m += 1
    return m


def root_of(sym):
    return parse_chord(sym)[0]


# ═════════════ 엔벨로프·오실레이터 ═════════════
def adsr(gate, a=0.005, d=0.1, s=0.7, r=0.1):
    """gate초 동안 누르고 r초 동안 사라지는 엔벨로프"""
    n_g = max(1, int(gate * SR))
    n_r = max(1, int(r * SR))
    t = np.arange(n_g + n_r) / SR
    a = max(a, 1e-4)
    e = np.where(t < a, t / a, s + (1 - s) * np.exp(-(t - a) / max(d, 1e-4)))
    g_val = e[n_g - 1]
    rel = t >= gate
    e[rel] = g_val * np.exp(-(t[rel] - gate) / max(r / 4.0, 1e-4))
    k = min(64, len(e))
    e[-k:] *= np.linspace(1, 0, k)
    return e


def _phase(f):
    return np.cumsum(f / SR) % 1.0


def _blep(t, dt):
    y = np.zeros_like(t)
    m = t < dt
    x = t[m] / dt[m]
    y[m] = x + x - x * x - 1
    m = t > 1 - dt
    x = (t[m] - 1) / dt[m]
    y[m] = x * x + x + x + 1
    return y


def osc_pulse(f, duty=0.5):
    t = _phase(f)
    dt = f / SR
    y = np.where(t < duty, 1.0, -1.0)
    y += _blep(t, dt)
    y -= _blep((t - duty) % 1.0, dt)
    return y - (2 * duty - 1)


def osc_saw(f):
    t = _phase(f)
    return 2 * t - 1 - _blep(t, f / SR)


def osc_tri(f, steps=0):
    t = _phase(f)
    y = 4 * np.abs(t - 0.5) - 1
    if steps:
        y = np.round((y + 1) * (steps / 2)) / (steps / 2) - 1
    return y


def _vib(n, f0, depth=0.0, rate=5.5, delay=0.25, ramp=0.25, phase=0.0):
    t = np.arange(n) / SR
    f = np.full(n, f0, dtype=np.float64)
    if depth > 0:
        dep = depth * np.clip((t - delay) / ramp, 0, 1)
        f *= 2 ** (dep * np.sin(2 * np.pi * rate * t + phase) / 12)
    return f


def _additive(f0, n, partials, inharm=0.0):
    """partials: [(배수, 크기, 감쇠/초)]"""
    t = np.arange(n) / SR
    y = np.zeros(n)
    for mult, amp, dec in partials:
        fr = f0 * mult * (1 + inharm * mult * mult)
        if fr >= SR * 0.45:
            continue
        y += amp * np.sin(2 * np.pi * fr * t) * np.exp(-t * dec)
    return y


_NOISE = np.random.default_rng(1234).standard_normal(SR * 4)


def _noise(n, seed=0):
    off = (seed * 7919) % (len(_NOISE) - n - 1) if n < len(_NOISE) - 1 else 0
    if n >= len(_NOISE) - 1:
        return np.random.default_rng(seed).standard_normal(n)
    return _NOISE[off:off + n].copy()


def _smooth(x, k):
    if k <= 1:
        return x
    return np.convolve(x, np.ones(k) / k, mode="same")


# ═════════════ 악기 ═════════════
def pulse(m, dur, duty=0.5, a=0.004, d=0.12, s=0.6, r=0.05, vib=0.0, vib_rate=5.5, vib_delay=0.2):
    e = adsr(dur, a, d, s, r)
    f = _vib(len(e), hz(m), vib, vib_rate, vib_delay)
    return 0.3 * osc_pulse(f, duty) * e


def tri(m, dur, a=0.003, d=0.2, s=0.85, r=0.04, steps=16):
    e = adsr(dur, a, d, s, r)
    return 0.8 * osc_tri(np.full(len(e), hz(m)), steps) * e


def harp(m, dur, decay=1.1, ring=1.6, bright=1.0):
    f0 = hz(m)
    n = int((max(dur, 0.05) + ring) * SR)
    k_max = int(min(20, 14000 / f0))
    sc = (f0 / 220.0) ** 0.35
    parts = [(k, (1.0 / k ** 1.5) * (bright if k > 3 else 1.0), decay * sc * (1 + 0.55 * (k - 1))) for k in range(1, k_max + 1)]
    y = _additive(f0, n, parts, inharm=0.00015)
    y *= np.minimum(1, np.arange(n) / (0.002 * SR))
    y[-256:] *= np.linspace(1, 0, 256)
    return 0.55 * y


def pizz(m, dur):
    return harp(m, dur, decay=5.5, ring=0.5, bright=0.8)


def marimba(m, dur, ring=0.9):
    f0 = hz(m)
    n = int((max(dur, 0.05) + ring) * SR)
    sc = (f0 / 300.0) ** 0.4
    y = _additive(f0, n, [(1, 1.0, 3.5 * sc), (3.93, 0.32, 11 * sc), (9.2, 0.07, 28 * sc)])
    y *= np.minimum(1, np.arange(n) / (0.0015 * SR))
    y[-256:] *= np.linspace(1, 0, 256)
    return 0.6 * y


def flute(m, dur, a=0.06, r=0.14, vib=0.16, breath=0.035):
    e = adsr(dur, a, 0.25, 0.82, r)
    n = len(e)
    f = _vib(n, hz(m), vib, 5.0, 0.3, 0.3)
    ph = np.cumsum(f / SR) * 2 * np.pi
    y = np.sin(ph) + 0.22 * np.sin(2 * ph) + 0.07 * np.sin(3 * ph) + 0.025 * np.sin(4 * ph)
    nz = _smooth(np.diff(_noise(n + 1, m), prepend=0)[:n], 3)
    y = y + breath * nz * (0.6 + 0.4 * e)
    return 0.42 * y * e


def brass(m, dur, a=0.05, r=0.14, bright=0.72, s=0.78):
    e = adsr(dur, a, 0.25, s, r)
    n = len(e)
    f0 = hz(m)
    f = _vib(n, f0, 0.07, 5.2, 0.35, 0.3)
    ph = np.cumsum(f / SR) * 2 * np.pi
    k_max = int(min(18, 12000 / f0))
    b = 0.25 + bright * np.minimum(e * 1.15, 1.0)
    y = np.zeros(n)
    bk = np.ones(n)
    for k in range(1, k_max + 1):
        y += (1.0 / k) * bk * np.sin(k * ph)
        bk = bk * b
    return 0.36 * y * e


def strings(m, dur, a=0.35, r=0.6, s=0.9):
    e = adsr(dur, a, 0.4, s, r)
    n = len(e)
    y = np.zeros(n)
    for i, c in enumerate((-9, 0, 8)):
        f = _vib(n, hz(m) * 2 ** (c / 1200), 0.05, 4.8 + 0.4 * i, 0.3, 0.4, phase=i * 2.1)
        y += osc_saw(f)
    return 0.12 * y * e


_VOWEL = {"a": [(720, 1.0, 120), (1180, 0.55, 140), (2600, 0.2, 220)],
          "o": [(460, 1.0, 100), (820, 0.45, 120), (2700, 0.08, 220)]}


def choir(m, dur, a=0.55, r=1.0, vowel="a"):
    e = adsr(dur, a, 0.5, 0.92, r)
    n = len(e)
    f0 = hz(m)
    k_max = int(min(50, 4800 / f0))
    y = np.zeros(n)
    for i, c in enumerate((-7, 0, 6)):
        f = _vib(n, f0 * 2 ** (c / 1200), 0.09, 4.6 + 0.5 * i, 0.15, 0.4, phase=i * 1.7)
        ph = np.cumsum(f / SR) * 2 * np.pi
        for k in range(1, k_max + 1):
            amp = sum(g * np.exp(-((k * f0 - F) / bw) ** 2) for F, g, bw in _VOWEL[vowel]) + 0.015 / k
            if amp < 0.004:
                continue
            y += amp * np.sin(k * ph)
    return 0.16 * y * e


def bell(m, dur, ring=2.2, decay=1.6):
    f0 = hz(m)
    n = int((max(dur, 0.05) + ring) * SR)
    y = _additive(f0, n, [(1, 1.0, decay), (2.0, 0.45, decay * 1.5), (2.76, 0.3, decay * 2.2),
                          (5.4, 0.14, decay * 3.4), (8.93, 0.05, decay * 5)])
    y *= np.minimum(1, np.arange(n) / (0.001 * SR))
    y[-256:] *= np.linspace(1, 0, 256)
    return 0.38 * y


def glock(m, dur, ring=1.2):
    f0 = hz(m)
    n = int((max(dur, 0.05) + ring) * SR)
    y = _additive(f0, n, [(1, 1.0, 3.2), (2.76, 0.28, 8), (5.4, 0.1, 16)])
    y *= np.minimum(1, np.arange(n) / (0.0008 * SR))
    y[-256:] *= np.linspace(1, 0, 256)
    return 0.4 * y


def musicbox(m, dur, ring=1.4):
    f0 = hz(m)
    n = int((max(dur, 0.05) + ring) * SR)
    y = _additive(f0, n, [(1, 1.0, 2.6), (2.0, 0.18, 4.5), (4.07, 0.16, 9), (6.3, 0.05, 15)])
    y *= np.minimum(1, np.arange(n) / (0.0008 * SR))
    y[-256:] *= np.linspace(1, 0, 256)
    return 0.42 * y


# ═════════════ 타악기 (한 번 만들어 두고 여러 번 사용) ═════════════
def kick(f0=150.0, f1=45.0, decay=0.32, click=0.25, seed=1):
    n = int((decay * 2.2) * SR)
    t = np.arange(n) / SR
    f = f1 + (f0 - f1) * np.exp(-t * 28)
    y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / decay * 2.2)
    nz = _noise(n, seed) * np.exp(-t * 180) * click
    y = y + _smooth(nz, 2)
    y *= np.minimum(1, t / 0.0008)
    return (0.9 * y / np.max(np.abs(y))).astype(np.float32)


def snare(tone=185.0, nd=0.13, td=0.07, seed=2, bright=1.0):
    n = int(0.4 * SR)
    t = np.arange(n) / SR
    nz = _noise(n, seed)
    nz = np.diff(_smooth(nz, 2), prepend=0) * bright + _smooth(nz, 4) * (1 - 0.5 * bright)
    y = nz * np.exp(-t / nd * 2.3) * 0.8 + np.sin(2 * np.pi * tone * t) * np.exp(-t / td * 2.3) * 0.6
    y *= np.minimum(1, t / 0.0006)
    return (0.8 * y / np.max(np.abs(y))).astype(np.float32)


def hat(open_=False, seed=3):
    d = 0.16 if open_ else 0.035
    n = int((d * 3) * SR)
    t = np.arange(n) / SR
    nz = np.diff(np.diff(_noise(n + 2, seed)))
    y = nz * np.exp(-t / d * 2.3)
    y *= np.minimum(1, t / 0.0005)
    return (0.5 * y / np.max(np.abs(y))).astype(np.float32)


def shaker(seed=4):
    n = int(0.09 * SR)
    t = np.arange(n) / SR
    nz = np.diff(_noise(n + 1, seed))
    env = np.minimum(1, t / 0.012) * np.exp(-np.maximum(0, t - 0.012) / 0.025)
    y = nz * env
    return (0.35 * y / np.max(np.abs(y))).astype(np.float32)


def tom(f0=180.0, decay=0.25, seed=5):
    n = int(decay * 2.5 * SR)
    t = np.arange(n) / SR
    f = f0 * (0.7 + 0.3 * np.exp(-t * 18))
    y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / decay * 2.3)
    y += _smooth(_noise(n, seed), 3) * np.exp(-t * 60) * 0.25
    y *= np.minimum(1, t / 0.0008)
    return (0.8 * y / np.max(np.abs(y))).astype(np.float32)


def crash(decay=1.4, seed=6):
    n = int(decay * 2 * SR)
    t = np.arange(n) / SR
    nz = np.diff(_noise(n + 1, seed)) + 0.3 * _smooth(_noise(n, seed + 1), 2)
    y = nz * np.exp(-t / decay * 2.3)
    y *= np.minimum(1, t / 0.001)
    return (0.45 * y / np.max(np.abs(y))).astype(np.float32)


def taiko(f0=95.0, decay=0.55, seed=7):
    n = int(decay * 2.4 * SR)
    t = np.arange(n) / SR
    f = f0 * (0.75 + 0.25 * np.exp(-t * 12))
    y = np.sin(2 * np.pi * np.cumsum(f) / SR) * np.exp(-t / decay * 2.3)
    y += 0.5 * np.sin(2 * np.pi * np.cumsum(f * 1.6) / SR) * np.exp(-t / decay * 4)
    y += _smooth(_noise(n, seed), 6) * np.exp(-t * 35) * 0.5
    y *= np.minimum(1, t / 0.001)
    return (0.9 * y / np.max(np.abs(y))).astype(np.float32)


# ═════════════ 곡 ═════════════
class Song:
    def __init__(self, bpm, bars, bpb=4, tail=5.0, seed=1, rt60=1.8, rev_lp=5200):
        self.bpm, self.bars, self.bpb = bpm, bars, bpb
        self.spb = 60.0 / bpm
        self.tail = tail
        self.ev = defaultdict(list)
        self.cfg = {}
        self.cache = {}
        self.rng = np.random.default_rng(seed)
        self.rt60, self.rev_lp, self.seed = rt60, rev_lp, seed

    @property
    def length(self):
        return self.bars * self.bpb * self.spb

    def bus(self, name, gain=1.0, pan=0.0, rev=0.2, af=None):
        self.cfg[name] = dict(gain=gain, pan=pan, rev=rev, af=af)

    def b(self, bar, beat=0.0):
        """마디(1부터)·박 → 곡 처음부터 센 박"""
        return (bar - 1) * self.bpb + beat

    def note(self, bus, inst, m, beat, beats, vel=1.0, gate=0.95, **kw):
        dur = max(0.02, beats * gate * self.spb)
        key = (inst.__name__, int(m), round(dur, 3), tuple(sorted(kw.items())))
        sig = self.cache.get(key)
        if sig is None:
            sig = inst(int(m), dur, **kw).astype(np.float32)
            self.cache[key] = sig
        v = vel * (1 + self.rng.uniform(-0.04, 0.04))
        self.ev[bus].append((int(round(beat * self.spb * SR)), sig, v))

    def hit(self, bus, sig, beat, vel=1.0):
        v = vel * (1 + self.rng.uniform(-0.05, 0.05))
        self.ev[bus].append((int(round(beat * self.spb * SR)), sig, v))

    def render(self, loop=True):
        n = int(round(self.length * SR))
        total = n + int(self.tail * SR)
        dry = np.zeros((2, total))
        wet_in = np.zeros((2, total))
        for name, evs in self.ev.items():
            c = self.cfg.get(name, dict(gain=1.0, pan=0.0, rev=0.2, af=None))
            buf = np.zeros(total, dtype=np.float32)
            for s, sig, v in evs:
                if s >= total or s < 0:
                    continue
                e = min(total, s + len(sig))
                buf[s:e] += sig[: e - s] * v
            if c["af"]:
                buf = ff_mono(buf, c["af"])[:total]
            th = (c["pan"] + 1) * np.pi / 4
            gl, gr = np.sqrt(2) * np.cos(th), np.sqrt(2) * np.sin(th)
            dry[0] += buf * gl * c["gain"]
            dry[1] += buf * gr * c["gain"]
            wet_in[0] += buf * gl * c["gain"] * c["rev"]
            wet_in[1] += buf * gr * c["gain"] * c["rev"]
        irl = make_ir(self.rt60, self.seed * 2 + 1, self.rev_lp)
        irr = make_ir(self.rt60, self.seed * 2 + 2, self.rev_lp)
        mix = dry.copy()
        mix[0] += fftconv(wet_in[0], irl)[:total]
        mix[1] += fftconv(wet_in[1], irr)[:total]
        if loop:
            mix[:, : total - n] += mix[:, n:total]
            mix = mix[:, :n]
        return mix


def make_ir(rt60=1.8, seed=1, lp=5000.0, pre=0.012):
    n = int((rt60 * 1.15 + pre) * SR)
    t = np.arange(n) / SR
    x = np.random.default_rng(seed).standard_normal(n)
    X = np.fft.rfft(x)
    fr = np.fft.rfftfreq(n, 1 / SR)
    X *= 1.0 / (1.0 + (fr / lp) ** 2) * (fr > 120)
    x = np.fft.irfft(X, n)
    env = 10 ** (-3 * t / rt60)
    env[t < pre] = 0
    ir = x * env
    return ir / np.sqrt(np.sum(ir ** 2))


def fftconv(x, h):
    n = len(x) + len(h) - 1
    nf = 1 << int(np.ceil(np.log2(n)))
    return np.fft.irfft(np.fft.rfft(x, nf) * np.fft.rfft(h, nf), nf)[:n]


# ═════════════ ffmpeg 필터·다듬기·저장 ═════════════
def _ff(x, af, ch):
    cmd = ["ffmpeg", "-v", "error", "-f", "f32le", "-ar", str(SR), "-ac", str(ch), "-i", "pipe:0",
           "-af", af, "-f", "f32le", "-ar", str(SR), "-ac", str(ch), "pipe:1"]
    out = subprocess.run(cmd, input=np.ascontiguousarray(x, dtype=np.float32).tobytes(),
                         capture_output=True, check=True).stdout
    return np.frombuffer(out, dtype=np.float32).copy()


def ff_mono(x, af):
    return _ff(x, af, 1)


def ff_stereo(st, af):
    y = _ff(st.T.reshape(-1), af, 2)
    return y.reshape(-1, 2).T.astype(np.float64)


KW = "highpass=f=60:poles=2,highshelf=f=1500:g=4"


def loudness(st):
    """체감 크기(dB): 귀 감도 보정 후, 소리 나는 부분(큰 쪽 70%)의 RMS"""
    mono = (st[0] + st[1]) * 0.5
    k = ff_mono(mono, KW)
    win = int(0.4 * SR)
    nfr = len(k) // win
    if nfr == 0:
        return 20 * np.log10(np.sqrt(np.mean(k ** 2)) + 1e-12)
    r = np.sqrt(np.mean(k[: nfr * win].reshape(nfr, win) ** 2, axis=1))
    top = np.sort(r)[::-1][: max(1, int(nfr * 0.7))]
    return 20 * np.log10(np.sqrt(np.mean(top ** 2)) + 1e-12)


def _limit_gain(peak, ceil, release=0.12, look=0.003):
    need = np.minimum(1.0, ceil / np.maximum(peak, 1e-9))
    w = int(look * SR)
    if w > 1:
        from numpy.lib.stride_tricks import sliding_window_view
        need = sliding_window_view(np.pad(need, (0, w), constant_values=1.0), w + 1).min(axis=1)[: len(peak)]
    # 빠른 계산: 줄여야 하는 곳만 따라가는 단순 릴리스
    k = float(np.exp(-1.0 / (release * SR)))
    g = np.empty_like(need)
    cur = 1.0
    idx = np.nonzero(need < 1.0)[0]
    if len(idx) == 0:
        return np.ones_like(need)
    last = 0
    for i in idx:
        if i > last:
            # need==1 구간: 지수적으로 1로 돌아감
            span = np.arange(1, i - last + 1)
            seg = 1 - (1 - cur) * k ** span
            g[last:i] = seg
            cur = seg[-1]
        v = need[i]
        cur = v if v < cur else v + (cur - v) * k
        g[i] = cur
        last = i + 1
    if last < len(g):
        span = np.arange(1, len(g) - last + 1)
        g[last:] = 1 - (1 - cur) * k ** span
    return g


def master(st, target=-20.0, peak_db=-1.0, loop=True, hp=30, fade_out=0.0):
    """체감 크기 맞춤 → 리미터(-1 dBFS). loop면 끝부분을 앞에 붙여 리미터 상태가 이음새에서 이어지게 함"""
    st = ff_stereo(st, f"highpass=f={hp}:poles=2")[:, : st.shape[1]]
    st = st * 10 ** ((target - loudness(st)) / 20)
    ceil = 10 ** ((peak_db - 0.15) / 20)
    pre = int(2.0 * SR) if loop else 0
    work = np.concatenate([st[:, -pre:], st], axis=1) if pre else st
    g = _limit_gain(np.max(np.abs(work), axis=0), ceil)
    work = work * g
    st = work[:, pre:] if pre else work
    if fade_out > 0:
        k = int(fade_out * SR)
        st[:, -k:] *= np.linspace(1, 0, k) ** 1.5
    pk = np.max(np.abs(st))
    lim = 10 ** (peak_db / 20)
    if pk > lim:
        st *= lim / pk * 0.999
    return st


def trim_end(st, thresh_db=-60.0):
    a = np.max(np.abs(st), axis=0)
    thr = np.max(a) * 10 ** (thresh_db / 20)
    idx = np.nonzero(a > thr)[0]
    return st[:, : idx[-1] + int(0.05 * SR)] if len(idx) else st


def save_ogg(path, st, q=6):
    cmd = ["ffmpeg", "-v", "error", "-y", "-f", "f32le", "-ar", str(SR), "-ac", "2", "-i", "pipe:0",
           "-c:a", "libvorbis", "-q:a", str(q), str(path)]
    subprocess.run(cmd, input=np.ascontiguousarray(st.T, dtype=np.float32).tobytes(), check=True)


def save_wav(path, st):
    import wave
    pcm = (np.clip(st.T, -1, 1) * 32767).astype("<i2")
    with wave.open(str(path), "wb") as w:
        w.setnchannels(2)
        w.setsampwidth(2)
        w.setframerate(SR)
        w.writeframes(pcm.tobytes())


# ═════════════ 배치 도우미 ═════════════
def _beats(tok):
    if "/" in tok:
        a, b = tok.split("/")
        return float(a) / float(b)
    return float(tok)


def melody(song, bus, inst, bar, text, vel=1.0, gate=0.92, oct=0, accent=1.08, **kw):
    """'E5:1 D5:0.5 r:0.5 ...' 를 bar 마디부터 차례로 배치. 끝난 박을 돌려줌"""
    b = song.b(bar)
    for tok in text.split():
        n, d = tok.split(":")
        d = _beats(d)
        if n != "r":
            v = vel * (accent if abs(b % song.bpb) < 1e-6 else 1.0)
            song.note(bus, inst, nm(n) + 12 * oct, b, d, v, gate, **kw)
        b += d
    return b


def expand(song, bar, prog):
    """마디별 화음 목록 → [(시작 박, 길이 박, 화음)]  ('Am,F' 는 한 마디를 반씩)"""
    out = []
    b = song.b(bar)
    for item in prog:
        parts = item.split(",")
        ln = song.bpb / len(parts)
        for p in parts:
            out.append((b, ln, p.strip()))
            b += ln
    return out


def pad(song, bus, inst, bar, prog, lo, vel=1.0, gate=1.0, **kw):
    for b, ln, sym in expand(song, bar, prog):
        for m in chord_tones(sym, lo):
            song.note(bus, inst, m, b, ln, vel, gate, **kw)


def arp(song, bus, inst, bar, prog, pattern, step, lo, n=6, vel=1.0, gate=0.8, accent=1.15, **kw):
    for b, ln, sym in expand(song, bar, prog):
        tones = chord_tones(sym, lo, n)
        t, k = b, 0
        while t < b + ln - 1e-6:
            v = vel * (accent if abs(t % song.bpb) < 1e-6 else 1.0)
            song.note(bus, inst, tones[pattern[k % len(pattern)] % len(tones)], t, step, v, gate, **kw)
            t += step
            k += 1


_DEG = {"R": 0, "5": 7, "8": 12, "3": None, "b7": 10, "4": 5, "-5": -5}


def bassline(song, bus, inst, bar, prog, pattern, lo, vel=1.0, gate=0.85, **kw):
    """pattern: [(화음 안 시작 박, 길이 박, 'R'|'5'|'8'|'3'|'b7'|'-5')] — 화음 길이보다 뒤의 음은 무시"""
    for b, ln, sym in expand(song, bar, prog):
        base = bass_note(sym, lo)
        r, ints, _ = parse_chord(sym)
        for off, d, deg in pattern:
            if off >= ln - 1e-6:
                continue
            if deg == "3":
                iv = ints[1] if len(ints) > 1 else 4
                m = base + ((r + iv - base) % 12)
            else:
                m = base + _DEG[deg] if deg != "5" else base + ((r + 7 - base) % 12)
            song.note(bus, inst, m, b + off, min(d, ln - off), vel, gate, **kw)


def drums(song, bus, sig, bar, bars, pattern, vel=1.0):
    """pattern: 한 마디 16칸 문자열 ('x' 세게, 'o' 약하게, '.' 쉼). bars 마디 반복"""
    steps = len(pattern)
    step = song.bpb / steps
    for i in range(bars):
        for k, ch in enumerate(pattern):
            if ch == ".":
                continue
            v = vel * (1.0 if ch == "x" else 0.55 if ch == "o" else 0.3)
            song.hit(bus, sig, song.b(bar + i, k * step), v)


def stabs(song, bus, inst, bar, prog, offs, beats, lo, vel=1.0, gate=0.9, **kw):
    """화음을 정해진 박(offs)마다 짧게 치기"""
    for b, ln, sym in expand(song, bar, prog):
        for off in offs:
            if off >= ln - 1e-6:
                continue
            for m in chord_tones(sym, lo):
                song.note(bus, inst, m, b + off, beats, vel, gate, **kw)


def phrase(song, bus, inst, bar, bars, **kw):
    """마디마다 한 줄씩 쓴 선율. 각 줄 길이가 한 마디와 맞는지 확인"""
    for i, txt in enumerate(bars):
        if not txt:
            continue
        end = melody(song, bus, inst, bar + i, txt, **kw)
        got = end - song.b(bar + i)
        assert abs(got - song.bpb) < 1e-6, f"{bar + i}마디 길이 {got}박: {txt}"
