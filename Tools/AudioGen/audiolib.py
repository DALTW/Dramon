"""Dramon 사운드 작업 도구 (ffmpeg + numpy).

- load(): 아무 오디오 파일을 44.1kHz 모노 float32로 읽기 (ffmpeg 필터 문자열로 피치·필터·리버브 등 적용 가능)
- mix(): 여러 소리를 시작 시간·크기를 정해 겹치기
- finish(): 앞뒤 무음 자르기, 짧은 페이드, 체감 크기(RMS) 맞추기, 최대 크기 -1 dBFS 아래로
- save_wav(): 44.1kHz 16bit 모노 wav 저장
- features(): 길이·최대 크기·RMS·주파수 중심
"""
import subprocess
import wave
import numpy as np

SR = 44100


def load(path, af=None, start=None, end=None, sr=SR):
    """파일을 모노 float32로 읽는다. af = ffmpeg 오디오 필터(예: 'lowpass=f=800,asetrate=44100*0.8,aresample=44100')."""
    cmd = ["ffmpeg", "-v", "error", "-i", str(path)]
    filters = []
    if start is not None or end is not None:
        trim = "atrim="
        parts = []
        if start is not None:
            parts.append(f"start={start}")
        if end is not None:
            parts.append(f"end={end}")
        filters.append(trim + ":".join(parts) + ",asetpts=PTS-STARTPTS")
    filters.append(f"aresample={sr}")
    if af:
        filters.append(af)
    cmd += ["-af", ",".join(filters), "-ac", "1", "-ar", str(sr), "-f", "f32le", "-"]
    raw = subprocess.run(cmd, capture_output=True, check=True).stdout
    return np.frombuffer(raw, dtype=np.float32).copy()


def db(x):
    return 20 * np.log10(max(float(x), 1e-12))


def mix(layers, sr=SR):
    """layers: [(signal, offset_sec, gain_db), ...]"""
    length = 0
    for sig, off, _ in layers:
        length = max(length, int(off * sr) + len(sig))
    out = np.zeros(length, dtype=np.float32)
    for sig, off, g in layers:
        i = int(off * sr)
        out[i:i + len(sig)] += sig * (10 ** (g / 20))
    return out


def trim_silence(x, thresh_db=-50.0, pad=0.004, sr=SR):
    """앞뒤 무음 자르기 (짧은 앞여백만 남김)"""
    if len(x) == 0:
        return x
    peak = np.max(np.abs(x))
    if peak <= 0:
        return x[:0]
    thr = peak * (10 ** (thresh_db / 20))
    win = int(0.005 * sr)
    env = np.convolve(np.abs(x), np.ones(win) / win, mode="same")
    idx = np.where(env > thr)[0]
    if len(idx) == 0:
        return x[:0]
    s = max(0, idx[0] - int(pad * sr))
    e = min(len(x), idx[-1] + int(0.02 * sr))
    return x[s:e]


def fade(x, fin=0.002, fout=0.015, sr=SR):
    x = x.copy()
    n_in = min(len(x), int(fin * sr))
    n_out = min(len(x), int(fout * sr))
    if n_in > 0:
        x[:n_in] *= np.linspace(0, 1, n_in)
    if n_out > 0:
        x[-n_out:] *= np.linspace(1, 0, n_out) ** 2
    return x


def active_rms(x, sr=SR):
    """소리가 나는 부분의 RMS (조용한 꼬리는 빼고)"""
    if len(x) == 0:
        return 0.0
    win = int(0.02 * sr)
    n = len(x) // win
    if n == 0:
        return float(np.sqrt(np.mean(x ** 2)))
    frames = x[: n * win].reshape(n, win)
    r = np.sqrt(np.mean(frames ** 2, axis=1))
    top = np.sort(r)[::-1][: max(1, int(n * 0.5))]  # 큰 쪽 절반
    return float(np.sqrt(np.mean(top ** 2)))


def finish(x, target_rms_db=-18.0, peak_db=-1.0, max_len=None, fout=0.015, trim=True, sr=SR):
    """다듬기: 무음 자르기 → 길이 제한 → 페이드 → 체감 크기 맞추기 → 최대 크기 제한(넘으면 전체를 줄임)"""
    if trim:
        x = trim_silence(x)
    if max_len is not None and len(x) > int(max_len * sr):
        x = x[: int(max_len * sr)]
    x = fade(x, fout=fout)
    rms = active_rms(x)
    if rms > 0:
        x = x * (10 ** ((target_rms_db - db(rms)) / 20))
    peak = float(np.max(np.abs(x))) if len(x) else 0.0
    limit = 10 ** (peak_db / 20)
    if peak > limit:
        x = x * (limit / peak)
    return x.astype(np.float32)


def save_wav(path, x, sr=SR):
    pcm = np.clip(x, -1, 1)
    pcm = (pcm * 32767).astype("<i2")
    with wave.open(str(path), "wb") as w:
        w.setnchannels(1)
        w.setsampwidth(2)
        w.setframerate(sr)
        w.writeframes(pcm.tobytes())


def features(x, sr=SR):
    if len(x) == 0:
        return dict(dur=0, peak=-120, rms=-120, centroid=0)
    spec = np.abs(np.fft.rfft(x * np.hanning(len(x))))
    freqs = np.fft.rfftfreq(len(x), 1 / sr)
    centroid = float(np.sum(freqs * spec) / max(np.sum(spec), 1e-9))
    return dict(dur=len(x) / sr, peak=db(np.max(np.abs(x))), rms=db(active_rms(x)), centroid=centroid)


# ── 간단한 합성 (레트로 효과음용) ─────────────────
def tone(freq, dur, wave_type="square", duty=0.5, sr=SR, slide_to=None, vib_hz=0.0, vib_depth=0.0):
    n = int(dur * sr)
    t = np.arange(n) / sr
    f = np.full(n, float(freq))
    if slide_to is not None:
        f = np.geomspace(freq, slide_to, n)
    if vib_hz > 0:
        f = f * (1 + vib_depth * np.sin(2 * np.pi * vib_hz * t))
    phase = np.cumsum(f) / sr
    p = phase % 1.0
    if wave_type == "square":
        y = np.where(p < duty, 1.0, -1.0)
    elif wave_type == "triangle":
        y = 4 * np.abs(p - 0.5) - 1
    elif wave_type == "saw":
        y = 2 * p - 1
    else:
        y = np.sin(2 * np.pi * phase)
    return y.astype(np.float32)


def noise(dur, sr=SR, seed=1):
    rng = np.random.default_rng(seed)
    return rng.uniform(-1, 1, int(dur * sr)).astype(np.float32)


def env_adsr(n, a=0.005, d=0.05, s=0.6, r=0.1, sr=SR):
    a_n, d_n, r_n = int(a * sr), int(d * sr), int(r * sr)
    s_n = max(0, n - a_n - d_n - r_n)
    e = np.concatenate([
        np.linspace(0, 1, max(a_n, 1)),
        np.linspace(1, s, max(d_n, 1)),
        np.full(s_n, s),
        np.linspace(s, 0, max(r_n, 1)),
    ])
    return e[:n] if len(e) >= n else np.pad(e, (0, n - len(e)))
