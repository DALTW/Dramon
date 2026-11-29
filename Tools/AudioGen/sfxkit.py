"""효과음 가공·합성 도구 모음 (sfx_recipes.py에서 사용).

- 원본 찾기: _AudioRaw/src 안의 파일을 이름만으로 찾음 (L("swish-9.wav"))
- L(): 원본을 읽고 앞뒤 무음을 자른 뒤 체감 크기를 -20 dB로 맞춤 → 레시피의 gain(dB)은 레이어끼리의 상대 크기
- ff(): 만든 소리에 ffmpeg 필터(피치·필터·에코·플랜저 등)를 적용
- P(r): 피치(속도 함께) 바꾸는 필터 문자열. r=0.8 이면 낮고 느리게
- 합성: sparkle(반짝임), bell(종), rumble(낮은 울림), thump(북·심장 박동), square_ding(레트로 띵)
- finish2(): 무음 자르기 → 길이 제한 → 페이드 → 체감 크기 맞추기 → 리미터로 최대 -1 dBFS
레시피가 쓴 원본과 합성 레이어는 자동으로 기록돼 CREDITS.md에 들어감.
"""
import os
import subprocess
import numpy as np
from numpy.lib.stride_tricks import sliding_window_view

from audiolib import SR, load, db, mix, trim_silence, fade, active_rms

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
RAW = os.path.join(ROOT, "_AudioRaw")
SRC = os.path.join(RAW, "src")

# ── 원본 파일 → 출처 id (sources.tsv) ─────────────────
ELEC = {"charge.wav", "chargestart.wav", "crackleelectricityloop.wav", "death_1.wav", "deathboom.wav",
        "groundhit.wav", "hit.wav", "killconfirmed.wav", "powerdown.wav", "powerup.wav", "recharge.wav",
        "shieldhit.wav", "shieldloop.wav", "snaploop.wav", "teleport_1.wav", "turbo.wav"}
DIRS = {
    "kenney_casino-audio": "A1", "kenney_rpg-audio": "A2", "kenney_impact-sounds": "A3",
    "kenney_interface-sounds": "A4", "kenney_digital-audio": "A5",
    "80-CC0-creature-SFX_0": "B1", "80-CC0-creature-sfx-2": "B2", "monster_sfx_pack": "B5",
    "swishes": "B6", "sfx_breaking_and_falling": "B8", "IceShatters_0": "B12",
}


def source_id(rel):
    top = rel.split("/")[0]
    if top in DIRS:
        return DIRS[top]
    n = os.path.basename(rel)
    if n == "monster_roar.wav":
        return "B3"
    if n.startswith(("monster-snarl", "monsters-snarls")):
        return "B4"
    if n.startswith("squish"):
        return "B7"
    if n.startswith("fire_sound_effect"):
        return "B9"
    if n.startswith("flame_0"):
        return "B10"
    if n == "freeze.wav":
        return "B11"
    if n == "glass_breaking.wav":
        return "B13"
    if n.startswith("cannon_miss"):
        return "B14"
    if n.startswith("wave_0"):
        return "B15"
    if n.startswith("bubbles-"):
        return "B16"
    if n.startswith("wind woosh"):
        return "B17"
    if n.startswith("rock_break"):
        return "B18"
    if n in ELEC:
        return "B19"
    raise KeyError(f"출처를 모르는 파일: {rel}")


def read_sources():
    rows = {}
    with open(os.path.join(RAW, "sources.tsv"), encoding="utf-8") as f:
        head = f.readline().rstrip("\n").split("\t")
        for line in f:
            if not line.strip():
                continue
            cols = line.rstrip("\n").split("\t")
            r = dict(zip(head, cols))
            rows[r["id"]] = r
    return rows


_INDEX = None


def find(name):
    global _INDEX
    if _INDEX is None:
        _INDEX = {}
        for dp, dns, fns in os.walk(SRC):
            dns[:] = [d for d in dns if d != "__MACOSX"]
            for fn in fns:
                if fn.startswith("._") or fn == "Preview.ogg":
                    continue
                rel = os.path.relpath(os.path.join(dp, fn), SRC).replace(os.sep, "/")
                _INDEX.setdefault(fn, rel)
    if name not in _INDEX:
        raise FileNotFoundError(name)
    return _INDEX[name]


# ── 레시피가 쓴 재료 기록 ─────────────────
USED = []      # [(file name, source id)]
SYNTH = []     # 합성 레이어 이름


def reset_usage():
    USED.clear()
    SYNTH.clear()


def L(name, af=None, start=None, end=None, trim=True, rms=-20.0):
    """원본 읽기: 무음 자르기 + 체감 크기 -20 dB (af는 ffmpeg 필터)"""
    rel = find(name)
    sid = source_id(rel)
    if (name, sid) not in USED:
        USED.append((name, sid))
    x = load(os.path.join(SRC, rel), af=af, start=start, end=end)
    if trim:
        x = trim_silence(x, thresh_db=-45)
    return norm(x, rms)


def norm(x, rms=-20.0):
    r = active_rms(x)
    if r <= 0:
        return x
    return (x * (10 ** ((rms - db(r)) / 20))).astype(np.float32)


def P(r):
    """피치·속도 함께 바꾸기 (r<1 낮고 느리게)"""
    return f"asetrate={int(round(SR * r))},aresample={SR}"


def ff(x, af):
    """만든 소리에 ffmpeg 필터 적용"""
    cmd = ["ffmpeg", "-v", "error", "-f", "f32le", "-ar", str(SR), "-ac", "1", "-i", "pipe:0",
           "-af", af, "-f", "f32le", "-ar", str(SR), "-ac", "1", "pipe:1"]
    out = subprocess.run(cmd, input=x.astype(np.float32).tobytes(), capture_output=True, check=True).stdout
    return np.frombuffer(out, dtype=np.float32).copy()


def cut(x, dur, fo=0.04):
    """dur초로 자르고 끝을 부드럽게"""
    n = int(dur * SR)
    if len(x) <= n:
        return x
    y = x[:n].copy()
    k = min(n, int(fo * SR))
    y[-k:] *= np.linspace(1, 0, k) ** 2
    return y


def seg_loud(x, dur):
    """가장 큰 dur초 구간"""
    n = int(dur * SR)
    if len(x) <= n:
        return x
    c = np.concatenate([[0.0], np.cumsum(x.astype(np.float64) ** 2)])
    e = c[n:] - c[:-n]
    i = int(np.argmax(e))
    return x[i:i + n].copy()


def env(x, pts):
    """구간별 크기: pts = [(초, 배율), ...]"""
    t = np.arange(len(x)) / SR
    ts, gs = zip(*pts)
    return (x * np.interp(t, ts, gs)).astype(np.float32)


def loop_to(x, dur):
    n = int(dur * SR)
    reps = int(np.ceil(n / max(len(x), 1)))
    return np.tile(x, reps)[:n]


# ── 합성 레이어 ─────────────────
def _note(name):
    if name not in SYNTH:
        SYNTH.append(name)


def sparkle(n=4, base=2093.0, ratio=1.26, gap=0.05, each=0.2, seed=3):
    """반짝임: 높은 사인 핑 여러 개가 올라가며 사라짐"""
    _note("반짝임(사인 핑)")
    rng = np.random.default_rng(seed)
    layers = []
    for i in range(n):
        f = base * (ratio ** i) * (1 + rng.uniform(-0.01, 0.01))
        t = np.arange(int(each * SR)) / SR
        y = np.sin(2 * np.pi * f * t) + 0.25 * np.sin(2 * np.pi * f * 2.01 * t)
        y *= np.exp(-t * 22) * np.minimum(1, t / 0.002)
        layers.append((y.astype(np.float32), i * gap, -i * 0.8))
    return norm(mix(layers))


def bell(freq=880.0, dur=0.8, decay=6.0):
    """종: 비조화 배음 + 지수 감쇠"""
    _note("종(배음 합성)")
    t = np.arange(int(dur * SR)) / SR
    y = np.zeros_like(t)
    for mult, amp, dk in [(1.0, 1.0, 1.0), (2.0, 0.45, 1.6), (2.76, 0.35, 2.2), (5.4, 0.15, 3.5), (8.93, 0.06, 5.0)]:
        y += amp * np.sin(2 * np.pi * freq * mult * t) * np.exp(-t * decay * dk)
    y *= np.minimum(1, t / 0.002)
    return norm(y.astype(np.float32))


def rumble(dur=1.0, fc=80, seed=7):
    """낮은 땅울림: 노이즈 → 저역 통과"""
    _note("땅울림(저역 노이즈)")
    rng = np.random.default_rng(seed)
    x = rng.uniform(-1, 1, int(dur * SR)).astype(np.float32)
    y = ff(x, f"lowpass=f={fc},lowpass=f={fc},lowpass=f={fc * 2}")
    return norm(y)


def thump(f0=95.0, f1=42.0, dur=0.22):
    """북·심장 박동: 내려가는 사인 + 빠른 감쇠"""
    _note("북(사인 스윕)")
    t = np.arange(int(dur * SR)) / SR
    f = f1 + (f0 - f1) * np.exp(-t * 25)
    ph = 2 * np.pi * np.cumsum(f) / SR
    y = np.sin(ph) * np.exp(-t * 14) * np.minimum(1, t / 0.001)
    return norm(y.astype(np.float32))


def square_ding(notes, gap=0.07, each=0.3, duty=0.25):
    """레트로 띵: 사각파 음 여러 개"""
    _note("레트로 띵(사각파)")
    layers = []
    for i, f in enumerate(notes):
        t = np.arange(int(each * SR)) / SR
        p = (f * t) % 1.0
        y = np.where(p < duty, 1.0, -1.0) * np.exp(-t * 9) * np.minimum(1, t / 0.002)
        layers.append((y.astype(np.float32), i * gap, 0.0))
    return norm(mix(layers))


def tone_fall(f0=110.0, f1=50.0, dur=0.9):
    """사라지는 낮은 음: 내려가는 삼각파"""
    _note("낮은 음(삼각파 하강)")
    t = np.arange(int(dur * SR)) / SR
    f = np.geomspace(f0, f1, len(t))
    p = (np.cumsum(f) / SR) % 1.0
    y = (4 * np.abs(p - 0.5) - 1) * np.exp(-t * 3.0) * np.minimum(1, t / 0.01)
    return norm(y.astype(np.float32))


def white_burst(dur=0.12, hp=3000, seed=5):
    """번쩍임: 짧은 고역 노이즈"""
    _note("번쩍임(고역 노이즈)")
    rng = np.random.default_rng(seed)
    t = np.arange(int(dur * SR)) / SR
    x = (rng.uniform(-1, 1, len(t)) * np.exp(-t * 30)).astype(np.float32)
    return norm(ff(x, f"highpass=f={hp}"))


# ── 다듬기 ─────────────────
def limit(x, ceil_db=-1.0, release=0.06, look=0.002):
    c = 10 ** (ceil_db / 20)
    need = np.minimum(1.0, c / np.maximum(np.abs(x), 1e-9))
    w = int(look * SR)
    if w > 1:
        pad = np.pad(need, (0, w), constant_values=1.0)
        need = sliding_window_view(pad, w + 1).min(axis=1)[: len(x)]
    k = float(np.exp(-1.0 / (release * SR)))
    g = np.empty_like(need)
    cur = 1.0
    for i, v in enumerate(need):
        cur = v if v < cur else v + (cur - v) * k
        g[i] = cur
    return (x * g).astype(np.float32)


KW = "highpass=f=60:poles=2,highshelf=f=1500:g=4"   # 귀 감도 보정(K-weighting 근사)


def loudness(x):
    """체감 크기: 귀 감도 보정 후 소리 나는 부분의 RMS (dB)"""
    if len(x) == 0:
        return -120.0
    return db(active_rms(ff(x, KW)))


def finish2(x, target_rms_db=-18.0, max_len=None, peak_db=-1.0, max_gr_db=7.0):
    """무음 자르기 → 길이 제한 → 페이드 → 체감 크기 → 리미터(-1 dBFS)"""
    x = trim_silence(x, thresh_db=-50)
    if max_len is not None and len(x) > int(max_len * SR):
        x = cut(x, max_len, fo=0.05)
    x = fade(x, fin=0.002, fout=0.02)
    x = x * (10 ** ((target_rms_db - loudness(x)) / 20))
    ceil = 10 ** (peak_db / 20)
    g = 0.0
    for _ in range(4):            # 리미터가 누른 만큼 다시 키워서 목표 크기에 가깝게 (최대 max_gr_db까지만 누름)
        z = x * (10 ** (g / 20))
        over = db(float(np.max(np.abs(z)))) - peak_db
        if over > max_gr_db:
            z = z * (10 ** (-(over - max_gr_db) / 20))
        y = limit(z, ceil_db=peak_db - 0.1)
        d = target_rms_db - loudness(y)
        if d < 0.3 or over > max_gr_db:
            break
        g += d
    x = y
    pk = float(np.max(np.abs(x)))
    if pk > ceil:
        x = x * (ceil / pk) * 0.995
    return x.astype(np.float32)


def pad_tone(freqs, dur=0.6, a=0.15, r=0.25, trem=0.0):
    """따뜻한 화음 부풀기: 사인 여러 개 + 느린 시작"""
    _note("화음 패드(사인)")
    n = int(dur * SR)
    t = np.arange(n) / SR
    y = np.zeros(n)
    for i, f in enumerate(freqs):
        y += np.sin(2 * np.pi * f * t + i) + 0.2 * np.sin(2 * np.pi * 2 * f * t)
    e = np.minimum(1, t / max(a, 1e-3)) * np.minimum(1, (dur - t) / max(r, 1e-3))
    if trem > 0:
        e = e * (1 - 0.35 + 0.35 * np.sin(2 * np.pi * trem * t))
    return norm((y * np.clip(e, 0, 1)).astype(np.float32))


def hum(f=196.0, dur=0.45, trem=7.0):
    """마법 웅웅: 낮은 사인 + 5도 + 떨림, 부풀었다 사라짐"""
    _note("마법 웅웅(사인)")
    n = int(dur * SR)
    t = np.arange(n) / SR
    y = np.sin(2 * np.pi * f * t) + 0.5 * np.sin(2 * np.pi * 1.5 * f * t) + 0.25 * np.sin(2 * np.pi * 2.01 * f * t)
    y *= 0.75 + 0.25 * np.sin(2 * np.pi * trem * t)
    y *= np.sin(np.pi * np.clip(t / dur, 0, 1)) ** 1.5
    return norm(y.astype(np.float32))


def rip(dur=0.25, seed=8):
    """종이 찢는 소리: 촘촘한 잡음 알갱이 + 고역 통과"""
    _note("종이 찢기(잡음 알갱이)")
    rng = np.random.default_rng(seed)
    n = int(dur * SR)
    t = np.arange(n) / SR
    grains = (rng.random(n) < 0.012).astype(np.float64)
    grains = np.convolve(grains, np.hanning(int(0.003 * SR)), mode="same")
    x = rng.uniform(-1, 1, n) * (0.25 + 2.5 * grains)
    x *= np.minimum(1, t / 0.01) * (0.6 + 0.4 * t / dur)
    return norm(ff(x.astype(np.float32), "highpass=f=1400,lowpass=f=7000"))
