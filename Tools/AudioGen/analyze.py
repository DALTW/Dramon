"""후보 소리 살펴보기: 길이·크기·주파수 중심 표 + 스펙트로그램 그림 (소리를 귀 대신 눈으로 비교)

사용: python3 analyze.py <출력 png> <파일1> <파일2> ...
"""
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw
sys.path.insert(0, str(Path(__file__).parent))
from audiolib import load, features, SR


def spectrogram(x, width=360, height=110, max_dur=3.0):
    x = x[: int(max_dur * SR)]
    n_fft, hop = 1024, max(1, len(x) // width) if len(x) > 1024 else 256
    cols = []
    for i in range(0, max(1, len(x) - n_fft), hop):
        seg = x[i:i + n_fft]
        if len(seg) < n_fft:
            seg = np.pad(seg, (0, n_fft - len(seg)))
        cols.append(np.abs(np.fft.rfft(seg * np.hanning(n_fft))))
    if not cols:
        return Image.new("L", (width, height))
    s = np.array(cols).T  # freq x time
    # 로그 주파수 축 (50Hz ~ 16kHz)
    freqs = np.fft.rfftfreq(n_fft, 1 / SR)
    edges = np.geomspace(50, 16000, height + 1)
    rows = []
    for lo, hi in zip(edges[:-1], edges[1:]):
        m = (freqs >= lo) & (freqs < hi)
        rows.append(s[m].mean(axis=0) if m.any() else np.zeros(s.shape[1]))
    img = 20 * np.log10(np.array(rows)[::-1] + 1e-9)
    img = np.clip((img - (img.max() - 70)) / 70, 0, 1) * 255
    im = Image.fromarray(img.astype(np.uint8)).resize((int(width * min(1, (len(x) / SR) / max_dur)) or 1, height))
    canvas = Image.new("L", (width, height), 0)
    canvas.paste(im, (0, 0))
    return canvas


def main():
    out, files = sys.argv[1], sys.argv[2:]
    rows = []
    tiles = []
    for f in files:
        x = load(f)
        ft = features(x)
        name = Path(f).name
        rows.append(f"{name:42s} {ft['dur']:5.2f}s  peak {ft['peak']:6.1f}  rms {ft['rms']:6.1f}  centroid {ft['centroid']:6.0f}Hz")
        sp = spectrogram(x).convert("RGB")
        tile = Image.new("RGB", (360, 128), (20, 20, 20))
        tile.paste(sp, (0, 18))
        ImageDraw.Draw(tile).text((4, 3), f"{name[:40]}  {ft['dur']:.2f}s  {ft['centroid']:.0f}Hz", fill=(255, 230, 120))
        tiles.append(tile)
    cols = 3
    sheet = Image.new("RGB", (360 * cols, 128 * ((len(tiles) + cols - 1) // cols)), (0, 0, 0))
    for i, t in enumerate(tiles):
        sheet.paste(t, ((i % cols) * 360, (i // cols) * 128))
    sheet.save(out)
    print("\n".join(rows))


if __name__ == "__main__":
    main()
