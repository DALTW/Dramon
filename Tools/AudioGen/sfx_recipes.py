"""효과음 레시피: ★ 55개 + ☆ 24개 (가져오기·가공·합성).

사용법 (dramon 폴더에서):
    python3 Tools/AudioGen/sfx_recipes.py                 # 없는 파일만 만들기
    python3 Tools/AudioGen/sfx_recipes.py --force         # 이 스크립트가 만든 파일 다시 만들기
    python3 Tools/AudioGen/sfx_recipes.py Cry_Ember ...   # 일부만

- 결과: Assets/Dramon/Audio/SFX/<분류>/<이름>.wav (44.1kHz · 16bit · 모노, 최대 -1 dBFS)
- 기록: Tools/AudioGen/credits/sfx_star.json → build_credits.py가 CREDITS.md로 정리
- 레시피 한 개 = 함수 한 개. 레이어(소리, 시작 초, 상대 크기 dB)를 겹친 뒤 finish2로 다듬음.
- 원본 파일은 _AudioRaw/src (출처는 _AudioRaw/sources.tsv)
"""
import json
import os
import sys

import numpy as np

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from audiolib import SR, mix, save_wav, features  # noqa: E402
from sfxkit import (L, P, ff, cut, seg_loud, env, loop_to, norm, sparkle, bell, rumble, thump,  # noqa: E402
                    square_ding, tone_fall, white_burst, pad_tone, hum, rip, finish2, reset_usage, USED, SYNTH,
                    read_sources, ROOT, HERE)

OUT = os.path.join(ROOT, "Assets", "Dramon", "Audio", "SFX")
MARK = os.path.join(HERE, "credits", "sfx.json")

R = {}

# 분류별 체감 크기 (active RMS, dBFS)
LOUD = dict(UI=-21, Card=-21, Forest=-20, Encounter=-17, Hero=-17, Hit=-16, Dragon=-16, Boss=-15, Shop=-19,
            Status=-18, Faint=-24, Soft=-27, UIsoft=-22)


def recipe(name, cat, loud, max_len=None, method="가공", mods="", gr=7.0):
    """gr = 리미터가 최대로 누를 수 있는 양(dB). 바위·충돌처럼 튀는 소리는 크게."""
    def deco(fn):
        R[name] = dict(fn=fn, cat=cat, loud=LOUD[loud], max_len=max_len, method=method, mods=mods, gr=gr)
        return fn
    return deco


G = "footstep_grass_00{}.ogg"

# ═════════════ Forest ═════════════


@recipe("SFX_Tile_Open", "Forest", "Forest", 0.24, "가공", "풀 밟는 소리 앞 0.22초만 사용, 저음 깎음(200Hz)")
def tile_open():
    return cut(L(G.format(0), af="highpass=f=200"), 0.22)


@recipe("SFX_Tile_OpenChain", "Forest", "Forest", 0.62, "가공",
        "풀 소리 4개를 0.11초 간격으로 겹침, 뒤로 갈수록 피치 올림(+6%씩), 저음 깎음")
def tile_chain():
    lay = []
    for i, k in enumerate([1, 2, 3, 4]):
        s = cut(L(G.format(k), af=f"highpass=f=220,{P(1 + 0.06 * i)}"), 0.2)
        lay.append((s, 0.11 * i, -1.2 * i))
    return mix(lay)


@recipe("SFX_Lemon_Place", "Forest", "Forest", 0.3, "가공", "피치 +10%(밝게), 0.3초로 자름")
def lemon_place():
    return cut(L("squishpop.mp3", af=P(1.1)), 0.3)


@recipe("SFX_Lemon_Wrong", "Forest", "Forest", 1.0, "가공",
        "오답 버즈 2번(두 번째 피치 -10%) + 으르렁 피치 -18%·저역 통과, 겹침")
def lemon_wrong():
    b1 = L("error_008.ogg")
    b2 = L("error_008.ogg", af=P(0.9))
    growl = L("troll_01.ogg", af=f"{P(0.82)},lowpass=f=2500")
    return mix([(b1, 0.0, 0), (b2, 0.14, -1), (growl, 0.33, 1)])


@recipe("SFX_Marking_Complete", "Forest", "Forest", 1.25, "가공", "파워업 소리 + 합성 반짝임(0.55초부터)")
def marking_complete():
    up = L("powerUp1.ogg")
    sp = sparkle(n=5, base=1568, ratio=1.19, gap=0.07, each=0.35)
    return mix([(up, 0, 0), (sp, 0.55, -7)])


@recipe("SFX_Nest_Enter", "Forest", "Forest", 0.85, "가공",
        "금속 톡 + 바위 굴러감(피치 -30%·저역 통과) + 합성 땅울림")
def nest_enter():
    tap = L("impactMetal_light_000.ogg")
    rock = L("bfh1_rock_falling_02.ogg", af=f"{P(0.7)},lowpass=f=1500")
    rb = env(rumble(0.75, fc=85), [(0, 0), (0.12, 1), (0.5, 0.8), (0.75, 0)])
    return mix([(tap, 0, 0), (rb, 0.06, -1), (rock, 0.1, -6)])


# ═════════════ Encounter ═════════════


@recipe("SFX_Encounter_Flash", "Encounter", "Encounter", 0.5, "가공",
        "주먹 타격 피치 -20% + 잽 소리 앞 0.45초(저음 깎음) + 합성 번쩍임 노이즈")
def enc_flash():
    hit = L("impactPunch_heavy_000.ogg", af=P(0.8))
    zap = cut(L("zap1.ogg", af="highpass=f=300"), 0.45, fo=0.12)
    fl = white_burst(0.14, hp=3500)
    return mix([(hit, 0, 0), (zap, 0.0, -4), (fl, 0, -5)])


@recipe("SFX_Encounter_Wipe", "Encounter", "Encounter", 0.52, "가공",
        "바람 소리 중 가장 큰 0.5초를 부풀었다 줄게(엔벨로프) + 휙 소리 2개 피치 -30%/-20%")
def enc_wipe():
    w = env(seg_loud(L("wind woosh loop.ogg", af="highpass=f=200"), 0.5), [(0, 0), (0.25, 1), (0.5, 0)])
    s1 = L("swish-9.wav", af=P(0.7))
    s2 = L("swish-6.wav", af=P(0.8))
    return mix([(norm(w), 0, 0), (s1, 0.1, -2), (s2, 0.2, -5)])


@recipe("SFX_Nest_Rumble", "Encounter", "Encounter", 1.25, "가공",
        "합성 땅울림 + 바위 떨어짐 2개·바위 깨짐 겹침(하나는 피치 -20%), 튀는 부분 눌러 줌", gr=10)
def nest_rumble():
    rb = env(rumble(1.25, fc=75, seed=11), [(0, 0), (0.15, 1), (0.9, 0.9), (1.25, 0)])
    r1 = L("bfh1_rock_falling_01.ogg")
    r2 = L("bfh1_rock_breaking_01.ogg")
    r3 = L("bfh1_rock_falling_03.ogg", af=P(0.8))
    return mix([(rb, 0, 0), (r1, 0.1, -3), (r2, 0.45, -5), (r3, 0.7, -7)])


# ═════════════ Dragon: 울음 10종 (각 1~1.5초) ═════════════


@recipe("Cry_Ember", "Dragon", "Dragon", 1.45, "가공",
        "포효 피치 -10%·6kHz 위 깎음 + 불붙는 소리 + 불 소리 가장 큰 구간(2kHz 위만, 타닥거림)")
def cry_ember():
    roar = L("roar_05.ogg", af=f"{P(0.9)},lowpass=f=6000")
    flame = L("flame_0.ogg")
    crack = env(seg_loud(L("fire_sound_effect_0.mp3", af="highpass=f=2000"), 1.3), [(0, 0), (0.1, 1), (1.1, 1), (1.3, 0)])
    return mix([(roar, 0.04, 0), (flame, 0, -5), (norm(crack), 0, -11)])


@recipe("Cry_Forest", "Dragon", "Dragon", 1.5, "가공",
        "괴물 울음 피치 -20%·2.5kHz 위 깎음(깊고 나무 같은 느낌)·숲 에코 + 옷 스침·풀 소리(잎사귀)")
def cry_forest():
    roar = L("monster_07.ogg", af=f"{P(0.8)},lowpass=f=2500,apad=pad_dur=0.6,aecho=0.8:0.55:90|170:0.4|0.25")
    leaf1 = L("cloth1.ogg", af="highpass=f=500")
    leaf2 = cut(L(G.format(2), af="highpass=f=400"), 0.3)
    return mix([(roar, 0, 0), (leaf1, 0.05, -10), (leaf2, 0.45, -11)])


@recipe("Cry_Storm", "Dragon", "Dragon", 1.3, "가공",
        "날카로운 비명 피치 +5%·300Hz 아래 깎음 + 전기 지직 루프 2번·전기 스냅 루프 구간(둘 다 8kHz 위 깎음)")
def cry_storm():
    scr = L("monster_01.ogg", af=f"{P(1.05)},highpass=f=300")
    cr = L("crackleelectricityloop.wav", af="lowpass=f=8000", trim=False)
    crk = loop_to(cr, 1.1)
    snap = env(seg_loud(L("snaploop.wav", af="lowpass=f=8000"), 1.0), [(0, 0), (0.05, 1), (0.8, 1), (1.0, 0)])
    return mix([(scr, 0, 0), (norm(crk), 0.02, -10), (norm(snap), 0.1, -12)])


@recipe("Cry_Shadow", "Dragon", "Dragon", 1.35, "가공",
        "쉿 하는 울음 피치 -25%·4kHz 위 깎음 + 에코 2겹 + 낮게 늘인 바람(피치 -40%)")
def cry_shadow():
    hiss = L("monster_02.ogg", af=f"{P(0.75)},lowpass=f=4000,apad=pad_dur=0.6,aecho=0.8:0.6:110|230:0.45|0.3")
    wind = env(seg_loud(L("wind woosh loop.ogg", af=f"{P(0.6)},lowpass=f=1200"), 1.3), [(0, 0), (0.3, 1), (1.3, 0)])
    return mix([(hiss, 0, 0), (norm(wind), 0, -10)])


@recipe("Cry_Gold", "Dragon", "Dragon", 1.35, "가공",
        "포효에 플랜저(금속 느낌) + 짧은 에코 + 무거운 종 소리(800Hz 아래 깎음) + 합성 종(880Hz)")
def cry_gold():
    roar = L("roar_04.ogg", af="flanger=delay=3:depth=4:regen=30:speed=0.7,apad=pad_dur=0.4,aecho=0.8:0.5:70:0.3")
    ring = L("impactBell_heavy_001.ogg", af="highpass=f=800")
    b = bell(880, 1.1, decay=3.5)
    return mix([(roar, 0, 0), (ring, 0.03, -13), (b, 0.05, -18)])


@recipe("Cry_Frost", "Dragon", "Dragon", 1.35, "가공",
        "포효 피치 +8%·500Hz 아래 깎음·코러스(차가운 공기) + 얼음 깨짐 2개 + 높은 바람")
def cry_frost():
    roar = L("roar_06.ogg", af=f"{P(1.08)},highpass=f=500,chorus=0.6:0.9:50|60:0.4|0.32:0.25|0.4:2|1.3")
    ice1 = L("LedasLuzta.ogg")
    ice2 = L("LedasLuzta4.ogg")
    air = env(seg_loud(L("wind woosh loop.ogg", af="highpass=f=1500"), 1.2), [(0, 0), (0.2, 1), (1.2, 0)])
    return mix([(roar, 0, 0), (ice1, 0.25, -9), (ice2, 0.6, -11), (norm(air), 0, -13)])


@recipe("Cry_Toxic", "Dragon", "Dragon", 1.3, "가공",
        "괴물 울음 피치 -8%·트레몰로(꿀렁임) + 거품 루프 구간 + 슬라임 소리")
def cry_toxic():
    roar = L("monster_06.ogg", af=f"{P(0.92)},tremolo=f=13:d=0.55")
    bub = env(seg_loud(L("bubbles-loop1-amp.wav"), 1.15), [(0, 0), (0.1, 1), (0.9, 1), (1.15, 0)])
    slime = L("slime_01.ogg")
    return mix([(roar, 0, 0), (norm(bub), 0, -8), (slime, 0.5, -9)])


@recipe("Cry_Tide", "Dragon", "Dragon", 1.4, "가공",
        "괴물 울음 피치 -20%·3kHz 위 깎음(깊게) + 파도 소리 구간 + 물 튀김")
def cry_tide():
    roar = L("monster-8.wav", af=f"{P(0.8)},lowpass=f=3000")
    wave = env(seg_loud(L("wave_01_cc0-11505__transitking__wavesound.flac"), 1.3), [(0, 0), (0.2, 1), (1.3, 0)])
    spl = L("cannon_miss_0.ogg")
    return mix([(roar, 0, 0), (norm(wave), 0, -7), (cut(spl, 0.9), 0.25, -10)])


@recipe("Cry_Stone", "Dragon", "Dragon", 1.5, "가공",
        "깊은 포효 중 가장 큰 1.3초를 피치 -15% + 바위 굴러감 + 바위 깨짐 피치 -30%(갈리는 소리) + 합성 땅울림")
def cry_stone():
    roar = seg_loud(L("monster_roar.wav", af=P(0.85)), 1.45)
    roar = env(roar, [(0, 0), (0.04, 1), (1.2, 1), (1.45, 0)])
    rock = L("bfh1_rock_falling_04.ogg")
    grind = L("bfh1_rock_breaking_02.ogg", af=P(0.7))
    rb = env(rumble(1.4, fc=60, seed=21), [(0, 0), (0.2, 1), (1.4, 0)])
    return mix([(norm(roar), 0, 0), (rock, 0.2, -7), (grind, 0.6, -9), (rb, 0, -6)])


@recipe("Cry_Crystal", "Dragon", "Dragon", 1.3, "가공",
        "울부짖음 피치 +15%(높게) + 에코 3겹(울림) + 유리 부딪힘 + 유리 핑 + 합성 종 2개(2093·3136Hz, 길게 울림)")
def cry_crystal():
    howl = L("howl.ogg", af=f"{P(1.15)},apad=pad_dur=0.7,aecho=0.8:0.75:80|160|240:0.5|0.35|0.25")
    g1 = L("impactGlass_light_000.ogg")
    g2 = L("glass_001.ogg")
    b1 = bell(2093, 1.25, decay=2.2)
    b2 = bell(3136, 1.0, decay=2.8)
    return mix([(howl, 0, 0), (g1, 0, -7), (g2, 0.3, -9), (b1, 0.05, -12), (b2, 0.4, -15)])


# ═════════════ Battle ═════════════


@recipe("SFX_Card_Draw", "Battle", "Card", 0.24, "가공", "앞 0.22초만 사용(끝 페이드)")
def card_draw():
    return cut(L("card-slide-4.ogg"), 0.22, fo=0.06)


@recipe("SFX_Card_Play", "Battle", "Card", 0.32, "가공", "카드 내려놓기 앞 0.3초 + 합성 반짝임 3음")
def card_play():
    c = cut(L("card-place-2.ogg"), 0.3, fo=0.08)
    sp = sparkle(n=3, base=2637, ratio=1.26, gap=0.035, each=0.16, seed=4)
    return mix([(c, 0, 0), (sp, 0.04, -13)])


@recipe("SFX_Card_NoEnergy", "Battle", "Card", 0.3, "가공",
        "부드러운 쿵 + 오류음 피치 -20%·1.5kHz 위 깎음(둔하게)")
def card_noenergy():
    th = L("impactSoft_medium_000.ogg")
    er = L("error_005.ogg", af=f"{P(0.8)},lowpass=f=1500")
    return mix([(th, 0, 0), (er, 0.01, -4)])


@recipe("SFX_Turn_Start", "Battle", "Card", 0.5, "가져옴", "앞뒤 무음 자름, 크기 맞춤")
def turn_start():
    return L("confirmation_002.ogg")


@recipe("SFX_Turn_End", "Battle", "Card", 0.55, "가공", "무거운 종 피치 -15%·2.5kHz 위 깎음(부드럽게), 0.55초로 자름")
def turn_end():
    return cut(L("impactBell_heavy_002.ogg", af=f"{P(0.85)},lowpass=f=2500"), 0.55, fo=0.2)


@recipe("SFX_Hero_Slash", "Battle", "Hero", 0.38, "가공",
        "휙 소리 + 칼로 베는 소리 앞 0.3초 + 금속 톡 피치 +30%·2kHz 아래 깎음(칼날 울림)")
def hero_slash():
    sw = L("swish-9.wav")
    sl = cut(L("knifeSlice.ogg"), 0.3)
    ring = L("impactMetal_light_002.ogg", af=f"{P(1.3)},highpass=f=2000")
    return mix([(sw, 0, 0), (sl, 0.03, -2), (ring, 0.07, -10)])


@recipe("SFX_Hero_Block", "Battle", "Hero", 0.42, "가공",
        "무거운 금속 타격 + 무거운 판 타격 + 종 소리(800Hz 아래 깎음) 겹침")
def hero_block():
    m = L("impactMetal_heavy_000.ogg")
    p = L("impactPlate_heavy_000.ogg")
    ring = cut(L("impactBell_heavy_000.ogg", af="highpass=f=800"), 0.38, fo=0.15)
    return mix([(m, 0, 0), (p, 0, -4), (ring, 0.005, -11)])


@recipe("SFX_Hero_Roll", "Battle", "Hero", 0.45, "가공",
        "휙 소리 피치 -40%(느리고 묵직하게) + 옷 스침 + 풀 소리")
def hero_roll():
    sw = L("swish-4.wav", af=P(0.6))
    cl = cut(L("cloth2.ogg"), 0.35)
    gr = cut(L(G.format(3), af="highpass=f=250"), 0.2)
    return mix([(sw, 0, 0), (cl, 0.05, -3), (gr, 0.2, -5)])


@recipe("SFX_Hero_LemonThrow", "Battle", "Hero", 0.5, "가공", "휙 소리 피치 -20% 뒤에 철퍽 소리 겹침")
def hero_lemon_throw():
    sw = L("swish-2.wav", af=P(0.8))
    sp = L("squishsplat_impact.mp3")
    return mix([(sw, 0, -1), (sp, 0.2, 0)])


@recipe("SFX_Hero_LemonSqueeze", "Battle", "Hero", 0.55, "가공", "짜는 소리 + 짧은 짜는 소리 피치 +30%(물방울)")
def hero_lemon_squeeze():
    a = L("squish_03.mp3")
    b = L("squish_05.mp3", af=P(1.3))
    return mix([(a, 0, 0), (b, 0.32, -6)])


@recipe("SFX_Hero_Herb", "Battle", "Hero", 0.65, "가공", "옷 스침(500Hz 아래 깎음) + 풀 소리 + 합성 반짝임 5음")
def hero_herb():
    cl = cut(L("cloth1.ogg", af="highpass=f=500"), 0.4)
    gr = cut(L(G.format(4), af="highpass=f=300"), 0.25)
    sp = sparkle(n=5, base=1319, ratio=1.19, gap=0.06, each=0.25, seed=9)
    return mix([(cl, 0, 0), (gr, 0.02, -4), (sp, 0.15, -6)])


@recipe("SFX_Hero_Hit", "Battle", "Hero", 0.3, "가져옴", "앞뒤 무음 자름, 0.3초로 자름, 크기 맞춤")
def hero_hit():
    return cut(L("impactPunch_medium_000.ogg"), 0.3, fo=0.08)


@recipe("SFX_Hero_Defeat", "Battle", "Hero", 1.05, "가공",
        "부드러운 무거운 타격 + 떨어지는 소리 + 합성 낮은 음(110→50Hz 하강)")
def hero_defeat():
    th = L("impactSoft_heavy_000.ogg")
    fa = L("bfh1_falling_01.ogg", af="lowpass=f=3000")
    lo = tone_fall(110, 50, 0.95)
    return mix([(fa, 0, -6), (th, 0.05, 0), (lo, 0.08, -5)])


@recipe("SFX_Hit_Dragon", "Battle", "Hit", 0.38, "가공", "무거운 주먹 타격 + 곡괭이 타격 앞 0.3초(바삭함) 겹침")
def hit_dragon():
    p = L("impactPunch_heavy_001.ogg")
    m = cut(L("impactMining_000.ogg"), 0.3)
    return mix([(p, 0, 0), (m, 0, -3)])


@recipe("SFX_Block_Absorb", "Battle", "Hero", 0.38, "가공",
        "가벼운 판 타격 3kHz 위 깎음(둔하게) + 위상 상승음 앞 0.3초(1.5kHz 아래 깎음, 반짝임)")
def block_absorb():
    pl = L("impactPlate_light_000.ogg", af="lowpass=f=3000")
    ph = cut(L("phaserUp1.ogg", af="highpass=f=1500"), 0.3, fo=0.1)
    return mix([(pl, 0, 0), (ph, 0.02, -9)])


@recipe("SFX_Dragon_Claw", "Battle", "Hit", 0.42, "가공", "휙 소리 피치 -25% + 긁는 소리 피치 -40%")
def dragon_claw():
    sw = L("swish-1.wav", af=P(0.75))
    sc = L("scratch_001.ogg", af=P(0.6))
    return mix([(sw, 0, 0), (sc, 0.07, -4)])


@recipe("SFX_Dragon_Defeat", "Battle", "Dragon", 1.6, "가공",
        "포효 피치 -30%·저역 통과·뒤로 갈수록 작게 + 부드러운 무거운 타격 피치 -20% + 합성 북(쿵)")
def dragon_defeat():
    roar = L("roar_02.ogg", af=f"{P(0.7)},lowpass=f=3500")
    roar = env(roar, [(0, 1), (0.5, 1), (1.2, 0.2), (1.3, 0)])
    th = L("impactSoft_heavy_001.ogg", af=P(0.8))
    kick = thump(75, 34, 0.35)
    return mix([(roar, 0, 0), (th, 1.12, 4), (kick, 1.12, 2)])


@recipe("SFX_Loot_Drop", "Battle", "Card", 0.62, "가공", "칩 쌓기·칩 놓기·칩 부딪힘 차례로 겹침 + 합성 반짝임")
def loot_drop():
    a = L("chips-stack-1.ogg")
    b = L("chip-lay-2.ogg")
    c = L("chips-collide-2.ogg")
    sp = sparkle(n=4, base=2349, ratio=1.12, gap=0.09, each=0.2, seed=12)
    return mix([(a, 0, 0), (b, 0.13, -2), (c, 0.26, -4), (sp, 0.05, -10)])


# ═════════════ Dragon: 숨결 10종 (각 0.8~1.2초) ═════════════


@recipe("SFX_Breath_Ember", "Dragon", "Dragon", 1.2, "가공",
        "불 소리 가장 큰 1.1초에 확 커졌다 줄어드는 엔벨로프 + 불붙는 소리 + 합성 땅울림(낮은 화염)")
def breath_ember():
    fire = env(seg_loud(L("fire_sound_effect_0.mp3"), 1.15), [(0, 0), (0.08, 1), (0.8, 0.8), (1.15, 0)])
    flame = L("flame_0.ogg")
    body = env(rumble(1.1, fc=140, seed=31), [(0, 0), (0.06, 1), (1.1, 0)])
    return mix([(norm(fire), 0, 0), (flame, 0, -2), (body, 0, -6)])


@recipe("SFX_Breath_Forest", "Dragon", "Dragon", 1.1, "가공",
        "침 뱉는 소리(포자 터짐) + 바람 피치 +20%·300Hz 아래 깎음 + 풀 소리 3번")
def breath_forest():
    puff = L("spit_01.ogg")
    wind = env(seg_loud(L("wind woosh loop.ogg", af=f"{P(1.2)},highpass=f=300"), 1.0), [(0, 0), (0.1, 1), (1.0, 0)])
    lay = [(puff, 0, -2), (norm(wind), 0, 0)]
    for i, k in enumerate([0, 1, 2]):
        lay.append((cut(L(G.format(k), af=f"highpass=f=400,{P(1.1 + 0.05 * i)}"), 0.22), 0.2 + 0.2 * i, -6))
    return mix(lay)


@recipe("SFX_Breath_Storm", "Dragon", "Dragon", 1.2, "가공",
        "전기 타격 + 전기 폭발 가장 큰 구간 1.5kHz 위 깎음(천둥) + 전기 지직 루프(8kHz 위 깎음)")
def breath_storm():
    zap = cut(L("hit.wav"), 0.9)
    th = env(seg_loud(L("deathboom.wav", af="lowpass=f=1500"), 1.0), [(0, 0), (0.03, 1), (1.0, 0)])
    cr = loop_to(L("crackleelectricityloop.wav", af="lowpass=f=8000", trim=False), 1.0)
    return mix([(zap, 0, 0), (norm(th), 0.12, -2), (norm(cr), 0, -7)])


@recipe("SFX_Breath_Shadow", "Dragon", "Dragon", 1.2, "가공",
        "바람 피치 -40%·1.5kHz 위 깎음·플랜저·에코 + 휙 소리 뒤집어서(빨려 드는 소리)")
def breath_shadow():
    wind = seg_loud(L("wind woosh loop.ogg", af=f"{P(0.6)},lowpass=f=1500"), 1.1)
    wind = ff(norm(env(wind, [(0, 0), (0.15, 1), (0.9, 1), (1.1, 0)])),
              "flanger=delay=5:depth=6:speed=0.4,aecho=0.8:0.6:120:0.4")
    rev = L("swish-13.wav", af=f"areverse,{P(0.6)}")
    return mix([(norm(wind), 0, 0), (rev, 0, -6)])


@recipe("SFX_Breath_Gold", "Dragon", "Dragon", 1.2, "가공",
        "레이저 피치 -10%·코러스 + 무거운 종 + 합성 반짝임")
def breath_gold():
    beam = cut(L("laser4.ogg", af=f"{P(0.9)},chorus=0.5:0.9:40|55:0.4|0.3:0.3|0.5:1.5|1.1"), 1.05, fo=0.2)
    ring = L("impactBell_heavy_003.ogg")
    sp = sparkle(n=6, base=1760, ratio=1.12, gap=0.12, each=0.3, seed=14)
    return mix([(beam, 0, 0), (ring, 0, -5), (sp, 0.1, -11)])


@recipe("SFX_Breath_Frost", "Dragon", "Dragon", 1.2, "가공",
        "얼음 주문 소리 가장 큰 1.1초 + 얼음 깨짐 + 높은 바람(2kHz 아래 깎음)")
def breath_frost():
    fz = env(seg_loud(L("freeze.wav"), 1.1), [(0, 0), (0.04, 1), (0.9, 1), (1.1, 0)])
    ice = L("LedasLuzta2.ogg")
    air = env(seg_loud(L("wind woosh loop.ogg", af="highpass=f=2000"), 1.1), [(0, 0), (0.2, 1), (1.1, 0)])
    return mix([(norm(fz), 0, 0), (ice, 0.5, -6), (norm(air), 0, -11)])


@recipe("SFX_Breath_Toxic", "Dragon", "Dragon", 1.15, "가공",
        "거품 루프 구간 + 침 뱉는 소리(분사) + 불 소리 3kHz 아래 깎음(치익) + 슬라임")
def breath_toxic():
    bub = env(seg_loud(L("bubbles-loop2-amp.wav"), 1.1), [(0, 0), (0.08, 1), (0.85, 1), (1.1, 0)])
    spray = L("spit_02.ogg")
    sz = env(seg_loud(L("fire_sound_effect_0.mp3", af="highpass=f=3000"), 1.0), [(0, 0), (0.1, 1), (1.0, 0)])
    sl = L("slime_03.ogg")
    return mix([(norm(bub), 0, -1), (spray, 0, -2), (norm(sz), 0.05, -10), (sl, 0.4, -8)])


@recipe("SFX_Breath_Tide", "Dragon", "Dragon", 1.2, "가공", "바다 물 튀김 + 파도 소리 가장 큰 1초")
def breath_tide():
    spl = L("cannon_miss_0.ogg")
    wave = env(seg_loud(L("wave_02_cc0-11505__transitking__wavesound.flac"), 1.0), [(0, 0), (0.1, 1), (1.0, 0)])
    return mix([(cut(spl, 1.15), 0, 0), (norm(wave), 0.08, -4)])


@recipe("SFX_Breath_Stone", "Dragon", "Dragon", 1.2, "가공",
        "바위 떨어짐 2개 + 바위 깨짐 + 합성 땅울림, 튀는 부분 눌러 줌", gr=10)
def breath_stone():
    r1 = L("bfh1_rock_falling_05.ogg")
    r2 = L("bfh1_rock_falling_06.ogg")
    br = L("rock_break_0.ogg")
    rb = env(rumble(1.15, fc=70, seed=41), [(0, 0), (0.1, 1), (1.15, 0)])
    return mix([(rb, 0, -3), (r1, 0, 0), (r2, 0.25, -1), (br, 0.5, -2)])


@recipe("SFX_Breath_Crystal", "Dragon", "Dragon", 1.2, "가공",
        "유리 깨짐 앞 1.1초 + 유리 조각 깨짐 + 무거운 유리 타격 + 합성 종(2637Hz)")
def breath_crystal():
    gb = cut(L("glass_breaking.wav"), 1.1, fo=0.2)
    g2 = L("bfh1_glass_breaking_01.ogg")
    gh = L("impactGlass_heavy_000.ogg")
    b = bell(2637, 0.8, decay=5)
    return mix([(gh, 0, -4), (gb, 0.02, 0), (g2, 0.2, -5), (b, 0.03, -12)])


# ═════════════ Boss ═════════════


@recipe("SFX_Boss_Appear", "Boss", "Boss", 2.6, "가공",
        "합성 땅울림(점점 커짐) + 바위 떨어짐 2개 + 깊은 포효 가장 큰 1.6초 피치 -20%·에코")
def boss_appear():
    rb = env(rumble(2.6, fc=65, seed=51), [(0, 0), (0.8, 1), (2.0, 0.8), (2.6, 0)])
    r1 = L("bfh1_rock_falling_07.ogg")
    r2 = L("bfh1_rock_falling_08.ogg")
    roar = seg_loud(L("monster_roar.wav", af=P(0.8)), 1.6)
    roar = ff(norm(env(roar, [(0, 0), (0.05, 1), (1.3, 1), (1.6, 0)])), "apad=pad_dur=0.5,aecho=0.8:0.6:140|280:0.4|0.25")
    return mix([(rb, 0, -2), (r1, 0.2, -6), (r2, 0.55, -7), (norm(roar), 0.75, 0)])


@recipe("SFX_Boss_Rage", "Boss", "Boss", 2.05, "가공",
        "합성 심장 박동(점점 빨라지고 커짐) + 부드러운 무거운 타격 겹침 + 포효 피치 -15%·에코")
def boss_rage():
    lay = []
    beats = [0.0, 0.42, 0.78, 1.06]
    for i, t in enumerate(beats):
        g = -8 + 2.5 * i
        lay.append((thump(95, 42, 0.22), t, g))
        lay.append((thump(80, 38, 0.2), t + 0.13, g - 3))
    th = L("impactSoft_heavy_002.ogg", af=P(0.75))
    for i, t in enumerate(beats):
        lay.append((th, t, -12 + 2.5 * i))
    roar = L("roar_01.ogg", af=f"{P(0.85)},apad=pad_dur=0.4,aecho=0.8:0.5:90:0.35")
    lay.append((roar, 1.2, 0))
    return mix(lay)


# ═════════════ Shop ═════════════


@recipe("SFX_Shop_Coin", "Shop", "Shop", 0.42, "가져옴", "앞뒤 무음 자름, 크기 맞춤")
def shop_coin():
    return L("handleCoins2.ogg")


@recipe("SFX_Shop_Sell", "Shop", "Shop", 0.52, "가공", "동전 소리 앞 0.5초 + 칩 부딪힘")
def shop_sell():
    c = cut(L("handleCoins.ogg"), 0.5, fo=0.1)
    ch = L("chips-collide-3.ogg")
    return mix([(c, 0, 0), (ch, 0.1, -6)])


@recipe("SFX_Shop_Buy", "Shop", "Shop", 0.5, "가공", "동전 소리 앞 0.2초 + 합성 레트로 띵 2음(E6→A6)")
def shop_buy():
    c = cut(L("handleCoins2.ogg"), 0.2, fo=0.06)
    d = square_ding([1319, 1760], gap=0.07, each=0.38)
    d = ff(d, "lowpass=f=6000")
    return mix([(c, 0, -5), (norm(d), 0.04, 0)])


@recipe("SFX_Shop_Upgrade", "Shop", "Shop", 0.85, "가공", "파워업 소리 + 합성 반짝임")
def shop_upgrade():
    up = L("powerUp12.ogg")
    sp = sparkle(n=4, base=2093, ratio=1.26, gap=0.08, each=0.25, seed=16)
    return mix([(up, 0, 0), (sp, 0.35, -8)])


@recipe("SFX_Shop_Fail", "Shop", "Shop", 0.3, "가공", "낮은 레트로 음 앞 0.3초, 2.5kHz 위 깎음(둔하게)")
def shop_fail():
    return cut(L("lowRandom.ogg", af="lowpass=f=2500"), 0.3, fo=0.08)


# ═════════════ UI ═════════════


@recipe("SFX_UI_Click", "UI", "UI", 0.1, "가공", "가벼운 나무 타격 피치 +30%·150Hz 아래 깎음, 0.1초로 자름")
def ui_click():
    return cut(L("impactWood_light_002.ogg", af=f"{P(1.3)},highpass=f=150"), 0.1, fo=0.04)


# ═════════════════════════ ☆ 효과음 24개 ═════════════════════════


@recipe("SFX_Lemon_Remove", "Forest", "Forest", 0.27, "가공", "레몬 놓는 소리(퐁)를 뒤집고 피치 +10%, 0.25초로 자름")
def lemon_remove():
    x = L("squishpop.mp3", af=f"areverse,{P(1.1)}")
    return x[-int(0.25 * SR):] if len(x) > int(0.25 * SR) else x


@recipe("SFX_Tool_Switch", "Forest", "Forest", 0.22, "가공", "금속 딸깍 + 칼 뽑는 소리 앞 0.15초(2kHz 아래 깎음)")
def tool_switch():
    c = L("metalClick.ogg")
    k = cut(L("drawKnife2.ogg", af="highpass=f=2000"), 0.15, fo=0.05)
    return mix([(k, 0, -3), (c, 0.03, 0)])


@recipe("SFX_Nest_HoverGlow", "Forest", "Faint", 0.45, "합성", "합성 마법 웅웅(196Hz + 5도, 떨림) + 작은 반짝임, 부풀었다 사라짐")
def nest_hover():
    h = hum(196, 0.45, trem=7)
    sp = sparkle(n=3, base=1760, ratio=1.19, gap=0.08, each=0.2, seed=21)
    return mix([(h, 0, 0), (sp, 0.1, -12)])


@recipe("SFX_Card_Shuffle", "Battle", "Card", 0.62, "가공", "카드 섞는 소리 중 가장 큰 0.6초, 앞뒤 페이드")
def card_shuffle():
    x = seg_loud(L("card-shuffle.ogg"), 0.6)
    return env(x, [(0, 0), (0.02, 1), (0.5, 1), (0.6, 0)])


@recipe("SFX_Card_Hover", "Battle", "Soft", 0.1, "가공", "카드 내려놓기 앞 0.08초, 2kHz 아래 깎음(가벼운 종이 톡)")
def card_hover():
    return cut(L("card-place-4.ogg", af="highpass=f=2000"), 0.08, fo=0.04)


@recipe("SFX_Heal", "Battle", "Hero", 0.62, "합성", "합성 따뜻한 화음(A장조) 부풀기 + 올라가는 반짝임 6음")
def heal():
    pad = pad_tone([440, 554.4, 659.3], 0.6, a=0.12, r=0.3)
    sp = sparkle(n=6, base=880, ratio=1.19, gap=0.07, each=0.3, seed=22)
    return mix([(pad, 0, -4), (sp, 0.05, 0)])


@recipe("SFX_Dragon_Defend", "Battle", "Hit", 0.52, "가공", "바위 깨짐 피치 -15% + 바위 부딪힘 + 곡괭이 타격(바삭) 겹침, 튀는 부분 눌러 줌", gr=10)
def dragon_defend():
    a = L("bfh1_rock_breaking_03.ogg", af=P(0.85))
    b = L("bfh1_rock_hit_01.ogg")
    c = cut(L("impactMining_002.ogg", af=P(0.8)), 0.3)
    return mix([(b, 0, -2), (c, 0.02, -3), (a, 0.06, 0)])


@recipe("SFX_Dragon_Heal", "Battle", "Dragon", 0.72, "가공",
        "괴물 숨소리 피치 -30%·저역 통과 + 위상 상승음 피치 -40% + 합성 낮은 화음 부풀기")
def dragon_heal():
    br = L("breath_02.ogg", af=f"{P(0.7)},lowpass=f=2500")
    ph = cut(L("phaserUp3.ogg", af=f"{P(0.6)},lowpass=f=3000"), 0.7, fo=0.2)
    sw = pad_tone([110, 165, 220], 0.7, a=0.3, r=0.25)
    return mix([(sw, 0, -2), (br, 0, -3), (ph, 0.05, -7)])


@recipe("SFX_Dragon_Buff", "Battle", "Dragon", 0.72, "가공",
        "괴물 으르렁 피치 -20% + 전기 파워업 앞 0.7초(점점 커짐)")
def dragon_buff():
    g = L("monster-3.wav", af=P(0.8))
    up = env(cut(L("powerup.wav", af="lowpass=f=8000"), 0.7, fo=0.1), [(0, 0.2), (0.5, 1), (0.7, 1)])
    return mix([(norm(up), 0, -3), (g, 0.15, 0)])


@recipe("SFX_Status_Sour", "Battle", "Status", 0.42, "가공",
        "거품 소리 + 불 소리 4kHz 아래 깎음(치익) + 짜는 소리 피치 +30%")
def status_sour():
    b = L("bubbles-single2.wav", af=P(1.2))
    fz = env(seg_loud(L("fire_sound_effect_0.mp3", af="highpass=f=4000"), 0.4), [(0, 0), (0.03, 1), (0.3, 0.6), (0.4, 0)])
    sq = L("squish_02.mp3", af=P(1.3))
    return mix([(sq, 0, -2), (norm(fz), 0.02, -3), (b, 0.05, -4)])


@recipe("SFX_Status_Burn", "Battle", "Status", 0.42, "가공", "불붙는 소리 앞 0.4초 + 불 소리 2.5kHz 아래 깎음(치익)")
def status_burn():
    f = cut(L("flame_0.ogg", af=P(1.15)), 0.4, fo=0.1)
    sz = env(seg_loud(L("fire_sound_effect_0.mp3", af="highpass=f=2500"), 0.4), [(0, 0), (0.05, 1), (0.4, 0)])
    return mix([(f, 0, 0), (norm(sz), 0, -6)])


@recipe("SFX_Status_Poison", "Battle", "Status", 0.42, "가공", "거품 소리 피치 -15% + 슬라임 소리 피치 -10%(꾸르륵)")
def status_poison():
    b = L("bubbles-single3.wav", af=P(0.85))
    sl = cut(L("slime_05.ogg", af=P(0.9)), 0.35)
    return mix([(sl, 0, 0), (b, 0.05, -3)])


@recipe("SFX_Status_Shock", "Battle", "Status", 0.4, "가공", "전기 땅 타격 + 전기 지직 루프 앞 0.3초(8kHz 위 깎음)")
def status_shock():
    g = L("groundhit.wav")
    cr = cut(L("crackleelectricityloop.wav", af="lowpass=f=8000", trim=False), 0.3, fo=0.1)
    return mix([(g, 0, 0), (norm(cr), 0.02, -6)])


@recipe("SFX_Status_Frozen", "Battle", "Status", 0.42, "가공", "얼음 깨짐 2개 + 얼음 주문 앞부분(2kHz 아래 깎음)")
def status_frozen():
    a = L("LedasLuzta5.ogg")
    b = L("LedasLuzta33.ogg", af=P(1.1))
    fz = cut(L("freeze.wav", af="highpass=f=2000"), 0.4, fo=0.15)
    return mix([(fz, 0, -5), (a, 0, 0), (b, 0.15, -3)])


@recipe("SFX_Status_Drenched", "Battle", "Status", 0.42, "가공", "물 튀김 앞 0.3초 + 거품 한 방울 피치 +50%(똑)")
def status_drenched():
    sp = cut(L("cannon_miss_0.ogg"), 0.3, fo=0.12)
    dr = L("bubbles-single1.wav", af=P(1.5))
    return mix([(sp, 0, 0), (dr, 0.27, -2)])


@recipe("SFX_Status_Fear", "Battle", "Status", 0.42, "가공",
        "바람 피치 -50%·1.2kHz 위 깎음·트레몰로(떨림) + 휙 소리 뒤집고 피치 -50%")
def status_fear():
    w = env(seg_loud(L("wind woosh loop.ogg", af=f"{P(0.5)},lowpass=f=1200,tremolo=f=14:d=0.6"), 0.4),
            [(0, 0), (0.12, 1), (0.4, 0)])
    rv = L("swish-12.wav", af=f"areverse,{P(0.5)},lowpass=f=3000")
    return mix([(norm(w), 0, 0), (rv, 0.05, -4)])


@recipe("SFX_Status_Bleed", "Battle", "Status", 0.42, "가공", "짧은 휙 + 칼로 베는 소리 앞 0.15초 + 짜는 소리 피치 +20%(물방울)")
def status_bleed():
    sw = L("swish-11.wav")
    sl = cut(L("knifeSlice2.ogg"), 0.15, fo=0.05)
    dr = L("squish_04.mp3", af=P(1.2))
    return mix([(sw, 0, -2), (sl, 0.01, 0), (dr, 0.2, -5)])


@recipe("SFX_Shop_Open", "Shop", "Shop", 0.62, "합성", "합성 작은 종 4번(E6·G6 번갈아, 점점 작게) — 가게 문 종")
def shop_open():
    lay = []
    for i, f in enumerate([1318.5, 1568.0, 1318.5, 1568.0]):
        lay.append((bell(f, 0.45, decay=9), i * 0.06, -2.5 * i))
    return mix(lay)


@recipe("SFX_Shop_RemoveCard", "Shop", "Shop", 0.62, "가공",
        "카드 밀기 앞 0.12초 + 합성 종이 찢기 + 바람 피치 -20%(퐁 사라짐) + 내려가는 반짝임")
def shop_remove_card():
    sh = cut(L("card-shove-2.ogg"), 0.12, fo=0.04)
    r = rip(0.24, seed=31)
    pf = env(seg_loud(L("wind woosh loop.ogg", af=f"{P(0.8)},highpass=f=300,lowpass=f=2500"), 0.3),
             [(0, 0), (0.05, 1), (0.3, 0)])
    sp = sparkle(n=3, base=2349, ratio=0.84, gap=0.06, each=0.18, seed=32)
    return mix([(sh, 0, -3), (r, 0.06, 0), (norm(pf), 0.28, -2), (sp, 0.32, -12)])


@recipe("SFX_UI_Hover", "UI", "Soft", 0.08, "가공", "아주 짧은 톡, 5kHz 위 깎음(부드럽게)")
def ui_hover():
    return cut(L("tick_001.ogg", af="lowpass=f=5000"), 0.08, fo=0.03)


@recipe("SFX_UI_PauseOpen", "UI", "UIsoft", 0.32, "가공", "바람 피치 -30%(커졌다 줄어듦) + 휙 소리 피치 -50%·3kHz 위 깎음")
def ui_pause_open():
    w = env(seg_loud(L("wind woosh loop.ogg", af=f"{P(0.7)},highpass=f=150"), 0.3), [(0, 0), (0.18, 1), (0.3, 0)])
    sw = L("swish-5.wav", af=f"{P(0.5)},lowpass=f=3000")
    return mix([(norm(w), 0, 0), (sw, 0.06, -3)])


@recipe("SFX_UI_PauseClose", "UI", "UIsoft", 0.32, "가공", "메뉴 여는 소리와 같은 재료를 거꾸로(뒤집은 휙)")
def ui_pause_close():
    x = ui_pause_open()
    return x[::-1].copy()


@recipe("SFX_UI_Confirm", "UI", "UI", 0.32, "가져옴", "앞뒤 무음 자름, 크기 맞춤")
def ui_confirm():
    return L("confirmation_001.ogg")


@recipe("SFX_UI_Unlock", "UI", "Shop", 1.55, "가공",
        "금속 걸쇠 + 금속 딸깍(자물쇠) + 합성 종 화음(C장조) + 올라가는 반짝임 8음 + 레트로 띵")
def ui_unlock():
    latch = L("metalLatch.ogg")
    click = L("metalClick.ogg", af=P(0.9))
    chord = mix([(bell(f, 1.1, decay=2.2), 0, 0) for f in (1046.5, 1318.5, 1568.0)])
    sp = sparkle(n=8, base=1046.5, ratio=1.122, gap=0.07, each=0.35, seed=33)
    d = ff(square_ding([2093, 2637], gap=0.08, each=0.4), "lowpass=f=6000")
    return mix([(latch, 0, 0), (click, 0.18, -2), (norm(chord), 0.35, -3), (sp, 0.35, -5), (norm(d), 0.4, -10)])


# ═════════════ 실행 ═════════════


def build(names, force=False):
    src = read_sources()
    made, skipped = [], []
    meta = {}
    if os.path.exists(MARK):
        with open(MARK, encoding="utf-8") as f:
            meta = json.load(f)
    for name in names:
        r = R[name]
        folder = os.path.join(OUT, r["cat"])
        os.makedirs(folder, exist_ok=True)
        path = os.path.join(folder, name + ".wav")
        ours = name in meta
        if os.path.exists(path) and not (force and ours):
            skipped.append(name)
            continue
        reset_usage()
        x = r["fn"]()
        y = finish2(x, target_rms_db=r["loud"], max_len=r["max_len"], max_gr_db=r["gr"])
        save_wav(path, y)
        ft = features(y)
        used = list(USED)
        meta[name] = dict(
            file=f"SFX/{r['cat']}/{name}.wav", method=r["method"], mods=r["mods"],
            sources=[dict(file=fn, id=sid, title=src[sid]["title"], author=src[sid]["author"],
                          license=src[sid]["license"], page=src[sid]["page"]) for fn, sid in used],
            synth=list(SYNTH), dur=round(ft["dur"], 3), peak=round(ft["peak"], 2), rms=round(ft["rms"], 1))
        made.append(name)
        print(f"{name:24s} {ft['dur']:5.2f}s  peak {ft['peak']:6.2f}  rms {ft['rms']:6.1f}  centroid {ft['centroid']:6.0f}Hz")
    os.makedirs(os.path.dirname(MARK), exist_ok=True)
    with open(MARK, "w", encoding="utf-8") as f:
        json.dump(meta, f, ensure_ascii=False, indent=1)
    if skipped:
        print("이미 있어서 건너뜀:", ", ".join(skipped))
    return made


if __name__ == "__main__":
    args = [a for a in sys.argv[1:] if not a.startswith("--")]
    force = "--force" in sys.argv
    names = args or list(R.keys())
    bad = [n for n in names if n not in R]
    if bad:
        sys.exit("모르는 이름: " + ", ".join(bad))
    build(names, force)
    print(f"레시피 {len(R)}개")
