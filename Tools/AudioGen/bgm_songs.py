"""배경음악 6곡 + 징글 3개 (직접 작곡·합성) + 밤 숲 환경음 1개 (CC0 바람 + 합성).

사용법 (dramon 폴더에서):
    python3 Tools/AudioGen/bgm_songs.py                    # 미리듣기: _AudioRaw/bgm_preview/ 에 저장
    python3 Tools/AudioGen/bgm_songs.py BGM_Title ...      # 일부만
    python3 Tools/AudioGen/bgm_songs.py --install          # 게임에 넣기: Assets/Dramon/Audio/BGM/ (이미 있으면 건너뜀)
    python3 Tools/AudioGen/bgm_songs.py --install --force  # 이 스크립트가 넣은 파일 다시 만들기
    python3 Tools/AudioGen/bgm_songs.py --install --from-preview NAME  # 미리 들어본 파일을 그대로 넣기

- 곡 하나 = 함수 하나. 화음 진행(마디마다 한 칸), 선율(마디마다 한 줄), 반주·드럼 패턴으로 구성.
- 배경음악은 마디 단위로 끝과 처음이 이어지는 루프. 끝에서 넘친 울림은 맨 앞에 겹쳐 이음새가 안 들리게 함.
- 기존 곡의 멜로디를 흉내 내지 않고 새로 쓴 선율만 사용.
"""
import json
import os
import subprocess
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from sfxkit import L, P, reset_usage, USED, read_sources  # noqa: E402  (환경음에서 CC0 원본 사용·기록)
from musickit import (SR, Song, nm, chord_tones, bass_note, expand, melody, phrase, pad, arp, bassline,  # noqa: E402
                      stabs, drums, pulse, tri, harp, pizz, marimba, flute, brass, strings, choir, bell,
                      glock, musicbox, kick, snare, hat, tom, crash, taiko, shaker, master, trim_end,
                      save_ogg, loudness)

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.abspath(os.path.join(HERE, "..", ".."))
PREVIEW = os.path.join(ROOT, "_AudioRaw", "bgm_preview")
INSTALL = os.path.join(ROOT, "Assets", "Dramon", "Audio", "BGM")
MARK = os.path.join(HERE, "credits", "bgm.json")

SONGS = {}


def song(name, target, loop, desc, max_len=None, synth=None):
    def deco(fn):
        SONGS[name] = dict(fn=fn, target=target, loop=loop, desc=desc, max_len=max_len, synth=synth or [])
        return fn
    return deco


def tom_fill(s, bus, bar, t_hi, t_mid, t_lo, start=2.0, vel=0.9):
    """마디 끝 탐 필인 (start 박부터 16분음표)"""
    seq = [t_hi, t_hi, t_mid, t_mid, t_mid, t_lo, t_lo, t_lo]
    for i, sig in enumerate(seq):
        b = start + i * 0.25
        if b >= s.bpb:
            break
        s.hit(bus, sig, s.b(bar, b), vel * (0.75 + 0.25 * i / len(seq)))


# ═════════════════ BGM_Title ═════════════════
@song("BGM_Title", -22, True, "90 BPM · D단조→F장조 · 24마디 루프 · 하프 아르페지오 + 플루트 선율 + 현악 패드 + 종")
def bgm_title():
    s = Song(90, 24, seed=11, rt60=2.6, rev_lp=4500)
    s.bus("harp", 0.397, -0.25, 0.45)
    s.bus("flute", 0.713, 0.12, 0.35)
    s.bus("pad", 0.55, 0.0, 0.55, af="lowpass=f=2400")
    s.bus("bass", 0.463, 0.0, 0.08, af="lowpass=f=700")
    s.bus("bell", 0.553, 0.3, 0.6)
    s.bus("mbox", 0.451, -0.35, 0.5)

    A = ["Dm", "Bbmaj7", "F", "C", "Dm", "Gm7", "Bbmaj7", "Asus4,A"]
    A2 = ["Dm", "Bbmaj7", "F", "C", "Dm", "Gm7", "Bbmaj7", "Csus4,C"]
    B = ["F", "C/E", "Dm", "Bb", "F", "C/E", "Gm7", "Asus4,A"]
    prog = A + A2 + B

    arp(s, "harp", harp, 1, prog, [0, 1, 2, 3, 4, 3, 2, 1], 0.5, nm("D3"), n=6, vel=0.7)
    bassline(s, "bass", tri, 1, prog, [(0, 2, "R"), (2, 2, "5")], nm("C2"), vel=0.8, steps=0)
    pad(s, "pad", strings, 9, A2, nm("A3"), vel=0.45)
    pad(s, "pad", strings, 17, B, nm("A3"), vel=0.75)
    # 오르골: 둘째 단락에서 2박마다 높은 화음음
    for b, ln, sym in expand(s, 9, A2):
        tones = chord_tones(sym, nm("A5"), 3)
        for k, off in enumerate((0.0, 2.0)):
            if off < ln:
                s.note("mbox", musicbox, tones[(k * 2) % 3], b + off, 2, 0.6)
    for bar in (17, 19, 21, 23):
        sym = B[bar - 17]
        s.note("bell", bell, chord_tones(sym, nm("C6"))[0], s.b(bar), 4, 0.8)

    phrase(s, "flute", flute, 1, [
        "A4:1.5 D5:0.5 E5:1 F5:1",
        "E5:1.5 D5:0.5 A4:2",
        "C5:1 F5:1 A5:1.5 G5:0.5",
        "G5:2 E5:1 C5:1",
        "D5:1.5 E5:0.5 F5:1 A5:1",
        "Bb5:1.5 A5:0.5 G5:1 F5:1",
        "F5:1 E5:1 D5:1 F5:1",
        "E5:3 r:1",
        # A'
        "A4:1.5 D5:0.5 E5:1 F5:0.5 G5:0.5",
        "A5:1.5 F5:0.5 D5:2",
        "C5:1 F5:1 A5:1 C6:1",
        "Bb5:1 A5:0.5 G5:0.5 E5:2",
        "F5:1.5 E5:0.5 D5:1 A5:1",
        "G5:1.5 F5:0.5 D5:1 Bb4:1",
        "D5:1 F5:1 A5:1.5 G5:0.5",
        "G5:2 F5:1 E5:1",
        # B (밝게)
        "A5:2 C6:1 A5:1",
        "G5:2 E5:1 G5:1",
        "F5:1.5 E5:0.5 D5:1 F5:1",
        "D6:2 C6:1 Bb5:1",
        "A5:1.5 G5:0.5 F5:1 C5:1",
        "E5:1 G5:1 C6:1.5 Bb5:0.5",
        "A5:1 G5:1 F5:1 D5:1",
        "E5:2 C#5:1 E5:1",
    ], vel=0.9)
    return s


# ═════════════════ BGM_Forest_Marking ═════════════════
@song("BGM_Forest_Marking", -22, True, "95 BPM · E단조 · 36마디 루프 · 마림바 반복음 + 뜯는 현 선율 + 피치카토 베이스 + 셰이커")
def bgm_marking():
    s = Song(95, 36, seed=21, rt60=1.9, rev_lp=5000)
    s.bus("marimba", 0.446, -0.2, 0.25)
    s.bus("pluck", 0.62, 0.22, 0.3)
    s.bus("bass", 0.492, 0.0, 0.08, af="lowpass=f=1200")
    s.bus("pad", 0.32, 0.0, 0.55, af="lowpass=f=2200")
    s.bus("lead", 0.555, 0.15, 0.4, af="lowpass=f=3200")
    s.bus("shaker", 0.789, 0.35, 0.12)
    s.bus("kick", 0.507, 0.0, 0.05, af="lowpass=f=2000")

    S1 = ["Em9", "Cmaj7", "Em9", "Cmaj7"]
    A = ["Em9", "Cmaj7", "Am9", "B7sus4,B7", "Em9", "Cmaj7", "Am9", "Dadd9"]
    B = ["Gmaj7", "D/F#", "Em9", "Cmaj7", "Am9", "Em/G", "Cmaj7", "Bsus4,B"]
    C = ["Cmaj7", "Bm7", "Am9", "Bsus4", "Cmaj7", "Bm7", "Am9", "B7sus4,B7"]
    prog = S1 + A + B + A + C

    arp(s, "marimba", marimba, 1, prog, [0, 2, 1, 2, 3, 2, 1, 2], 0.5, nm("E4"), n=5, vel=0.55, accent=1.2)
    bassline(s, "bass", pizz, 1, prog, [(0, 1, "R"), (2.5, 0.5, "R"), (3, 1, "5")], nm("C2"), vel=0.95)
    pad(s, "pad", strings, 13, B, nm("G3"), vel=0.5)
    pad(s, "pad", strings, 29, C, nm("G3"), vel=0.8)
    drums(s, "shaker", shaker(), 13, 16, "x.o.x.o.x.o.x.o.", vel=0.8)
    drums(s, "shaker", shaker(), 29, 8, "x...o...x...o...", vel=0.7)
    drums(s, "kick", kick(110, 50, 0.25, 0.1), 29, 8, "x...............", vel=0.8)

    pl = dict(vel=0.9, gate=0.9, decay=2.6, ring=0.9)
    mel_A = [
        "r:1 B4:0.5 E5:0.5 F#5:1 G5:1",
        "E5:1.5 D5:0.5 B4:2",
        "r:0.5 A4:0.5 C5:0.5 E5:0.5 G5:1 F#5:1",
        "E5:1 F#5:1 D#5:2",
        "r:1 B4:0.5 E5:0.5 G5:1 B5:1",
        "A5:1 G5:0.5 E5:0.5 G5:2",
        "r:0.5 C5:0.5 E5:0.5 A5:0.5 G5:1 E5:1",
        "F#5:1.5 E5:0.5 D5:2",
    ]
    phrase(s, "pluck", harp, 5, mel_A, **pl)
    phrase(s, "pluck", harp, 13, [
        "D5:1 F#5:1 B5:2",
        "A5:1.5 F#5:0.5 E5:1 D5:1",
        "E5:1 G5:1 F#5:2",
        "E5:1 D5:1 B4:2",
        "C5:1 E5:1 B5:1.5 A5:0.5",
        "G5:2 B4:1 E5:1",
        "G5:1 F#5:1 E5:1 D5:1",
        "E5:2 D#5:2",
    ], **pl)
    mel_A2 = list(mel_A)
    mel_A2[5] = "A5:1 B5:0.5 A5:0.5 G5:2"
    mel_A2[7] = "F#5:1 A5:1 F#5:1 D5:1"
    phrase(s, "pluck", harp, 21, mel_A2, **pl)
    phrase(s, "lead", pulse, 29, [
        "G5:4", "F#5:4", "E5:3 G5:1", "F#5:4",
        "B5:2 G5:2", "A5:2 F#5:2", "G5:2 E5:2", "F#5:2 D#5:2",
    ], vel=0.7, gate=0.95, duty=0.25, a=0.03, d=0.3, s=0.7, r=0.2, vib=0.12)
    return s


# ═════════════════ BGM_Forest_Hunt ═════════════════
@song("BGM_Forest_Hunt", -20, True, "110 BPM · G장조/E단조 · 40마디 루프 · 행진 드럼 + 플루트 주선율 + 금관 + 칩튠 반주")
def bgm_hunt():
    s = Song(110, 40, seed=31, rt60=1.6, rev_lp=5500)
    s.bus("flute", 0.696, 0.05, 0.3)
    s.bus("brass", 0.5, -0.18, 0.3, af="lowpass=f=5000")
    s.bus("chord", 0.462, 0.32, 0.2, af="lowpass=f=4000")
    s.bus("arp", 0.448, -0.35, 0.25, af="lowpass=f=5000")
    s.bus("bass", 0.347, 0.0, 0.05, af="lowpass=f=1500")
    s.bus("strings", 0.424, 0.0, 0.45, af="lowpass=f=3000")
    s.bus("kick", 0.673, 0.0, 0.05)
    s.bus("snare", 0.851, 0.05, 0.15)
    s.bus("hat", 0.411, 0.25, 0.05)
    s.bus("tom", 0.593, -0.1, 0.18)
    s.bus("crash", 0.519, 0.2, 0.2)

    I = ["G", "G", "C", "D"]
    A = ["G", "D/F#", "Em", "C", "G", "D/F#", "C", "D"]
    A2 = ["G", "D/F#", "Em", "C", "Am7", "D", "G", "G"]
    B = ["Em", "C", "G", "D", "Em", "C", "Am7", "Bsus4,B"]
    C = ["C", "D", "Bm", "Em", "C", "D", "G/B,C", "D"]
    T = ["C", "D", "Em", "Dsus4,D"]
    prog = I + A + A2 + B + C + T

    K, S, H = kick(140, 48, 0.3), snare(190, 0.12), hat()
    th, tm, tl = tom(220), tom(165), tom(120)
    drums(s, "kick", K, 1, 40, "x.......x.x.....")
    drums(s, "snare", S, 1, 12, "....x.......x...", vel=0.9)
    drums(s, "snare", S, 13, 28, "....x.....o.x..o", vel=0.9)
    drums(s, "hat", H, 1, 40, "x.o.x.o.x.o.x.o.")
    for bar in (4, 12, 20, 28, 36, 40):
        tom_fill(s, "tom", bar, th, tm, tl)
    for bar in (1, 5, 13, 21, 29, 37):
        s.hit("crash", crash(), s.b(bar), 0.9)

    bassline(s, "bass", tri, 1, prog, [(0, .5, "R"), (.5, .5, "R"), (1, .5, "5"), (1.5, .5, "R"),
                                       (2, .5, "R"), (2.5, .5, "R"), (3, .5, "5"), (3.5, .5, "8")], nm("C2"), vel=0.9)
    stabs(s, "chord", pulse, 1, prog, [0.5, 1.5, 2.5, 3.5], 0.5, nm("G3"), vel=0.6, gate=0.45, duty=0.125, d=0.06, s=0.3)
    pad(s, "brass", brass, 1, I, nm("D4"), vel=0.55)
    pad(s, "brass", brass, 29, C, nm("D4"), vel=0.5)
    pad(s, "strings", strings, 21, B, nm("G3"), vel=0.7)
    pad(s, "strings", strings, 29, C, nm("G3"), vel=0.6)
    arp(s, "arp", pulse, 21, B + C + T, [0, 1, 2, 3, 2, 1], 0.25, nm("G4"), n=4, vel=0.5, gate=0.5, duty=0.25, d=0.05, s=0.4)
    stabs(s, "brass", brass, 37, T, [0, 1.5, 3], 1.0, nm("D4"), vel=0.45, gate=0.8)

    fl = dict(vel=0.92, gate=0.9)
    phrase(s, "flute", flute, 5, [
        "D5:1 G5:1.5 A5:0.5 B5:1",
        "A5:1.5 G5:0.5 F#5:1 D5:1",
        "E5:1 G5:1 B5:1.5 A5:0.5",
        "G5:2 E5:1 G5:1",
        "D5:1 G5:1.5 A5:0.5 B5:1",
        "C6:1.5 B5:0.5 A5:1 F#5:1",
        "G5:1 E5:1 A5:1.5 G5:0.5",
        "F#5:3 r:1",
        # A'
        "D5:1 G5:1.5 A5:0.5 B5:1",
        "A5:1.5 G5:0.5 F#5:1 D5:1",
        "E5:1 G5:1 B5:1 D6:1",
        "C6:1.5 B5:0.5 A5:1 G5:1",
        "A5:1 C6:1 E6:1.5 D6:0.5",
        "D6:1 C6:1 B5:1 A5:1",
        "B5:2 A5:1 B5:1",
        "G5:3 r:1",
    ], **fl)
    phrase(s, "brass", brass, 21, [
        "E4:1.5 F#4:0.5 G4:1 B4:1",
        "C5:1.5 B4:0.5 A4:1 G4:1",
        "D5:1.5 B4:0.5 G4:1 B4:1",
        "A4:3 F#4:1",
        "E4:1.5 F#4:0.5 G4:1 B4:1",
        "E5:1.5 D5:0.5 C5:1 E5:1",
        "D5:1 C5:1 B4:1 A4:1",
        "B4:2 D#5:2",
    ], vel=0.95, gate=0.9)
    phrase(s, "flute", flute, 29, [
        "E6:1.5 D6:0.5 C6:1 G5:1",
        "F#6:1.5 E6:0.5 D6:1 A5:1",
        "B5:1 D6:1 F#6:1.5 E6:0.5",
        "E6:3 B5:1",
        "C6:1 E6:1 G6:1.5 F#6:0.5",
        "F#6:1 E6:1 D6:1 A5:1",
        "B5:2 C6:2",
        "D6:4",
    ], **fl)
    return s


# ═════════════════ BGM_Duel ═════════════════
@song("BGM_Duel", -19, True, "140 BPM · A단조 · 52마디 루프 · 16분음표 칩튠 아르페지오 + 사각파 리드 + 금관 + 빠른 드럼")
def bgm_duel():
    s = Song(140, 52, seed=41, rt60=1.3, rev_lp=6000)
    s.bus("lead", 0.706, 0.08, 0.22, af="lowpass=f=7000")
    s.bus("lead2", 0.444, -0.25, 0.25, af="lowpass=f=6000")
    s.bus("arp", 0.479, -0.3, 0.18, af="lowpass=f=6000")
    s.bus("brass", 0.5, 0.2, 0.28, af="lowpass=f=5500")
    s.bus("bass", 0.328, 0.0, 0.04, af="lowpass=f=1600")
    s.bus("kick", 0.62, 0.0, 0.04)
    s.bus("snare", 0.838, 0.05, 0.12)
    s.bus("hat", 0.411, 0.28, 0.04)
    s.bus("tom", 0.529, -0.1, 0.15)
    s.bus("crash", 0.445, 0.2, 0.18)

    I = ["Am", "Am", "F", "G"]
    A = ["Am", "F", "C", "G", "Am", "F", "Dm", "E"]
    B = ["F", "G", "Em", "Am", "F", "G", "E", "E7"]
    A2 = ["Am", "F", "C", "G", "Am", "F", "Dm,E", "Am"]
    C = ["Dm", "Am", "Bb", "E", "Dm", "Am", "Bb", "E"]
    O = ["Am", "F", "C", "G", "Am", "F", "Dm,E", "E"]
    prog = I + A + B + A2 + C + B + O

    K, S, H = kick(160, 50, 0.24), snare(200, 0.11, bright=1.2), hat()
    th, tm, tl = tom(240), tom(180), tom(130)
    full = [(1, 28), (37, 16)]
    for st, n in full:
        drums(s, "kick", K, st, n, "x...x...x...x...")
        drums(s, "snare", S, st, n, "....x.......x...")
        drums(s, "hat", H, st, n, "xoxoxoxoxoxoxoxo", vel=0.8)
    drums(s, "kick", K, 29, 8, "x.........x.....")
    drums(s, "snare", S, 29, 7, "........x.......")
    drums(s, "hat", H, 29, 8, "x.o.x.o.x.o.x.o.", vel=0.7)
    for k in range(16):  # 36마디 스네어 롤
        s.hit("snare", S, s.b(36, k * 0.25), 0.3 + 0.6 * k / 15)
    for bar in (12, 20, 28, 44, 52):
        tom_fill(s, "tom", bar, th, tm, tl)
    for bar in (1, 5, 13, 21, 29, 37, 45):
        s.hit("crash", crash(1.2), s.b(bar), 0.9)

    arp(s, "arp", pulse, 1, prog, [0, 1, 2, 3, 4, 3, 2, 1], 0.25, nm("A4"), n=5, vel=0.55, gate=0.55,
        duty=0.25, d=0.05, s=0.45)
    bassline(s, "bass", tri, 1, prog, [(0, .5, "R"), (.5, .5, "8"), (1, .5, "R"), (1.5, .5, "8"),
                                       (2, .5, "R"), (2.5, .5, "8"), (3, .5, "R"), (3.5, .5, "8")], nm("C2"), vel=0.9)
    stabs(s, "brass", brass, 21, A2, [0, 1.5], 1.0, nm("C4"), vel=0.55, gate=0.75)
    stabs(s, "brass", brass, 45, O, [0, 1.5], 1.0, nm("C4"), vel=0.55, gate=0.75)

    ld = dict(vel=0.9, gate=0.88, duty=0.5, d=0.15, s=0.65, vib=0.12)
    mel_A = [
        "A4:0.5 C5:0.5 E5:1 D5:0.5 C5:0.5 B4:0.5 C5:0.5",
        "A4:1.5 C5:0.5 F5:1 E5:1",
        "G5:0.5 E5:0.5 C5:1 D5:0.5 E5:0.5 G5:1",
        "B5:1.5 A5:0.5 G5:1 D5:1",
        "A5:0.5 G5:0.5 E5:1 A5:0.5 B5:0.5 C6:1",
        "C6:0.5 B5:0.5 A5:1 F5:1 A5:1",
        "D5:0.5 F5:0.5 A5:1 G5:0.5 F5:0.5 E5:1",
        "G#5:2 B5:1 E5:1",
    ]
    phrase(s, "lead", pulse, 5, mel_A, **ld)
    mel_B = [
        "C5:1.5 A4:0.5 F4:1 A4:1",
        "D5:1.5 B4:0.5 G4:1 D5:1",
        "E5:1.5 D5:0.5 B4:1 G4:1",
        "A4:2 C5:1 E5:1",
        "F5:1.5 E5:0.5 C5:1 A4:1",
        "G5:1.5 F5:0.5 D5:1 B4:1",
        "G#4:1 B4:1 E5:1 G#5:1",
        "D5:2 B4:2",
    ]
    phrase(s, "brass", brass, 13, mel_B, vel=0.95, gate=0.9)
    mel_A2 = list(mel_A)
    mel_A2[6] = "D5:0.5 F5:0.5 A5:1 G#5:1 B5:1"
    mel_A2[7] = "A5:4"
    phrase(s, "lead", pulse, 21, mel_A2, **ld)
    phrase(s, "lead", pulse, 29, ["F5:4", "E5:4", "D5:2 F5:2", "G#5:4", "A5:4", "C6:2 B5:2", "D6:2 F5:2", "E5:2 G#5:2"],
           vel=0.75, gate=0.95, duty=0.25, a=0.02, d=0.3, s=0.7, r=0.15, vib=0.18)
    phrase(s, "brass", brass, 37, mel_B, vel=0.95, gate=0.9)
    phrase(s, "lead2", pulse, 37, mel_B, oct=1, vel=0.7, gate=0.85, duty=0.25, vib=0.1)
    mel_O = list(mel_A2)
    mel_O[7] = "E5:2 G#5:1 B5:1"
    phrase(s, "lead", pulse, 45, mel_O, **ld)
    return s


# ═════════════════ BGM_Boss ═════════════════
@song("BGM_Boss", -18, True, "150 BPM · C단조 · 76마디 루프 · 무거운 드럼·타이코 + 가사 없는 합창 + 칩튠 리드 + 금관")
def bgm_boss():
    s = Song(150, 76, seed=51, rt60=2.2, rev_lp=4200)
    s.bus("lead", 0.718, 0.06, 0.24, af="lowpass=f=6500")
    s.bus("lead2", 0.367, -0.2, 0.25, af="lowpass=f=6000")
    s.bus("choir", 0.439, 0.0, 0.5, af="lowpass=f=3600")
    s.bus("brass", 0.5, -0.2, 0.3, af="lowpass=f=5000")
    s.bus("bass", 0.471, 0.0, 0.04, af="lowpass=f=1100")
    s.bus("arp", 0.632, 0.3, 0.2, af="lowpass=f=5500")
    s.bus("kick", 0.588, 0.0, 0.04)
    s.bus("snare", 0.8, 0.05, 0.16)
    s.bus("hat", 0.379, 0.28, 0.04)
    s.bus("taiko", 0.55, -0.05, 0.3)
    s.bus("tom", 0.567, 0.1, 0.18)
    s.bus("crash", 0.445, 0.2, 0.2)
    s.bus("bell", 0.403, 0.25, 0.55)

    I = ["Cm", "Cm", "Db", "Cm"]
    A = ["Cm", "Ab", "Fm", "G", "Cm", "Ab", "Db", "G"]
    B = ["Ab", "Bb", "Gm", "Cm", "Ab", "Bb", "Db", "G"]
    C = ["Fm", "Cm", "Db", "G", "Fm", "Cm", "Db", "Gsus4,G"]
    D = ["Cm", "Db", "Cm", "Db", "Bbm", "Db", "Ab", "G"]
    E = ["Ab", "Bb", "Cm", "Cm", "Ab", "Bb", "Db", "G"]
    T = ["Cm", "Cm", "Db", "Cm", "Cm", "Ab", "Db", "G"]
    prog = I + A + A + B + C + D + A + B + E + T
    # 구간 시작 마디: I1 A5 A'13 B21 C29 D37 A''45 B'53 E61 T69

    K, S, H = kick(150, 42, 0.3, 0.3), snare(170, 0.15), hat()
    TK, TKlo = taiko(95, 0.6), taiko(70, 0.8)
    th, tm, tl = tom(200, 0.3), tom(150, 0.3), tom(105, 0.35)
    heavy = [(5, 16), (21, 8), (45, 16)]
    for st, n in heavy:
        drums(s, "kick", K, st, n, "x.x...x.x.x...x.")
        drums(s, "snare", S, st, n, "....x.......x...")
        drums(s, "hat", H, st, n, "x.x.x.x.x.x.x.x.", vel=0.8)
        drums(s, "taiko", TK, st, n, "x...............", vel=0.8)  # noqa
    drums(s, "kick", K, 29, 8, "x.x.x.x.x.x.x.x.")
    drums(s, "snare", S, 29, 8, "....x.......x...")
    drums(s, "hat", H, 29, 8, "xoxoxoxoxoxoxoxo", vel=0.8)
    drums(s, "taiko", TKlo, 1, 4, "x.....x.x.......")
    drums(s, "taiko", TKlo, 37, 8, "x.....x.x.......")
    drums(s, "taiko", TK, 37, 8, "............x.x.", vel=0.6)
    drums(s, "kick", K, 61, 8, "x.x...x.x.x.x.x.")
    drums(s, "snare", S, 61, 8, "....x.......x..o")
    drums(s, "hat", H, 61, 8, "xoxoxoxoxoxoxoxo", vel=0.8)
    drums(s, "taiko", TK, 61, 8, "x.......x.......", vel=0.85)
    drums(s, "taiko", TKlo, 69, 6, "x.....x.x.......")
    drums(s, "kick", K, 75, 2, "x.x...x.x.x.x.x.")
    drums(s, "snare", S, 75, 1, "....x.......x...")
    for k in range(16):
        s.hit("snare", S, s.b(76, k * 0.25), 0.3 + 0.6 * k / 15)
    for bar in (12, 20, 28, 36, 52, 60, 68):
        tom_fill(s, "tom", bar, th, tm, tl)
    for bar in (5, 13, 21, 29, 45, 53, 61, 1):
        s.hit("crash", crash(1.6), s.b(bar), 0.9)
    for bar in range(37, 45, 2):
        s.note("bell", bell, nm("C4"), s.b(bar), 4, 0.9, ring=3.0, decay=0.9)

    pad(s, "choir", choir, 1, prog[:36], nm("G3"), vel=0.75)
    pad(s, "choir", choir, 37, D, nm("G3"), vel=0.9, vowel="o")
    pad(s, "choir", choir, 45, prog[44:], nm("G3"), vel=0.8)

    bl = [(0, .5, "R"), (.5, .5, "R"), (1, .5, "8"), (1.5, .5, "R"), (2, .5, "R"), (2.5, .5, "R"), (3, .5, "8"), (3.5, .5, "R")]
    bassline(s, "bass", pulse, 1, prog[:36], bl, nm("C2"), vel=0.9, duty=0.5, d=0.1, s=0.7)
    bassline(s, "bass", pulse, 37, D, [(0, 4, "R")], nm("C2"), vel=0.8, gate=1.0, duty=0.5, d=0.6, s=0.6)
    bassline(s, "bass", pulse, 45, prog[44:], bl, nm("C2"), vel=0.9, duty=0.5, d=0.1, s=0.7)
    arp(s, "arp", pulse, 29, C, [0, 1, 2, 3, 2, 1, 2, 3], 0.25, nm("C5"), n=4, vel=0.55, gate=0.5, duty=0.125, d=0.05, s=0.4)
    arp(s, "arp", pulse, 61, E, [0, 1, 2, 3, 2, 1, 2, 3], 0.25, nm("C5"), n=4, vel=0.5, gate=0.5, duty=0.125, d=0.05, s=0.4)
    stabs(s, "brass", brass, 13, A, [0, 1.5, 3], 1.0, nm("G3"), vel=0.5, gate=0.7)
    pad(s, "brass", brass, 61, E, nm("G3"), vel=0.5)

    ld = dict(vel=0.9, gate=0.86, duty=0.25, d=0.12, s=0.7, vib=0.15)
    mel_A = [
        "C5:0.5 D5:0.5 Eb5:1 G5:1 Eb5:0.5 D5:0.5",
        "C5:1.5 Eb5:0.5 Ab5:1 G5:1",
        "F5:0.5 G5:0.5 Ab5:1 C6:1 Bb5:0.5 Ab5:0.5",
        "G5:2 B4:1 D5:1",
        "Eb5:0.5 D5:0.5 C5:1 G5:1 C6:1",
        "Bb5:0.5 Ab5:0.5 G5:1 Eb5:1 C5:1",
        "Db5:1 F5:1 Ab5:1 Db6:1",
        "B5:2 D6:1 B5:1",
    ]
    phrase(s, "lead", pulse, 5, mel_A, **ld)
    phrase(s, "lead", pulse, 13, [
        "C6:0.5 Bb5:0.5 G5:1 Eb5:1 G5:1",
        "Ab5:1.5 G5:0.5 Eb5:1 C5:1",
        "F5:0.5 Ab5:0.5 C6:1 Eb6:1 D6:0.5 C6:0.5",
        "B5:2 G5:1 F5:1",
        "Eb5:1 G5:1 C6:1 Eb6:1",
        "D6:0.5 C6:0.5 Ab5:1 Eb5:1 C5:1",
        "F5:1 Ab5:1 Db6:1 F6:1",
        "D6:2 B5:2",
    ], **ld)
    mel_B = ["C5:2 Eb5:2", "D5:2 F5:2", "G5:3 F5:1", "Eb5:4", "C5:2 Ab4:2", "Bb4:2 D5:2", "F5:2 Ab5:2", "G5:2 B4:2"]
    phrase(s, "brass", brass, 21, mel_B, vel=1.0, gate=0.95)
    phrase(s, "lead", pulse, 29, [
        "F5:1 Ab5:0.5 C6:0.5 F6:1 Eb6:1",
        "G5:1 C6:0.5 Eb6:0.5 G6:1 F6:0.5 Eb6:0.5",
        "F6:1.5 Db6:0.5 Ab5:1 F5:1",
        "G5:1 B5:1 D6:1 F6:1",
        "Ab6:1.5 G6:0.5 F6:1 C6:1",
        "Eb6:1 D6:0.5 C6:0.5 G5:2",
        "Ab5:1 F5:1 Db5:1 F5:1",
        "C6:2 B5:2",
    ], **ld)
    phrase(s, "lead", pulse, 45, mel_A, **ld)
    phrase(s, "lead2", pulse, 45, mel_A, oct=-1, vel=0.6, gate=0.8, duty=0.5, d=0.1, s=0.6)
    phrase(s, "brass", brass, 53, mel_B, vel=1.0, gate=0.95)
    phrase(s, "lead2", pulse, 53, mel_B, oct=1, vel=0.75, gate=0.9, duty=0.25, vib=0.12)
    phrase(s, "lead", pulse, 61, [
        "Eb6:1 C6:1 Ab5:1 C6:1",
        "D6:1 Bb5:1 F5:1 Bb5:1",
        "C6:1.5 D6:0.5 Eb6:1 G6:1",
        "G6:2 Eb6:1 C6:1",
        "Ab6:1.5 G6:0.5 Eb6:1 C6:1",
        "F6:1.5 D6:0.5 Bb5:1 D6:1",
        "F6:1 Db6:1 Ab5:1 F5:1",
        "G5:2 B5:1 D6:1",
    ], **ld)
    return s


# ═════════════════ BGM_Ending (☆) ═════════════════
@song("BGM_Ending", -22, True, "76 BPM · G장조 · 24마디 루프 · 따뜻한 현악(패드·선율·베이스) + 오르골 선율 + 새벽 종")
def bgm_ending():
    s = Song(76, 24, seed=101, rt60=2.8, rev_lp=4200)
    s.bus("mbox", 0.6295, -0.15, 0.45)
    s.bus("mbox2", 0.3531, 0.35, 0.5)
    s.bus("strmel", 0.5, 0.15, 0.4, af="lowpass=f=3200")
    s.bus("pad", 0.3574, 0.0, 0.55, af="lowpass=f=2200")
    s.bus("bass", 0.5, 0.0, 0.15, af="lowpass=f=900")
    s.bus("bell", 0.317, 0.3, 0.6)

    A = ["G", "D/F#", "Em", "C", "G", "D/F#", "C", "D"]
    B = ["Em", "C", "G", "D", "Em", "C", "Am7", "D"]
    A2 = ["G", "D/F#", "Em", "C", "Am7", "D", "G", "Dsus4,D"]
    prog = A + B + A2

    pad(s, "pad", strings, 1, A, nm("G3"), vel=0.5, a=0.6, r=1.0)
    pad(s, "pad", strings, 9, B, nm("G3"), vel=0.6, a=0.6, r=1.0)
    pad(s, "pad", strings, 17, A2, nm("G3"), vel=0.7, a=0.6, r=1.0)
    bassline(s, "bass", strings, 1, prog, [(0, 2, "R"), (2, 2, "5")], nm("C2"), vel=0.8, gate=1.0, a=0.15, r=0.6)
    for bar in (1, 9, 17):
        s.note("bell", bell, nm("D6"), s.b(bar), 4, 0.7, ring=3.0, decay=1.0)

    phrase(s, "mbox", musicbox, 1, [
        "B4:1 D5:1 G5:2",
        "F#5:1 E5:1 D5:2",
        "E5:1 G5:1 B5:1.5 A5:0.5",
        "G5:3 E5:1",
        "B4:1 D5:1 G5:1.5 A5:0.5",
        "B5:1 A5:1 F#5:2",
        "E5:1 G5:1 C6:1.5 B5:0.5",
        "A5:3 r:1",
    ], vel=0.9)
    phrase(s, "strmel", strings, 9, [
        "G4:2 B4:2",
        "C5:2 E5:1 D5:1",
        "D5:3 B4:1",
        "A4:4",
        "B4:2 E5:2",
        "G5:2 E5:1 C5:1",
        "C5:1.5 B4:0.5 A4:1 C5:1",
        "D5:3 F#4:1",
    ], vel=0.95, gate=0.95, a=0.12, r=0.5)
    arp(s, "mbox2", musicbox, 9, B, [0, 2, 1, 2], 1.0, nm("G5"), n=3, vel=0.6)
    mel = [
        "B4:1 D5:1 G5:2",
        "F#5:1 A5:1 D6:2",
        "E5:1 G5:1 B5:1.5 A5:0.5",
        "G5:3 E5:1",
        "A5:1 C6:1 E6:1.5 D6:0.5",
        "D6:2 C6:1 A5:1",
        "B5:3 A5:1",
        "G5:2 F#5:2",
    ]
    phrase(s, "mbox", musicbox, 17, mel, vel=0.9)
    phrase(s, "strmel", strings, 17, mel, oct=-1, vel=0.75, gate=0.95, a=0.12, r=0.5)
    return s


# ═════════════════ AMB_ForestNight (☆) ═════════════════
def _band(x, lo=None, hi=None):
    """원형(끝과 처음이 이어지는) 대역 필터: 루프용 잡음에 사용"""
    X = np.fft.rfft(x)
    f = np.fft.rfftfreq(len(x), 1 / SR)
    w = np.ones_like(f)
    if lo:
        w *= 1.0 / (1.0 + (lo / np.maximum(f, 1e-3)) ** 4)
    if hi:
        w *= 1.0 / (1.0 + (f / hi) ** 4)
    return np.fft.irfft(X * w, len(x))


def _lfo(n, seed, ks=(1, 2, 3, 5)):
    """60초에 딱 맞게 반복되는 느린 크기 변화 (0~1)"""
    rng = np.random.default_rng(seed)
    t = np.arange(n) / n
    y = sum(rng.uniform(0.4, 1.0) * np.sin(2 * np.pi * k * t + rng.uniform(0, 2 * np.pi)) for k in ks)
    return (y - y.min()) / (y.max() - y.min())


def _chirp(f, pulses, plen=0.018, gap=0.013, seed=0):
    rng = np.random.default_rng(seed)
    n = int(pulses * (plen + gap) * SR)
    t = np.arange(n) / SR
    fj = f * (1 + rng.uniform(-0.01, 0.01))
    y = np.sin(2 * np.pi * fj * t) + 0.12 * np.sin(2 * np.pi * 2 * fj * t)
    e = np.zeros(n)
    pl = int(plen * SR)
    for k in range(pulses):
        st = int(k * (plen + gap) * SR)
        e[st:st + pl] = np.hanning(pl) * (1 - 0.12 * k)
    return (y * e).astype(np.float32)


def _hoot(dur, f0=370.0, seed=0):
    rng = np.random.default_rng(seed)
    n = int((dur + 0.15) * SR)
    t = np.arange(n) / SR
    f = f0 * (1 + 0.035 * np.sin(np.pi * np.clip(t / dur, 0, 1))) * (1 - 0.05 * np.clip(t / dur, 0, 1))
    ph = 2 * np.pi * np.cumsum(f) / SR
    y = np.sin(ph) + 0.12 * np.sin(2 * ph) + 0.04 * np.sin(3 * ph)
    br = np.convolve(rng.standard_normal(n), np.ones(30) / 30, mode="same")
    y = y + 0.9 * br * np.sin(ph * 0.5) ** 2
    e = np.minimum(1, t / 0.06) * np.clip((dur + 0.15 - t) / 0.2, 0, 1)
    return (y * e).astype(np.float32)


@song("AMB_ForestNight", -27, True,
      "60초 루프 · CC0 바람 루프(피치를 바꿔 이어 붙임) + 합성 돌풍·나뭇잎 바스락 + 합성 귀뚜라미 3마리 + 먼 부엉이(합성), 음악 없음",
      synth=["돌풍(필터 잡음)", "나뭇잎 바스락(잡음 알갱이)", "귀뚜라미(사인 펄스)", "부엉이(사인+숨소리)"])
def amb_forest_night():
    s = Song(60, 15, seed=91, tail=4.0, rt60=2.4, rev_lp=3500)
    n = int(round(s.length * SR))
    rng = np.random.default_rng(91)
    s.bus("windL", 0.55, -0.6, 0.1, af="lowpass=f=2200")
    s.bus("windR", 0.55, 0.6, 0.1, af="lowpass=f=2200")
    s.bus("gust", 0.5, 0.0, 0.12)
    s.bus("rustle", 0.25, 0.25, 0.2)
    s.bus("cricket1", 0.1995, -0.55, 0.3)
    s.bus("cricket2", 0.1596, 0.45, 0.35)
    s.bus("cricket3", 0.0998, 0.1, 0.5, af="lowpass=f=5000")
    s.bus("owl", 0.0337, 0.55, 0.75, af="lowpass=f=1500")

    gl = _lfo(n, 5)
    # 1) CC0 바람 루프를 피치를 바꿔 가며 겹쳐 이어 붙임 (끝 조각이 처음 조각과 겹쳐 루프)
    for bus, rates, step, ov, off in [("windL", [0.95, 0.88, 1.0, 0.92, 0.97, 0.9], 5.0, 0.8, 0),
                                      ("windR", [0.82, 0.78, 0.85, 0.8], 6.0, 1.0, 2)]:
        cnt = int(round(s.length / step))
        k = int(ov * SR)
        ramp = np.sin(np.linspace(0, np.pi / 2, k))
        for i in range(cnt):
            w = L("wind woosh loop.ogg", af=P(rates[(i + off) % len(rates)]), trim=False)
            need = int((step + ov) * SR)
            st0 = int(rng.uniform(0, max(1, len(w) - need)))
            seg = w[st0:st0 + need].astype(np.float64).copy()
            seg[:k] *= ramp
            seg[-k:] *= ramp[::-1]
            pos = int(round(i * step * SR))
            idx = (pos + np.arange(len(seg))) % n
            seg *= 0.55 + 0.45 * gl[idx]
            s.ev[bus].append((pos, seg.astype(np.float32), 1.0))
    # 2) 합성 돌풍: 원형 필터 잡음 × 느린 변화 (정확히 60초)
    g1 = _band(rng.standard_normal(n), 120, 900)
    g2 = _band(rng.standard_normal(n), 600, 2200)
    gust = g1 * (0.25 + 0.75 * gl ** 1.5) + 0.35 * g2 * (0.1 + 0.9 * _lfo(n, 6, (2, 3, 4)) ** 2)
    s.ev["gust"].append((0, (gust / np.sqrt(np.mean(gust ** 2)) * 0.1).astype(np.float32), 1.0))
    # 3) 나뭇잎 바스락: 바람이 셀수록 촘촘한 잡음 알갱이
    rus = np.zeros(n)
    t = 0.0
    while t < s.length:
        t += rng.exponential(1.0 / (2 + 10 * gl[int(t * SR) % n]))
        ln = int(rng.uniform(0.02, 0.09) * SR)
        pos = int(t * SR)
        idx = (pos + np.arange(ln)) % n
        rus[idx] += rng.standard_normal(ln) * np.hanning(ln) * rng.uniform(0.3, 1.0) * gl[pos % n]
    rus = _band(rus, 2000, 7500)
    s.ev["rustle"].append((0, (rus / (np.sqrt(np.mean(rus ** 2)) + 1e-9) * 0.1).astype(np.float32), 1.0))
    # 4) 귀뚜라미 3마리 (높이·박자·거리 다르게, 가끔 쉼)
    for bus, f, pulses, period, sd in [("cricket1", 4400, 3, 0.62, 1), ("cricket2", 4850, 4, 0.78, 2), ("cricket3", 3950, 2, 0.95, 3)]:
        r2 = np.random.default_rng(sd)
        t = r2.uniform(0, period)
        k = 0
        while t < s.length:
            if r2.random() < 0.06:
                t += r2.uniform(1.5, 4.0)
                continue
            s.ev[bus].append((int(t * SR), _chirp(f, pulses, seed=sd * 1000 + k), r2.uniform(0.75, 1.0)))
            t += period * r2.uniform(0.93, 1.08)
            k += 1
    # 5) 먼 부엉이: 두 번 (후—, 후후, 후—)
    for at, pat in [(13.0, [(0, 0.38), (0.62, 0.2), (0.86, 0.2), (1.25, 0.55)]), (41.5, [(0, 0.4), (0.7, 0.22), (0.95, 0.5)])]:
        for i, (off, d) in enumerate(pat):
            s.ev["owl"].append((int((at + off) * SR), _hoot(d, 370 - 6 * i, seed=int(at) + i), 1.0))
    return s


# ═════════════════ 징글 ═════════════════
@song("Jingle_DuelWin", -18, False, "150 BPM · C장조 · 약 3.5초 · 금관 팡파레 + 칩튠 아르페지오", max_len=3.8)
def jingle_duelwin():
    s = Song(150, 2, seed=61, tail=2.0, rt60=1.5)
    s.bus("lead", 0.692, 0.05, 0.25, af="lowpass=f=7000")
    s.bus("brass", 0.49, -0.15, 0.3, af="lowpass=f=6000")
    s.bus("arp", 0.628, 0.3, 0.25, af="lowpass=f=7000")
    s.bus("bass", 0.5, 0.0, 0.05)
    s.bus("drum", 0.5, 0.0, 0.15)
    s.bus("crash", 0.28, 0.2, 0.25)
    melody(s, "lead", pulse, 1, "G4:1/3 A4:1/3 B4:1/3 C5:0.75 r:0.25 E5:0.5 G5:0.5 C6:3", vel=0.95, gate=0.9,
           duty=0.5, d=0.2, s=0.7, vib=0.15, r=0.25)
    for m in chord_tones("C", nm("E4")):
        s.note("brass", brass, m, s.b(1, 1), 0.75, 0.8, 0.9)
        s.note("brass", brass, m, s.b(1, 3), 3, 0.9, 0.95, r=0.35)
    s.note("brass", brass, nm("C3"), s.b(1, 3), 3, 0.7, 0.95, r=0.35)
    t = 3.0
    tones = chord_tones("C", nm("C5"), 6)
    k = 0
    while t < 6.0 - 1e-6:
        s.note("arp", pulse, tones[k % 6], s.b(1, t), 0.25, 0.6 * (1 - 0.12 * (t - 3)), 0.6, duty=0.25, d=0.05, s=0.4)
        t += 0.25
        k += 1
    s.note("bass", tri, nm("C2"), s.b(1, 1), 0.75, 0.9)
    s.note("bass", tri, nm("C2"), s.b(1, 3), 3, 0.9, r=0.3)
    S, K = snare(200, 0.1), kick(150, 48, 0.3)
    for i in range(4):
        s.hit("drum", S, s.b(1, i * 0.25), 0.35 + 0.15 * i)
    s.hit("drum", K, s.b(1, 1), 0.9)
    s.hit("drum", K, s.b(1, 3), 1.0)
    s.hit("drum", taiko(90, 0.6), s.b(1, 3), 0.7)
    s.hit("crash", crash(1.4), s.b(1, 3), 1.0)
    return s


@song("Jingle_StageClear", -18, False, "140 BPM · F장조 · 약 4.5초 · 올라가는 선율 + 반짝이는 종", max_len=4.9)
def jingle_stageclear():
    s = Song(140, 3, seed=71, tail=2.0, rt60=1.8)
    s.bus("lead", 0.561, 0.05, 0.25, af="lowpass=f=7000")
    s.bus("glock", 0.494, -0.25, 0.4)
    s.bus("pad", 0.4, 0.0, 0.4, af="lowpass=f=3500")
    s.bus("bass", 0.315, 0.0, 0.05)
    s.bus("drum", 0.42, 0.0, 0.12)
    s.bus("crash", 0.24, 0.2, 0.25)
    s.bus("bell", 0.475, 0.3, 0.5)
    mel = "F5:0.5 G5:0.5 A5:0.5 C6:0.5 Bb5:0.5 C6:0.5 D6:0.5 F6:0.5 E6:1 C6:0.5 E6:0.5 F6:3"
    melody(s, "lead", pulse, 1, mel, vel=0.9, gate=0.85, duty=0.25, d=0.15, s=0.65, vib=0.12, r=0.3)
    melody(s, "glock", glock, 1, mel, vel=0.7)
    for (b, ln, sym), bn in zip([(0, 2, "F"), (2, 2, "Bb"), (4, 2, "C"), (6, 3, "F")], ["F2", "Bb2", "C3", "F2"]):
        for m in chord_tones(sym, nm("A3")):
            s.note("pad", strings, m, s.b(1, b), ln, 0.7, 1.0, a=0.05, r=0.5)
        s.note("bass", tri, nm(bn), s.b(1, b), ln, 0.85, 0.9)
    for i, m in enumerate(["A6", "C7", "F7", "A7"]):
        s.note("bell", glock, nm(m), s.b(1, 6 + i * 0.25), 1, 0.55 - 0.08 * i)
    s.note("bell", bell, nm("F5"), s.b(1, 6), 3, 0.6, ring=2.0, decay=1.8)
    K, S, H = kick(150, 50, 0.25), snare(210, 0.1), hat()
    for b in (0, 2, 4, 6):
        s.hit("drum", K, s.b(1, b), 0.85)
    for b in (1, 3, 5):
        s.hit("drum", S, s.b(1, b), 0.7)
    for b in np.arange(0, 6, 0.5):
        s.hit("drum", H, s.b(1, b), 0.35)
    s.hit("crash", crash(1.6), s.b(1, 6), 1.0)
    return s


@song("Jingle_GameOver", -21, False, "84 BPM · A단조 · 약 4.5초 · 천천히 내려가는 오르골·플루트 선율 + 현악", max_len=4.9)
def jingle_gameover():
    s = Song(84, 2, seed=81, tail=2.5, rt60=2.4, rev_lp=4000)
    s.bus("mbox", 0.629, -0.1, 0.45)
    s.bus("flute", 0.35, 0.15, 0.4)
    s.bus("pad", 0.4, 0.0, 0.5, af="lowpass=f=2200")
    s.bus("bass", 0.284, 0.0, 0.08, af="lowpass=f=600")
    mel = "E5:1 D5:1 C5:1 B4:1 A4:1.5"
    melody(s, "mbox", musicbox, 1, mel, vel=0.9)
    melody(s, "flute", flute, 1, mel, vel=0.75, gate=0.95, vib=0.12)
    for b, ln, sym, bn in [(0, 1, "Am", "A2"), (1, 1, "Dm/F", "F2"), (2, 1, "Am/E", "E2"), (3, 1, "E", "E2"), (4, 1.5, "Am", "A1")]:
        for m in chord_tones(sym.split("/")[0], nm("A3")):
            s.note("pad", strings, m, s.b(1, b), ln, 0.65, 1.0, a=0.12, r=0.6 if b < 4 else 1.0)
        s.note("bass", tri, nm(bn), s.b(1, b), ln, 0.8, 0.95, steps=0, r=0.3)
    return s


# ═════════════════ 실행 ═════════════════
def render_one(name, out_dir):
    meta = SONGS[name]
    s = meta["fn"]()
    st = s.render(loop=meta["loop"])
    if meta["loop"]:
        st = master(st, meta["target"], loop=True)
    else:
        st = trim_end(st, -50)
        if meta["max_len"] and st.shape[1] > int(meta["max_len"] * SR):
            st = st[:, : int(meta["max_len"] * SR)]
        st = master(st, meta["target"], loop=False, fade_out=0.6)
    path = os.path.join(out_dir, name + ".ogg")
    save_ogg(path, st)
    seam = float(np.max(np.abs(st[:, 0] - st[:, -1]))) if meta["loop"] else 0.0
    pk = 20 * np.log10(np.max(np.abs(st)) + 1e-12)
    print(f"{name:20s} {st.shape[1] / SR:6.1f}s  peak {pk:6.2f} dBFS  loud {loudness(st):6.1f}  seam {seam:.4f}", flush=True)
    return path, st.shape[1] / SR


def main():
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    install = "--install" in sys.argv
    force = "--force" in sys.argv
    names = args or list(SONGS)
    bad = [n for n in names if n not in SONGS]
    if bad:
        sys.exit("모르는 이름: " + ", ".join(bad))
    out_dir = INSTALL if install else PREVIEW
    os.makedirs(out_dir, exist_ok=True)
    meta = {}
    if os.path.exists(MARK):
        with open(MARK, encoding="utf-8") as f:
            meta = json.load(f)
    for name in names:
        path = os.path.join(out_dir, name + ".ogg")
        if install and os.path.exists(path) and not (force and name in meta):
            print("이미 있어서 건너뜀:", name)
            continue
        reset_usage()
        prev = os.path.join(PREVIEW, name + ".ogg")
        if install and "--from-preview" in sys.argv and os.path.exists(prev):
            # 미리 들어본 파일을 그대로 넣기 (재료 기록을 위해 곡 데이터만 다시 만듦)
            import shutil
            SONGS[name]["fn"]()
            shutil.copyfile(prev, path)
            dur = float(subprocess.run(["ffprobe", "-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", prev],
                                       capture_output=True, text=True).stdout.strip() or 0)
            print(f"{name:20s} 미리듣기 파일 그대로 넣음 ({dur:.1f}s)")
        else:
            _, dur = render_one(name, out_dir)
        used = list(USED)
        if install:
            srcs = read_sources()
            meta[name] = dict(file=f"BGM/{name}.ogg", method="가공" if used else "합성",
                              how=f"Tools/AudioGen/bgm_songs.py 의 {SONGS[name]['fn'].__name__}()"
                                  + (" — 직접 작곡한 음표 데이터 + 직접 만든 합성기(musickit.py)" if not used else ""),
                              mods=SONGS[name]["desc"]
                                   + ("; 끝과 처음이 이어지는 루프(끝 울림을 앞에 겹쳐 이음새 없앰)" if SONGS[name]["loop"] else "")
                                   + "; 크기 맞춤(최대 -1 dBFS), 44.1kHz 스테레오 ogg",
                              sources=[dict(file=fn, id=sid, title=srcs[sid]["title"], author=srcs[sid]["author"],
                                            license=srcs[sid]["license"], page=srcs[sid]["page"]) for fn, sid in used],
                              synth=SONGS[name]["synth"], dur=round(dur, 2))
    if install:
        os.makedirs(os.path.dirname(MARK), exist_ok=True)
        with open(MARK, "w", encoding="utf-8") as f:
            json.dump(meta, f, ensure_ascii=False, indent=1)


if __name__ == "__main__":
    main()
